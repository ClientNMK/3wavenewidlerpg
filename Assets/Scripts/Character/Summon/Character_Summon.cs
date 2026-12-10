using UnityEngine;
using Spine.Unity;

// 주인(메인 캐릭터, 공성전은 그 길드원의 기사)이 소환. 주인의 타겟(없으면 가장 가까운 상대 팀)을 공격. 공성전 기사는 주인 없이 가장 가까운 상대 팀을 공격
public class Character_Summon : CharacterBase
{
    const float SummonAttackRange = 1f;
    // 투사체를 쏘는 소환수
    const float SummonProjectileAttackRange = 6f;
    // 공성전 수비 팀은 푸르게
    static readonly Color EnemyColor = new Color(0.7f, 0.82f, 1f);

    // 투사체 프리팹 이름. 비우면 근접 공격
    public string ProjectileKey = null;
    // 방패병 : 멀리 있는 타겟에게 빠르게 달려가, 타겟 앞에 방패병끼리 한 줄로 서서 막음
    public bool IsShield = false;
    // 공성전 기사(주인공 Spine) : attack_1
    public string AttackAnimation = "attack";

    public CharacterBase Owner { get; private set; }
    // SummonCharacterChart Id (공성전 기사는 0)
    public int SummonId { get; private set; }

    public override void Init()
    {
        base.Init();
        CharacterType = CharacterType.Summon;
        AttackRange = string.IsNullOrEmpty(ProjectileKey) ? SummonAttackRange : SummonProjectileAttackRange;

        fsms[State.Idle] = new Character_Summon_Idle(this);
        if (IsShield)
            fsms[State.Move] = new Character_Summon_ShieldMove(this);
        else
            fsms[State.Move] = new Character_Summon_Move(this);
        fsms[State.Attack] = new Character_Summon_Attack(this);
        fsms[State.Dead] = new Character_Summon_Dead(this);
    }

    // 소환 시점의 메인 캐릭터 스탯 기준. 속도는 메인 캐릭터 % 대신 소환수 %
    public void Setup(CharacterBase _owner, SummonCharacterData _data)
    {
        Status ownerStatus = _owner.Status;
        Setup(_owner, _owner.Team, _owner.MaxHp * ownerStatus.GetValue(StatType.Summon_Hp_Per), ownerStatus.GetValue(StatType.Attack) * ownerStatus.GetValue(StatType.Summon_Attack_Per),
            ownerStatus.MoveSpeed * (1 + ownerStatus.GetValue(StatType.Summon_MoveSpeed_Per)),
            ownerStatus.AttackSpeed * (1 + ownerStatus.GetValue(StatType.Summon_AttackSpeed_Per)), _data);
    }

    // 공성전은 길드원 스냅샷 스탯 (기사는 _owner = null, _data = null). 소환수는 종류별 공격·체력·공격 속도 배율과 사거리
    public void Setup(CharacterBase _owner, Team _team, BigDouble _hp, double _attack, double _moveSpeed, double _attackSpeed, SummonCharacterData _data = null)
    {
        Setup();
        Owner = _owner;
        Team = _team;
        if (_data != null)
        {
            SummonId = _data.Data_Id;
            _hp *= _data.Hp_Rate;
            _attack *= _data.Attack_Rate;
            _attackSpeed *= _data.AttackSpeed_Rate;
            AttackRange = _data.Attack_Range;
        }
        MaxHp = Hp = _hp;
        Status.Attack = _attack;
        Status.MoveSpeed = _moveSpeed;
        Status.AttackSpeed = _attackSpeed;
        SkeletonAnim.Skeleton.SetColor(_team == Team.Player ? Color.white : EnemyColor);
    }

    // PVP 상대 기사 : 그 전직 단계의 외형·오라. 외형을 바꾸면 AnimationState 가 새로 만들어져서 FSM 도 다시 (MainCharacter.SetupFsm 과 같은 이유)
    public void SetJob(int _jobTier)
    {
        SkeletonAnim.skeletonDataAsset = ((MainCharacter)InGameCharacterManager.Instance.MainCharacter).GetJobSkeleton(_jobTier);
        SkeletonAnim.Initialize(true);
        MainCharacter.SetDefaultSkin(SkeletonAnim.Skeleton);
        Init();
        GetComponentInChildren<CharacterAura>().Setup(_jobTier);
    }

    // 공성전 소환수(주인 있음)는 체력바·데미지 숫자 없음 : 양쪽 160명이 띄우는 UI 갱신 부담
    bool IsHideHitUI => Owner != null && InGameManager.Instance.CurInGameType == InGameType.GuildSiege;

    protected override void SetHpBar()
    {
        if (!IsHideHitUI)
            base.SetHpBar();
    }

    protected override void ShowDamageText(BigDouble _damage)
    {
        if (!IsHideHitUI)
            base.ShowDamageText(_damage);
    }

    public CharacterBase FindTarget()
    {
        if (Owner != null && Owner.IsValidTarget)
            return Owner.Target;
        return InGameCharacterManager.Instance.FindNearestTarget(this, transform.position);
    }
}
