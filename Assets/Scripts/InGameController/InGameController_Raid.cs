using System.Collections.Generic;
using UnityEngine;
using BACKND;

// 디펜스 레이드 (실시간 4인, 뒤끝 월드) : 오른쪽 위 출구에서 Raid_Spawn_Time 동안 DungeonData 몬스터(종류별 Respawn 마리)가 나와 왼쪽 아래 수호석으로 행군.
// 서버(RaidCombatServer)는 숫자만 맞춤. 몬스터·소환수는 각자 기기에서 움직이고, 내 기사·소환수·스킬이 몬스터에 준 피해만 보고(AcceptDamage),
// 파티원 피해는 서버에서 받아 내 화면 몬스터에 나눠 적용 → 화면마다 위치는 달라도 남은 체력 합은 같음.
// 파티원은 대기실 스냅샷으로 기사 + 소환수를 세움(피해를 주지도 받지도 않음, 스킬은 연출만), 기사 위치만 서버 값을 따라감.
// 수호석 피해는 방장 기기만 보고하고 체력은 서버 값으로 표시. 부활 없음. 서버가 클리어(몬스터 체력 합 0)·실패(수호석·시간·전원 사망)를 알리면 결과 팝업.
// 화면은 UIInGameRaidPanel (UIInGameScene.SetRaidMode)
public class InGameController_Raid : InGameController
{
    // 수호석(레이드 맵 bg_raid_001 왼쪽 아래 제단 앞), 몬스터 출구(오른쪽 위 부서진 성문 앞)
    static readonly Vector3 StonePosition = new(-6.7f, -4.8f);
    static readonly Vector3 SpawnPosition = new(6.5f, 4.6f);
    const float SpawnSpread = 0.8f;
    // 파티원 기사가 서버 위치를 따라가는 정도, 서버 위치와 이보다 멀면 걷는 모습
    const float FollowSharpness = 12f;
    const float MoveThreshold = 0.05f;

    class Member
    {
        public Character_Summon Knight;
        public Vector3 Position;
    }

    DungeonData dungeonData = null;
    RaidCombatClient combat = null;
    UIInGameRaidPanel raidPanel = null;
    CharacterBase stone = null;
    // 나오는 순서 (DungeonData 몬스터 번호), 종류별로 고르게 섞음
    readonly List<int> spawnOrder = new();
    int spawnIndex = 0;
    float spawnTimer = 0f;
    float spawnInterval = 0f;
    readonly Dictionary<ulong, Member> members = new();
    readonly HashSet<ulong> snapshotIds = new();
    ulong myNetId = 0;
    // 아직 내 화면 몬스터에 적용하지 못한 파티원 피해 (몬스터가 없을 때), 마지막으로 때린 파티원 기사 위치 근처 몬스터부터
    BigDouble pendingRemoteDamage = BigDouble.Zero;
    Vector3 remoteHitPosition = Vector3.zero;
    bool isFinished = false;
    readonly List<RewardData> rewards = new();

    static CharacterBase MainCharacter => InGameCharacterManager.Instance.MainCharacter;

