using System;
using System.Collections.Generic;
using UnityEngine;
using Spine;
using Spine.Unity;

public enum CharacterType
{
    MainCharacter = 1,
    Monster,
    Summon,
}

// 서로 다른 팀끼리만 공격. PVP 상대(캐릭터, 소환수)는 Enemy
public enum Team
{
    Player,
    Enemy,
}

public class CharacterBase : MonoBehaviour
{
    public CharacterType CharacterType = CharacterType.Monster;
    public Team Team { get; set; } = Team.Enemy;
    public State State { get; private set; } = State.Idle;

    public Status Status = new();
    public BigDouble Hp = BigDouble.Zero;
    public BigDouble MaxHp = BigDouble.Zero;

    public SkeletonAnimation SkeletonAnim = null;
    // SkeletonAnim 의 렌더러 (프리팹에서 연결). 끄면 그림만 사라지고 애니메이션/판정은 그대로 동작
    public MeshRenderer SkeletonRenderer = null;

    // 사망 시 숨김
    public SpriteRenderer ShadowRenderer = null;

    // 체력바 위치
    public Transform Bone_HpTr = null;
    UIHPBar hpBar = null;

    // 몸통 중앙. 투사체 발사/도착 위치
    public Transform Bone_BodyTr = null;

    // 머리 위. 데미지 텍스트가 뜨는 위치
    public Transform Bone_HeadTr = null;

    public float AttackRange { get; protected set; } = 0f;
    public CharacterBase Target = null;

    public Action<CharacterBase> OnDeadEnter = null;
    public Action<CharacterBase> OnDeadComplete = null;
    public Action<CharacterBase, BigDouble> OnChangeHp = null;

    protected Dictionary<State, FSM> fsms = new();
    FSM curFsm = null;

    protected bool bInitialized = false;
    // 1회 : 하위 클래스에서 FSM 등록
    virtual public void Init()
    {
        // 자식 Spine 의 Awake 보다 먼저 호출될 수 있음
        SkeletonAnim.Initialize(false);
        bInitialized = true;
    }

    // 스폰/부활마다
    virtual public void Setup()
    {
        if (!bInitialized)
            Init();

        SkeletonAnim.Skeleton.SetToSetupPose();
        SetupStatus();
        ChangeState(State.Idle);
    }

    virtual protected void SetupStatus() { }

    public void ChangeState(State _state)
    {
        curFsm?.Exit();
        State = _state;
        fsms.TryGetValue(_state, out curFsm);
        curFsm?.Enter();

        ShadowRenderer.gameObject.SetActive(_state != State.Dead);
        // Pause : 전투에서 빠짐 (공성전의 메인 캐릭터). 체력 변화 없음
        if (_state == State.Pause)
            ReleaseHpBar();
        if (_state == State.Dead)
        {
            ReleaseHpBar();
            OnDeadEnter?.Invoke(this);
        }
    }

    // 피해의 단일 진입점 (기본 공격, 투사체, 스킬). _eventInstigator : 피해를 준 캐릭터
    // 준 쪽 스탯으로 치명타 1·2, 몬스터 대상이면 일반/보스 몬스터 피해 증가 (기존 프로젝트 CalculateDamageAmount)
    public void TakeDamage(BigDouble _damage, CharacterBase _eventInstigator)
    {
        Status status = _eventInstigator.Status;
        double cri = status.GetValue(StatType.Cri_Per);
        if (UnityEngine.Random.value < cri)
        {
            _damage *= 1 + status.GetValue(StatType.Cri_Dmg_Per);
            if (cri >= 1 && UnityEngine.Random.value < status.GetValue(StatType.Cri_Per_2))
                _damage *= 1 + status.GetValue(StatType.Cri_Dmg_Per_2);
        }
        if (this is MonsterBase monster)
            _damage *= 1 + status.GetValue(monster.MonsterData.Monster_Type == MonsterType.BossMonster ? StatType.Boss_Dmg_Per : StatType.Normal_Dmg_Per);
        // 레이드 : 파티원 복제·수호석은 피해 없음, 내 피해는 서버에 보고
        if (InGameManager.Instance.CurController is InGameController_Raid raid && !raid.AcceptDamage(this, _eventInstigator, _damage))
            return;
        AddHp(-_damage);
    }

    public void AddHp(BigDouble _value)
    {
        if (State == State.Dead || State == State.Pause)
            return;

        Hp = Hp + _value;
        if (Hp > MaxHp)
            Hp = MaxHp;
        OnChangeHp?.Invoke(this, _value);
        if (_value < BigDouble.Zero)
            ShowDamageText(-_value);

        if (Hp <= BigDouble.Zero)
        {
            Hp = BigDouble.Zero;
            ChangeState(State.Dead);
            return;
        }
        SetHpBar();
    }

    virtual protected void ShowDamageText(BigDouble _damage)
    {
        DamageTextManager.Instance.ShowDamageText(_damage, this);
    }

    virtual protected void SetHpBar()
    {
        if (hpBar == null)
            hpBar = HpBarManager.Instance.ShowHpBar(this);
        else
            hpBar.SetGauge(Hp, MaxHp);
    }

    void ReleaseHpBar()
    {
        if (hpBar == null)
            return;

        HpBarManager.Instance.Release(hpBar);
        hpBar = null;
    }

    public bool IsValidTarget => Target != null && Target.gameObject.activeSelf && Target.State != State.Dead && Target.State != State.Pause;
    public bool IsTargetInAttackRange => IsValidTarget && Vector2.Distance(transform.position, Target.transform.position) <= AttackRange;

    // 기본 아트는 오른쪽을 봄 (ScaleX 1 : 오른쪽, -1 : 왼쪽)
    public void LookAt(Vector3 _position)
    {
        SkeletonAnim.Skeleton.ScaleX = _position.x < transform.position.x ? -1 : 1;
    }

    // 아래에 있을수록 앞에 그림
    public void UpdateSortingOrder()
    {
        SkeletonRenderer.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100);
    }

    public void PlayAnimation(string _name, bool _loop, float _timeScale = 1f)
    {
        TrackEntry track = SkeletonAnim.AnimationState.SetAnimation(0, _name, _loop);
        if (!_loop)
            track.MixDuration = 0f;
        SkeletonAnim.timeScale = _timeScale;
        UpdateSortingOrder();
    }

    // 사망 연출 종료 시 Dead FSM 에서 호출
    public void CompleteDead()
    {
        OnDeadComplete?.Invoke(this);
    }

    virtual protected void FixedUpdate()
    {
        curFsm?.Update();
    }

    // 풀 반환 전 호출
    virtual public void Release()
    {
        OnDeadEnter = null;
        OnDeadComplete = null;
        OnChangeHp = null;
        Target = null;
        ReleaseHpBar();
        ChangeState(State.Idle);
    }
}
