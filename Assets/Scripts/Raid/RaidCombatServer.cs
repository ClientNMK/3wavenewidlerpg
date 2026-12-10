using System;
using System.Collections.Generic;
using BACKND;
using UnityEngine;

// 디펜스 레이드 전투 서버 (WorldServerScene 의 NetworkManager 오브젝트). 숫자만 가짐 : 몬스터 체력 합, 수호석 체력, 남은 시간, 파티원 위치·생존·누적 피해.
// 몬스터·소환수는 각자 기기에서 움직이고, 피해는 클라이언트가 계산해 보고. 몬스터 체력 0 = 클리어, 수호석 0·제한 시간·전원 사망·방장 이탈 = 실패
[DefaultExecutionOrder(100)]
public sealed class RaidCombatServer : MonoBehaviour
{
    const float SnapshotInterval = 0.1f;
    // 기사 이동속도 상한 (이보다 빠른 위치 보고는 깎음)
    const float MaxMoveSpeed = 20f;
    // 클라이언트 입장 연출 동안은 제한 시간을 줄이지 않음
    const float IntroDuration = 3f;
    // 방장 수호석 보고가 이 시간 이상 끊기면(백그라운드·끊김) 실패
    const float StoneSyncTimeout = 3f;
    // 첫 보고 전 유예 (방장이 늦게 들어와도 바로 실패하지 않게)
    const float StoneStartGrace = 15f;

    // 파티원 진영 가운데 (netId 오름차순 슬롯) : 수호석에서 몬스터 길 쪽으로 3.6 앞, 길과 직각으로 가운데부터 좌우. 클라이언트(InGameController_Raid)도 같은 값
    static readonly Vector2[] StartPositions = { new(-3.13f, -3.61f), new(-4.41f, -1.81f), new(-1.86f, -5.40f), new(-5.68f, -0.02f) };
    public static Vector2 GetStartPosition(int _slot) => StartPositions[_slot];

    sealed class Member
    {
        public Vector2 position;
        public bool facingRight = true;
        public bool alive = true;
        public uint lastSequence;
        public float lastMove;
        public BigDouble damage = BigDouble.Zero;
    }

    sealed class Battle
    {
        public ulong partyId;
        public ulong leaderNetId;
        public Dictionary<ulong, Member> members = new();
        public BigDouble maxHp, hp, stoneMaxHp, stoneHp;
        public float duration;
        public float startedAt;
        public float nextSnapshot;
        public float lastStoneSync;
        public byte phase = 1;
        public string resultId = Guid.NewGuid().ToString("N");
    }

    readonly Dictionary<ulong, Battle> battles = new();
    readonly List<ulong> finishedIds = new();
    readonly List<ulong> leftIds = new();
    bool registered = false;

    void Start()
    {
        if (registered || !NetworkServer.active)
            return;

        registered = true;
        NetworkServer.RegisterHandler<RaidCombatJoinMessage>(OnJoin);
        NetworkServer.RegisterHandler<RaidCombatAttackMessage>(OnAttack);
        NetworkServer.RegisterHandler<RaidCombatStoneMessage>(OnStone);
        NetworkServer.RegisterHandler<RaidCombatMoveMessage>(OnMove);
        NetworkServer.RegisterHandler<RaidCombatDeadMessage>(OnDead);
    }

    bool TryGetBattle(NetworkConnectionToClient _conn, out Battle _battle, out ulong _netId)
    {
        _battle = null;
        _netId = 0;
        if (_conn == null || _conn.identity == null)
            return false;

        _netId = _conn.identity.netId;
        NetworkPartyInstance party = NetworkPartyManager.GetPlayerParty(_netId);
        if (party == null || !party.memberNetIds.Contains(_netId))
            return false;
        return battles.TryGetValue(party.partyId, out _battle) && _battle.members.ContainsKey(_netId);
    }