    // 화면이 가려진 동안 수호석·진영 배치, 서버 전투 입장 (전투 시작은 밝아진 뒤)
    public override void Setup()
    {
        base.Setup();
        isFinished = false;
        pendingRemoteDamage = BigDouble.Zero;
        dungeonData = InGameMapManager.Instance.DungeonData;
        combat = RaidManager.Instance.Combat;
        InGameCharacterManager characterManager = InGameCharacterManager.Instance;

        // 25초 동안 나올 몬스터 : 종류별 Respawn 마리를 시간에 고르게. 서버 체력 = 체력 합, 수호석 = 공격력 합 x Raid_Stone_Hp_Per
        List<(float, int)> order = new();
        BigDouble hp = BigDouble.Zero;
        BigDouble attack = BigDouble.Zero;
        for (int i = 0; i < dungeonData.Monster_Id.Length; i++)
        {
            int count = dungeonData.Respawn[i];
            for (int j = 0; j < count; j++)
                order.Add(((j + 0.5f) / count, i));
            hp += dungeonData.Monster_Hp[i] * count;
            attack += dungeonData.Monster_Attack[i] * count;
        }
        order.Sort((a, b) => a.Item1.CompareTo(b.Item1));
        spawnOrder.Clear();
        foreach ((float, int) item in order)
            spawnOrder.Add(item.Item2);
        SystemData systemData = DataManager.Instance.SystemData;
        spawnInterval = systemData.Raid_Spawn_Time / spawnOrder.Count;
        spawnIndex = 0;
        spawnTimer = 0f;

        BigDouble stoneHp = attack * systemData.Raid_Stone_Hp_Per;
        stone = characterManager.SpawnGate(stoneHp, StonePosition, Team.Player);
        characterManager.Stone = stone;

        // 파티 자리 = netId 오름차순 (서버와 같음). 내 진영 먼저 (SpawnArmy 는 모든 소환수를 줄 세움)
        myNetId = NetworkClient.localPlayer.netId;
        List<RaidMemberSnapshot> snapshots = new(RaidManager.Instance.Members);
        snapshots.Sort((a, b) => a.netId.CompareTo(b.netId));
        characterManager.SpawnArmy(SpawnPosition, RaidCombatServer.GetStartPosition(snapshots.FindIndex(x => x.netId == myNetId)));
        members.Clear();
        for (int slot = 0; slot < snapshots.Count; slot++)
        {
            RaidMemberSnapshot snapshot = snapshots[slot];
            // 시작 직전에 들어와 프로필이 아직 안 온 파티원은 표시 안 함
            if (snapshot.netId == myNetId || snapshot.profile.summons == null)
                continue;

            Character_Summon knight = characterManager.SpawnSnapshotArmy(snapshot.profile.ToPvpData(), Team.Player, RaidCombatServer.GetStartPosition(slot), SpawnPosition);
            // 스스로 걷지 않고 서버 위치를 따라감
            knight.Status.MoveSpeed = 0;
            members.Add(snapshot.netId, new Member { Knight = knight, Position = knight.transform.position });
        }

        UIInGameScene uiInGameScene = InGameManager.Instance.UIInGameScene;
        uiInGameScene.SetRaidMode(true);
        raidPanel = uiInGameScene.RaidPanel;
        raidPanel.Setup(dungeonData.Step);
        raidPanel.SetSpawn(systemData.Raid_Spawn_Time);

        combat.OnSnapshot += HandleSnapshot;
        combat.OnHit += HandleHit;
        combat.OnResult += HandleResult;
        combat.Join(hp, stoneHp, dungeonData.Limit_Time);
    }

    // 제한 시간은 서버 (base 는 타이머를 켬)
    public override void StartBattle()
    {
        isStartGame = true;
        InGameCharacterManager.Instance.StartAutoSummon();
        StringManager stringManager = StringManager.Instance;
        InGameManager.Instance.UIInGameScene.StageNoticePanel.Show(stringManager.GetStringText("Name_RaidLabel"), stringManager.GetStringText(InGameMapManager.Instance.WorldData.TextCode_Name),
            stringManager.GetStringText("Msg_RaidStart", dungeonData.Step));
    }

    public override void StopBattle()
    {
        base.StopBattle();
        InGameCharacterManager.Instance.StopAutoSpawn();
    }

    public override void Release()
    {
        base.Release();
        combat.OnSnapshot -= HandleSnapshot;
        combat.OnHit -= HandleHit;
        combat.OnResult -= HandleResult;
        foreach (Member member in members.Values)
            UnequipSkills(member.Knight);
        members.Clear();
        InGameCharacterManager.Instance.Stone = null;
        InGameManager.Instance.UIInGameScene.SetRaidMode(false);
    }

