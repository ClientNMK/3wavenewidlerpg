using System.Collections.Generic;
using UnityEngine;
using Spine;

// 메인 캐릭터 자동 전투 : 가장 가까운 몬스터를 찾아 이동(멀면 대쉬) → 사거리 안이면 공격
// 조이스틱을 조작하면 하던 행동을 끊고 Move 상태에서 입력 방향으로 이동
public class MainCharacter_Idle : FSM
{
    MainCharacter mainCharacter = null;
    public MainCharacter_Idle(MainCharacter _parent) : base(_parent) { mainCharacter = _parent; }

    public override void Enter()
    {
        if (mainCharacter.SkeletonAnim.AnimationName != "idle")
            mainCharacter.PlayAnimation("idle", true);
    }

    public override void Update()
    {
        if (mainCharacter.Joystick.IsDrag)
        {
            mainCharacter.ChangeState(State.Move);
            return;
        }

        // 전투 시작 전(보스 도전 연출 등)에는 대기
        if (!InGameManager.Instance.CurController.isStartGame)
            return;

        if (!mainCharacter.IsValidTarget)
        {
            mainCharacter.Target = InGameCharacterManager.Instance.FindNearestTarget(mainCharacter, mainCharacter.transform.position);
            if (mainCharacter.Target == null)
                return;
            mainCharacter.LookAt(mainCharacter.Target.transform.position);
        }

        if (mainCharacter.IsTargetInAttackRange)
            mainCharacter.ChangeState(State.Attack);
        else
            mainCharacter.ChangeState(Vector2.Distance(mainCharacter.transform.position, mainCharacter.Target.transform.position) <= MainCharacter_Dash.MaxDistance ? State.Dash : State.Move);
    }
}

public class MainCharacter_Move : FSM
{
    // 0.5초마다 더 가까운 몬스터가 있으면 교체 (1 이상 가까울 때만)
    const float SearchInterval = 0.5f;
    const float TargetChangeMinDistance = 1f;
    const float FlipDeadZone = 0.05f;

    MainCharacter mainCharacter = null;
    float searchTime = 0f;
    public MainCharacter_Move(MainCharacter _parent) : base(_parent) { mainCharacter = _parent; }

    public override void Enter()
    {
        searchTime = 0f;
        float moveSpeed = (float)mainCharacter.Status.GetValue(StatType.MoveSpeed);
        mainCharacter.PlayAnimation("move", true, Mathf.Max(1f, moveSpeed * 0.7f));
    }

    public override void Update()
    {
        // 조이스틱 조작 중 : 타겟을 버리고 입력 방향으로 이동 (손을 떼면 Idle 에서 다시 찾음)
        if (mainCharacter.Joystick.IsDrag)
        {
            mainCharacter.Target = null;
            Vector3 input = mainCharacter.Joystick.InputDirection;
            mainCharacter.transform.position = InGameMapManager.Instance.ClampPosition(
                mainCharacter.transform.position + input * (float)mainCharacter.Status.GetValue(StatType.MoveSpeed) * Time.deltaTime);
            if (Mathf.Abs(input.x) > FlipDeadZone)
                mainCharacter.LookAt(mainCharacter.transform.position + input);
            mainCharacter.UpdateSortingOrder();
            return;
        }

        if (!mainCharacter.IsValidTarget)
        {
            mainCharacter.Target = null;
            mainCharacter.ChangeState(State.Idle);
            return;
        }

        searchTime += Time.deltaTime;
        if (searchTime > SearchInterval)
        {
            searchTime = 0f;
            RefreshTarget();
        }

        if (mainCharacter.IsTargetInAttackRange)
        {
            mainCharacter.ChangeState(State.Attack);
            return;
        }

        // 걸어서 대쉬 거리 안까지 오면 대쉬
        if (Vector2.Distance(mainCharacter.transform.position, mainCharacter.Target.transform.position) <= MainCharacter_Dash.MaxDistance)
        {
            mainCharacter.ChangeState(State.Dash);
            return;
        }

        Vector3 direction = (mainCharacter.Target.transform.position - mainCharacter.transform.position).normalized;
        mainCharacter.transform.position = InGameMapManager.Instance.ClampPosition(
            mainCharacter.transform.position + direction * (float)mainCharacter.Status.GetValue(StatType.MoveSpeed) * Time.deltaTime);
        if (Mathf.Abs(direction.x) > FlipDeadZone)
            mainCharacter.LookAt(mainCharacter.Target.transform.position);
        mainCharacter.UpdateSortingOrder();
    }

    void RefreshTarget()
    {
        Vector3 position = mainCharacter.transform.position;
        CharacterBase nearest = InGameCharacterManager.Instance.FindNearestTarget(mainCharacter, position);
        if (nearest == null || nearest == mainCharacter.Target)
            return;

        if (Vector2.Distance(nearest.transform.position, position) + TargetChangeMinDistance < Vector2.Distance(mainCharacter.Target.transform.position, position))
            mainCharacter.Target = nearest;
    }
}

// 대쉬 거리 안의 타겟에게 빠르게 접근해 사거리 안에 들어오면 공격. 이동하는 동안 일정 간격으로 잔상을 남김
public class MainCharacter_Dash : FSM
{
    // 타겟이 이 거리 안일 때만 대쉬 (멀면 걸어서 접근)
    public const float MaxDistance = 5f;
    const float DashSpeed = 12f;
    // 잔상 간격 : 잔상마다 DashGhost.LifeTime 동안 남아 줄지어 보임
    const float GhostInterval = 0.02f;

