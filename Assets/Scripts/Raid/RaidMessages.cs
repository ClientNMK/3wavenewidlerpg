using System.Collections.Generic;
using BACKND;

// 디펜스 레이드 월드 메시지 (클라이언트·월드 서버 공용)

// 파티원 기사·소환수를 내 화면에 세우는 값 = PVP 스냅샷(PvpData.TakeSnapshot)과 같음. 표시 전용 (전투·보상 계산에 쓰지 않음)
public struct RaidProfile
{
    public string gamerInDate, nickname;
    public int jobTier;
    public double power, attack, hp, attackSpeed, moveSpeed, criPer, criDmgPer, summonAttackPer, summonHpPer, summonMoveSpeedPer, summonAttackSpeedPer;
    public int[] summons, summonCounts, skills, skillLevels;

    public static RaidProfile From(PvpData _data) => new RaidProfile
    {
        gamerInDate = _data.GamerInDate, nickname = _data.Nickname, jobTier = _data.JobTier, power = _data.Power, attack = _data.Attack, hp = _data.Hp,
        attackSpeed = _data.AttackSpeed, moveSpeed = _data.MoveSpeed, criPer = _data.CriPer, criDmgPer = _data.CriDmgPer,
        summonAttackPer = _data.SummonAttackPer, summonHpPer = _data.SummonHpPer, summonMoveSpeedPer = _data.SummonMoveSpeedPer, summonAttackSpeedPer = _data.SummonAttackSpeedPer,
        summons = _data.Summons, summonCounts = _data.SummonCounts, skills = _data.Skills, skillLevels = _data.SkillLevels,
    };

    public PvpData ToPvpData() => new PvpData
    {
        GamerInDate = gamerInDate, Nickname = nickname, JobTier = jobTier, Power = power, Attack = attack, Hp = hp,
        AttackSpeed = attackSpeed, MoveSpeed = moveSpeed, CriPer = criPer, CriDmgPer = criDmgPer,
        SummonAttackPer = summonAttackPer, SummonHpPer = summonHpPer, SummonMoveSpeedPer = summonMoveSpeedPer, SummonAttackSpeedPer = summonAttackSpeedPer,
        Summons = summons, SummonCounts = summonCounts, Skills = skills, SkillLevels = skillLevels,
    };
}

// ------------------------------------------------------------------ 대기실 (RaidWorldServer)
public struct RaidProfileMessage : NetworkMessage { public RaidProfile profile; }
public struct RaidMemberSnapshot { public ulong netId; public bool isLeader; public RaidProfile profile; }
public struct RaidSnapshotRequestMessage : NetworkMessage { }
public struct RaidSnapshotMessage : NetworkMessage { public ulong partyId; public List<RaidMemberSnapshot> members; }
public struct RaidChatSendMessage : NetworkMessage { public string message; }
public struct RaidChatBroadcastMessage : NetworkMessage { public ulong partyId; public string nickname, message, time; public int jobTier; }
public struct RaidStartRequestMessage : NetworkMessage { }
public struct RaidStartApprovedMessage : NetworkMessage { public ulong partyId; }
// key = StringChart 키
public struct RaidWorldErrorMessage : NetworkMessage { public string key; }

// ------------------------------------------------------------------ 전투 (RaidCombatServer)
// 서버는 차트를 읽지 않으므로 첫 입장자의 DungeonData(방 단계) 값으로 전투를 만든다 : 25초 동안 나올 몬스터 체력 합, 수호석 체력, 제한 시간
public struct RaidCombatJoinMessage : NetworkMessage { public double hpMantissa; public int hpExponent; public double stoneHpMantissa; public int stoneHpExponent; public float limitTime; }
// 내 기사·소환수·스킬이 몬스터에 준 피해 (클라 계산, 0.2초씩 묶음)
public struct RaidCombatAttackMessage : NetworkMessage { public uint sequence; public double damageMantissa; public int damageExponent; }
// 방장 기기의 몬스터가 수호석에 준 피해 (0.5초마다, 0 포함 — 서버는 이걸로 방장 연결을 확인)
public struct RaidCombatStoneMessage : NetworkMessage { public double damageMantissa; public int damageExponent; }
// 내 기사 사망. 부활 없음, 모두 죽으면 실패
public struct RaidCombatDeadMessage : NetworkMessage { }
public struct RaidCombatMoveMessage : NetworkMessage { public float x, y; public bool facingRight; }
public struct RaidCombatMemberMessage
{
    public ulong netId;
    public float x, y;
    public bool facingRight, alive;
    // 누적 피해 (기여·MVP)
    public double damageMantissa;
    public int damageExponent;
}
public struct RaidCombatSnapshotMessage : NetworkMessage
{
    public ulong partyId;
    // 1 전투 중, 2 클리어, 3 실패
    public byte phase;
    public float secondsRemaining;
    public double hpMantissa, maxHpMantissa, stoneHpMantissa, stoneMaxHpMantissa;
    public int hpExponent, maxHpExponent, stoneHpExponent, stoneMaxHpExponent;
    public RaidCombatMemberMessage[] members;
}
// 파티원이 준 피해 (내 화면 몬스터에 적용)
public struct RaidCombatHitMessage : NetworkMessage { public ulong partyId, attackerNetId; public double damageMantissa; public int damageExponent; }
public struct RaidCombatResultMessage : NetworkMessage { public ulong partyId; public bool cleared; public string resultId; }
