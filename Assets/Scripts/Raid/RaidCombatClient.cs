using System;
using System.Collections.Generic;
using BACKND;
using UnityEngine;

// 레이드 전투 송수신 (RaidManager.Combat). InGameController_Raid 가 Join 으로 시작하고 매 프레임 Update.
// 피해는 0.2초, 방장의 수호석 피해는 0.5초(0 포함)마다 묶어 보냄
public sealed class RaidCombatClient
{
    const float AttackInterval = 0.2f;
    const float StoneInterval = 0.5f;
    const float MoveInterval = 0.1f;

    public event Action<RaidCombatSnapshotMessage> OnSnapshot;
    public event Action<RaidCombatHitMessage> OnHit;
    public event Action<RaidCombatResultMessage> OnResult;

    public RaidCombatSnapshotMessage LatestSnapshot { get; private set; }
    public bool HasSnapshot { get; private set; }
    public bool IsFighting => HasSnapshot && LatestSnapshot.phase == 1;

    uint sequence = 0;
    BigDouble pendingDamage = BigDouble.Zero;
    BigDouble pendingStone = BigDouble.Zero;
    float nextAttackSend = 0f;
    float nextStoneSend = 0f;
    float nextMoveSend = 0f;
    readonly HashSet<string> handledResults = new();

    // 체력 = 25초 동안 나올 몬스터 체력 합
    public void Join(BigDouble _hp, BigDouble _stoneHp, float _limitTime)
    {
        HasSnapshot = false;
        pendingDamage = pendingStone = BigDouble.Zero;
        NetworkClient.ReplaceHandler<RaidCombatSnapshotMessage>(_msg => { if (IsMyParty(_msg.partyId)) { LatestSnapshot = _msg; HasSnapshot = true; OnSnapshot?.Invoke(_msg); } });
        NetworkClient.ReplaceHandler<RaidCombatHitMessage>(_msg => { if (IsMyParty(_msg.partyId)) OnHit?.Invoke(_msg); });
        NetworkClient.ReplaceHandler<RaidCombatResultMessage>(_msg => { if (IsMyParty(_msg.partyId) && handledResults.Add(_msg.resultId)) OnResult?.Invoke(_msg); });
        NetworkClient.Send(new RaidCombatJoinMessage { hpMantissa = _hp.Mantissa, hpExponent = _hp.Exponent, stoneHpMantissa = _stoneHp.Mantissa, stoneHpExponent = _stoneHp.Exponent,
            limitTime = _limitTime });
    }

    public void AddDamage(BigDouble _damage) => pendingDamage += _damage;
    public void AddStoneDamage(BigDouble _damage) => pendingStone += _damage;

    public void Update()
    {
        if (!NetworkClient.isConnected || !IsFighting)
            return;

        float now = Time.unscaledTime;
        if (now >= nextAttackSend && pendingDamage > BigDouble.Zero)
        {
            nextAttackSend = now + AttackInterval;
            NetworkClient.Send(new RaidCombatAttackMessage { sequence = ++sequence, damageMantissa = pendingDamage.Mantissa, damageExponent = pendingDamage.Exponent });
            pendingDamage = BigDouble.Zero;
        }
        if (now >= nextStoneSend && NetworkClient.Party.IsLeader)
        {
            nextStoneSend = now + StoneInterval;
            NetworkClient.Send(new RaidCombatStoneMessage { damageMantissa = pendingStone.Mantissa, damageExponent = pendingStone.Exponent });
            pendingStone = BigDouble.Zero;
        }
    }

    public void SendDead()
    {
        if (NetworkClient.isConnected && IsFighting)
            NetworkClient.Send(new RaidCombatDeadMessage());
    }

    public void SendMove(Vector2 _position, bool _facingRight)
    {
        if (!NetworkClient.isConnected || !IsFighting || Time.unscaledTime < nextMoveSend)
            return;

        nextMoveSend = Time.unscaledTime + MoveInterval;
        NetworkClient.Send(new RaidCombatMoveMessage { x = _position.x, y = _position.y, facingRight = _facingRight });
    }

    static bool IsMyParty(ulong _partyId) => NetworkClient.Party.IsInParty && NetworkClient.Party.PartyId == _partyId;
}