    void OnJoin(NetworkConnectionToClient _conn, RaidCombatJoinMessage _msg)
    {
        if (_conn == null || _conn.identity == null)
            return;

        ulong netId = _conn.identity.netId;
        NetworkPartyInstance party = NetworkPartyManager.GetPlayerParty(netId);
        if (party == null || !party.memberNetIds.Contains(netId))
            return;

        if (!battles.TryGetValue(party.partyId, out Battle battle))
        {
            float now = Time.realtimeSinceStartup;
            BigDouble hp = new BigDouble(_msg.hpMantissa, _msg.hpExponent);
            BigDouble stoneHp = new BigDouble(_msg.stoneHpMantissa, _msg.stoneHpExponent);
            battle = new Battle { partyId = party.partyId, leaderNetId = party.leaderNetId, maxHp = hp, hp = hp, stoneMaxHp = stoneHp, stoneHp = stoneHp,
                duration = _msg.limitTime, startedAt = now + IntroDuration, lastStoneSync = now + StoneStartGrace };
            List<ulong> ids = new(party.memberNetIds);
            ids.Sort();
            for (int i = 0; i < ids.Count; i++)
                battle.members.Add(ids[i], new Member { position = GetStartPosition(i), lastMove = now });
            battles.Add(party.partyId, battle);
        }
        SendSnapshot(battle);
    }

    void OnMove(NetworkConnectionToClient _conn, RaidCombatMoveMessage _msg)
    {
        if (!TryGetBattle(_conn, out Battle battle, out ulong netId) || battle.phase != 1)
            return;
        if (float.IsNaN(_msg.x) || float.IsInfinity(_msg.x) || float.IsNaN(_msg.y) || float.IsInfinity(_msg.y))
            return;

        Member member = battle.members[netId];
        float now = Time.realtimeSinceStartup;
        float delta = Mathf.Clamp(now - member.lastMove, 0f, 0.25f);
        member.position = Vector2.MoveTowards(member.position, new Vector2(_msg.x, _msg.y), MaxMoveSpeed * delta);
        member.facingRight = _msg.facingRight;
        member.lastMove = now;
    }

    // TODO : 보고 피해 상한(스탯 기준) 검증
    void OnAttack(NetworkConnectionToClient _conn, RaidCombatAttackMessage _msg)
    {
        if (!TryGetBattle(_conn, out Battle battle, out ulong netId) || battle.phase != 1)
            return;

        Member member = battle.members[netId];
        if (!member.alive || _msg.sequence <= member.lastSequence || double.IsNaN(_msg.damageMantissa) || double.IsInfinity(_msg.damageMantissa) || _msg.damageMantissa <= 0d)
            return;

        member.lastSequence = _msg.sequence;
        BigDouble damage = new BigDouble(_msg.damageMantissa, _msg.damageExponent);
        member.damage += damage;
        battle.hp = damage >= battle.hp ? BigDouble.Zero : battle.hp - damage;
        SendParty(battle, new RaidCombatHitMessage { partyId = battle.partyId, attackerNetId = netId, damageMantissa = damage.Mantissa, damageExponent = damage.Exponent });
        if (battle.hp <= BigDouble.Zero)
            EndBattle(battle, true);
    }

    void OnStone(NetworkConnectionToClient _conn, RaidCombatStoneMessage _msg)
    {
        if (!TryGetBattle(_conn, out Battle battle, out ulong netId) || battle.phase != 1 || netId != battle.leaderNetId)
            return;

        battle.lastStoneSync = Time.realtimeSinceStartup;
        if (double.IsNaN(_msg.damageMantissa) || double.IsInfinity(_msg.damageMantissa) || _msg.damageMantissa <= 0d)
            return;

        BigDouble damage = new BigDouble(_msg.damageMantissa, _msg.damageExponent);
        battle.stoneHp = damage >= battle.stoneHp ? BigDouble.Zero : battle.stoneHp - damage;
        if (battle.stoneHp <= BigDouble.Zero)
            EndBattle(battle, false);
    }