    MainCharacter mainCharacter = null;
    float ghostTime = 0f;
    public MainCharacter_Dash(MainCharacter _parent) : base(_parent) { mainCharacter = _parent; }

    // 출발 지점에도 잔상을 남김
    public override void Enter()
    {
        ghostTime = GhostInterval;
        mainCharacter.PlayAnimation("dash", true);
    }

    public override void Update()
    {
        if (mainCharacter.Joystick.IsDrag)
        {
            mainCharacter.ChangeState(State.Move);
            return;
        }

        if (!mainCharacter.IsValidTarget)
        {
            mainCharacter.Target = null;
            mainCharacter.ChangeState(State.Idle);
            return;
        }

        if (mainCharacter.IsTargetInAttackRange)
        {
            mainCharacter.ChangeState(State.Attack);
            return;
        }

        Vector3 targetPosition = mainCharacter.Target.transform.position;
        mainCharacter.LookAt(targetPosition);

        ghostTime += Time.deltaTime;
        if (ghostTime >= GhostInterval)
        {
            ghostTime -= GhostInterval;
            ObjectPoolManager.Instance.GetObject<DashGhost>("Effect").Setup(mainCharacter.transform.position, mainCharacter.SkeletonAnim.Skeleton.ScaleX < 0f);
        }

        Vector3 direction = (targetPosition - mainCharacter.transform.position).normalized;
        mainCharacter.transform.position = InGameMapManager.Instance.ClampPosition(mainCharacter.transform.position + direction * DashSpeed * Time.deltaTime);
        mainCharacter.UpdateSortingOrder();
    }
}

public class MainCharacter_Attack : FSM
{
    // 타격 범위 : 공격을 시작할 때 타겟을 바라본 방향에서 좌우 HitAngle 도의 부채꼴, 거리 HitRange 안에서 가까운 MaxHitCount 마리
    const float HitRange = 1.8f;
    const float HitAngle = 30f;
    const int MaxHitCount = 3;

    MainCharacter mainCharacter = null;
    Vector2 attackDirection = Vector2.zero;
    List<CharacterBase> targets = new();
    public MainCharacter_Attack(MainCharacter _parent) : base(_parent)
    {
        mainCharacter = _parent;
        mainCharacter.SkeletonAnim.AnimationState.Event += HandleAnimEvent;
        mainCharacter.SkeletonAnim.AnimationState.Complete += HandleAnimComplete;
    }

    public override void Enter()
    {
        Attack();
    }

    public override void Update()
    {
        if (mainCharacter.Joystick.IsDrag)
            mainCharacter.ChangeState(State.Move);
    }

    void Attack()
    {
        if (!mainCharacter.IsValidTarget)
        {
            mainCharacter.ChangeState(State.Idle);
            return;
        }

        attackDirection = mainCharacter.Target.transform.position - mainCharacter.transform.position;
        mainCharacter.LookAt(mainCharacter.Target.transform.position);
        float attackSpeed = (float)mainCharacter.Status.GetValue(StatType.AttackSpeed);
        mainCharacter.PlayAnimation($"attack_{Random.Range(1, 4)}", false, Mathf.Max(1f, attackSpeed));
    }

    // 공격 애니메이션의 damage 이벤트 시점에 부채꼴 안 가까운 순으로 최대 MaxHitCount 마리 타격
    void HandleAnimEvent(TrackEntry _trackEntry, Spine.Event _e)
    {
        if (mainCharacter.State != State.Attack || _e.Data.Name != "damage")
            return;

        Vector3 position = mainCharacter.transform.position;
        InGameCharacterManager.Instance.FindTargets(mainCharacter, position, HitRange, targets);
        targets.RemoveAll(x => Vector2.Angle(attackDirection, x.transform.position - position) > HitAngle);
        targets.Sort((a, b) => (a.transform.position - position).sqrMagnitude.CompareTo((b.transform.position - position).sqrMagnitude));

        BigDouble damage = mainCharacter.Status.GetValue(StatType.Attack);
        for (int i = 0; i < Mathf.Min(MaxHitCount, targets.Count); i++)
        {
            targets[i].TakeDamage(damage, mainCharacter);
            ObjectPoolManager.Instance.GetObject<HitEffect>("Effect").Setup(targets[i].Bone_BodyTr.position, mainCharacter.SkeletonAnim.Skeleton.ScaleX < 0f, UserManager.Instance.UserProfileData.JobTier);
        }
    }

    void HandleAnimComplete(TrackEntry _trackEntry)
    {
        if (mainCharacter.State != State.Attack || !_trackEntry.Animation.Name.StartsWith("attack_"))
            return;

        if (mainCharacter.IsTargetInAttackRange)
            Attack();
        else
            mainCharacter.ChangeState(State.Idle);
    }
}

public class MainCharacter_Dead : FSM
{
    MainCharacter mainCharacter = null;
    public MainCharacter_Dead(MainCharacter _parent) : base(_parent)
    {
        mainCharacter = _parent;
        mainCharacter.SkeletonAnim.AnimationState.Complete += HandleAnimComplete;
    }

    public override void Enter()
    {
        mainCharacter.PlayAnimation("dead", false);
    }

    void HandleAnimComplete(TrackEntry _trackEntry)
    {
        if (mainCharacter.State == State.Dead && _trackEntry.Animation.Name == "dead")
            mainCharacter.CompleteDead();
    }
}