    public override void UpdateController()
    {
        if (!isStartGame)
            return;

        combat.Update();
        if (MainCharacter.State != State.Dead)
            combat.SendMove(MainCharacter.transform.position, MainCharacter.SkeletonAnim.Skeleton.ScaleX > 0);

        spawnTimer += Time.fixedDeltaTime;
        while (spawnIndex < spawnOrder.Count && spawnTimer >= spawnIndex * spawnInterval)
            SpawnMonster(spawnOrder[spawnIndex++]);
        raidPanel.SetSpawn(DataManager.Instance.SystemData.Raid_Spawn_Time - spawnTimer);

        foreach (Member member in members.Values)
            FollowServer(member);
        ApplyRemoteDamage();
    }

    void SpawnMonster(int _index)
    {
        Vector3 position = InGameMapManager.Instance.ClampPosition(SpawnPosition + (Vector3)(Random.insideUnitCircle * SpawnSpread));
        MonsterBase monster = InGameCharacterManager.Instance.SpawnMonster(DataManager.Instance.MonsterData.GetData(dungeonData.Monster_Id[_index]),
            dungeonData.Monster_Attack[_index], dungeonData.Monster_Hp[_index], position);
        monster.Target = stone;
        monster.LookAt(StonePosition);
    }

    // 파티원 기사 : 서버 위치를 부드럽게 따라가고, 이동 상태(타겟을 향해 서 있음)에서는 실제로 움직일 때만 걷는 모습
    static void FollowServer(Member _member)
    {
        Character_Summon knight = _member.Knight;
        if (knight.State == State.Dead)
            return;

        bool isMoving = Vector2.Distance(knight.transform.position, _member.Position) > MoveThreshold;
        knight.transform.position = Vector3.Lerp(knight.transform.position, _member.Position, 1f - Mathf.Exp(-FollowSharpness * Time.fixedDeltaTime));
        knight.UpdateSortingOrder();
        string animation = isMoving ? "move" : "idle";
        if (knight.State == State.Move && knight.SkeletonAnim.AnimationName != animation)
            knight.PlayAnimation(animation, true);
    }

    // CharacterBase.TakeDamage : 수호석·파티원 진영은 피해 없음(방장은 수호석 피해를 서버에 보고), 내 기사·소환수가 몬스터에 준 피해는 남은 체력까지 보고
    public bool AcceptDamage(CharacterBase _target, CharacterBase _eventInstigator, BigDouble _damage)
    {
        if (_target == stone)
        {
            if (RaidManager.Instance.IsLeader)
                combat.AddStoneDamage(_damage);
            return false;
        }
        if (_target.Team == Team.Player)
            return IsMine(_target);
        if (!IsMine(_eventInstigator))
            return false;

        combat.AddDamage(_damage < _target.Hp ? _damage : _target.Hp);
        return true;
    }

    static bool IsMine(CharacterBase _character) => _character == MainCharacter || _character is Character_Summon summon && summon.Owner == MainCharacter;

    // 파티원 피해 : 그 파티원 기사에 가까운 몬스터부터 남은 체력만큼씩
    void HandleHit(RaidCombatHitMessage _msg)
    {
        if (_msg.attackerNetId == myNetId)
            return;

        pendingRemoteDamage += new BigDouble(_msg.damageMantissa, _msg.damageExponent);
        if (members.TryGetValue(_msg.attackerNetId, out Member member))
            remoteHitPosition = member.Knight.transform.position;
        ApplyRemoteDamage();
    }

    void ApplyRemoteDamage()
    {
        List<CharacterBase> monsters = InGameCharacterManager.Instance.Monsters;
        while (pendingRemoteDamage > BigDouble.Zero)
        {
            CharacterBase target = null;
            float minDistance = float.MaxValue;
            foreach (CharacterBase monster in monsters)
            {
                if (monster == stone || monster.State == State.Dead)
                    continue;

                float distance = Vector2.Distance(monster.transform.position, remoteHitPosition);
                if (distance < minDistance)
                {
                    minDistance = distance;
                    target = monster;
                }
            }
            if (target == null)
                return;

            BigDouble damage = pendingRemoteDamage < target.Hp ? pendingRemoteDamage : target.Hp;
            pendingRemoteDamage -= damage;
            target.AddHp(-damage);
        }
    }