    void OnDead(NetworkConnectionToClient _conn, RaidCombatDeadMessage _msg)
    {
        if (!TryGetBattle(_conn, out Battle battle, out ulong netId) || battle.phase != 1)
            return;

        battle.members[netId].alive = false;
        if (IsAllDead(battle))
            EndBattle(battle, false);
    }

    static bool IsAllDead(Battle _battle)
    {
        foreach (Member member in _battle.members.Values)
            if (member.alive)
                return false;
        return true;
    }

    void Update()
    {
        if (!NetworkServer.active)
            return;

        float now = Time.realtimeSinceStartup;
        foreach (Battle battle in battles.Values)
        {
            NetworkPartyInstance party = NetworkPartyManager.GetParty(battle.partyId);
            if (battle.phase != 1)
            {
                // 끝난 전투는 파티 해산 뒤 정리
                if (party == null)
                    finishedIds.Add(battle.partyId);
                continue;
            }
            // 방장(수호석 판정)이 나가면 실패. 다른 파티원이 나가면 빼고 계속
            if (party == null || !party.memberNetIds.Contains(battle.leaderNetId))
            {
                EndBattle(battle, false);
                continue;
            }
            foreach (ulong memberId in battle.members.Keys)
                if (!party.memberNetIds.Contains(memberId))
                    leftIds.Add(memberId);
            bool memberLeft = leftIds.Count > 0;
            foreach (ulong memberId in leftIds)
                battle.members.Remove(memberId);
            leftIds.Clear();
            if ((memberLeft && IsAllDead(battle)) || now - battle.startedAt >= battle.duration || now - battle.lastStoneSync >= StoneSyncTimeout)
            {
                EndBattle(battle, false);
                continue;
            }
            if (now >= battle.nextSnapshot)
            {
                battle.nextSnapshot = now + SnapshotInterval;
                SendSnapshot(battle);
            }
        }
        foreach (ulong partyId in finishedIds)
            battles.Remove(partyId);
        finishedIds.Clear();
    }

    // TODO : resultId 기준 중복 없는 보상 지급 (지금은 클라이언트가 지급)
    void EndBattle(Battle _battle, bool _cleared)
    {
        if (_battle.phase != 1)
            return;

        _battle.phase = _cleared ? (byte)2 : (byte)3;
        SendSnapshot(_battle);
        SendParty(_battle, new RaidCombatResultMessage { partyId = _battle.partyId, cleared = _cleared, resultId = _battle.resultId });
    }

    void SendSnapshot(Battle _battle)
    {
        RaidCombatMemberMessage[] members = new RaidCombatMemberMessage[_battle.members.Count];
        int i = 0;
        foreach (KeyValuePair<ulong, Member> pair in _battle.members)
        {
            Member member = pair.Value;
            members[i++] = new RaidCombatMemberMessage { netId = pair.Key, x = member.position.x, y = member.position.y, facingRight = member.facingRight, alive = member.alive,
                damageMantissa = member.damage.Mantissa, damageExponent = member.damage.Exponent };
        }
        SendParty(_battle, new RaidCombatSnapshotMessage
        {
            partyId = _battle.partyId,
            phase = _battle.phase,
            secondsRemaining = Mathf.Clamp(_battle.duration - (Time.realtimeSinceStartup - _battle.startedAt), 0f, _battle.duration),
            hpMantissa = _battle.hp.Mantissa, hpExponent = _battle.hp.Exponent,
            maxHpMantissa = _battle.maxHp.Mantissa, maxHpExponent = _battle.maxHp.Exponent,
            stoneHpMantissa = _battle.stoneHp.Mantissa, stoneHpExponent = _battle.stoneHp.Exponent,
            stoneMaxHpMantissa = _battle.stoneMaxHp.Mantissa, stoneMaxHpExponent = _battle.stoneMaxHp.Exponent,
            members = members,
        });
    }

    void SendParty<T>(Battle _battle, T _message) where T : struct, NetworkMessage
    {
        foreach (ulong netId in _battle.members.Keys)
            if (NetworkServer.connectionsByNetId.TryGetValue(netId, out NetworkConnectionToClient conn))
                conn.Send(_message);
    }
}