    void HandleSnapshot(RaidCombatSnapshotMessage _msg)
    {
        snapshotIds.Clear();
        foreach (RaidCombatMemberMessage memberMsg in _msg.members)
        {
            snapshotIds.Add(memberMsg.netId);
            if (!members.TryGetValue(memberMsg.netId, out Member member))
                continue;

            member.Position = new Vector3(memberMsg.x, memberMsg.y);
            if (!memberMsg.alive)
                RemoveMember(memberMsg.netId);
        }
        // 나간 파티원
        List<ulong> leftIds = null;
        foreach (ulong netId in members.Keys)
        {
            if (!snapshotIds.Contains(netId))
                (leftIds ??= new()).Add(netId);
        }
        if (leftIds != null)
            foreach (ulong netId in leftIds)
                RemoveMember(netId);

        BigDouble stoneHp = new BigDouble(_msg.stoneHpMantissa, _msg.stoneHpExponent);
        if (stone.State != State.Dead && stoneHp != stone.Hp)
            stone.AddHp(stoneHp - stone.Hp);
        raidPanel.Refresh(_msg, myNetId);
    }

    // 죽거나 나간 파티원 : 기사와 그 소환수가 쓰러짐
    void RemoveMember(ulong _netId)
    {
        Character_Summon knight = members[_netId].Knight;
        members.Remove(_netId);
        UnequipSkills(knight);
        knight.ChangeState(State.Dead);
        foreach (CharacterBase summon in InGameCharacterManager.Instance.Summons)
        {
            if (summon.State != State.Dead && ((Character_Summon)summon).Owner == knight)
                summon.ChangeState(State.Dead);
        }
    }

    static void UnequipSkills(CharacterBase _knight)
    {
        for (int slot = 0; slot < UserSkillData.SlotCount; slot++)
            InGameSkillManager.Instance.UnequipSkill(_knight, slot);
    }

    void HandleResult(RaidCombatResultMessage _msg)
    {
        if (isFinished)
            return;

        isFinished = true;
        StopBattle();
        rewards.Clear();
        if (_msg.cleared)
        {
            // 서버 체력 합이 먼저 0 이 된 화면의 남은 몬스터
            foreach (CharacterBase monster in InGameCharacterManager.Instance.Monsters)
            {
                if (monster != stone && monster.State != State.Dead)
                    monster.ChangeState(State.Dead);
            }
            Clear();
        }

        PopupManager.Instance.ShowPopup<UIInGameRaidResultPopup>().Show(_msg.cleared, combat.LatestSnapshot, myNetId, dungeonData.Limit_Time, rewards);
    }

    // 처음 깬 단계면 첫 클리어 보상·단계 기록, 보상권이 있으면 1장 써서 클리어 보상 (없으면 보상 없이 끝)
    void Clear()
    {
        UserDungeonData userDungeonData = UserManager.Instance.UserDungeonData;
        if (dungeonData.Step > userDungeonData.GetStep(DungeonType.Raid))
        {
            userDungeonData.Steps[(int)DungeonType.Raid] = dungeonData.Step;
            UserManager.Instance.AddSaveUserData(userDungeonData);
            ItemManager.Instance.AddItems(dungeonData.GetFirstClearRewards(), rewards);
        }
        if (ItemManager.Instance.UseItem(InGameMapManager.Instance.WorldData.Goods_Id, 1))
            ItemManager.Instance.AddItems(dungeonData.GetRewards(), rewards);
    }

    public override void HandleCharacterDeadEnter(CharacterBase _character)
    {
        if (_character == MainCharacter)
            combat.SendDead();
    }

    public override void HandleCharacterDeadComplete(CharacterBase _character)
    {
        if (_character.CharacterType == CharacterType.Monster)
            InGameCharacterManager.Instance.ReleaseMonster(_character);
    }

}
