using UnityEngine;
using Spine;

public class Character_Summon_Idle : FSM
{
    Character_Summon summon = null;
    public Character_Summon_Idle(Character_Summon _parent) : base(_parent) { summon = _parent; }

    public override void Enter()
    {
        summon.Target = null;
        if (summon.SkeletonAnim.AnimationName != "idle")
            summon.PlayAnimation("idle", true);
    }

    public override void Update()
    {
        // 전투 시작 전(보스 도전 연출 등)에는 대기
        if (!InGameManager.Instance.CurController.isStartGame)
            return;

        summon.Target = summon.FindTarget();
        if (summon.Target == null)
            return;

        summon.ChangeState(summon.IsTargetInAttackRange ? State.Attack : State.Move);
    }
}

public class Character_Summon_Move : FSM
{
    // 타겟 다시 찾기 간격 (공성전 160명이 매 프레임 서로를 훑지 않게)
    public const float SearchInterval = 0.25f;

    Character_Summon summon = null;
    float searchTime = 0f;
    public Character_Summon_Move(Character_Summon _parent) : base(_parent) { summon = _parent; }

    public override void Enter()
    {
        searchTime = 0f;
        summon.PlayAnimation("move", true);
    }

    // 주인 타겟이 바뀌면 따라감 (SearchInterval 마다, 타겟이 죽으면 바로)
    public override void Update()
    {
        searchTime -= Time.deltaTime;
        if (searchTime <= 0f || !summon.IsValidTarget)
        {
            searchTime = SearchInterval;
            summon.Target = summon.FindTarget();
        }
        if (summon.Target == null)
        {
            summon.ChangeState(State.Idle);
            return;
        }

        if (summon.IsTargetInAttackRange)
        {
            summon.ChangeState(State.Attack);
            return;
        }

        Vector3 targetPosition = summon.Target.transform.position;
        Vector3 direction = (targetPosition - summon.transform.position).normalized;
        summon.transform.position = InGameMapManager.Instance.ClampPosition(
            summon.transform.position + direction * (float)summon.Status.GetValue(StatType.MoveSpeed) * Time.deltaTime);
        summon.LookAt(targetPosition);
        summon.UpdateSortingOrder();
    }
}

// 방패병 이동 : 주인과 타겟 사이, 타겟 바로 앞에 같은 주인의 방패병끼리 횡대(TwoRowCount 명부터 두 줄)로 서서 막음. 자리가 멀면 빠르게 달려감.
// 이미 공격 사거리 안이면 줄을 맞추지 않고 바로 공격
public class Character_Summon_ShieldMove : FSM
{
    // 타겟 앞에 서는 거리, 옆 사람과의 간격 (끝자리도 공격 사거리 안)
    const float StandDistance = 1.2f;
    const float LineSpacing = 0.9f;
    // 이 수부터 두 줄, 뒷줄은 앞줄에서 RowSpacing 뒤
    const int TwoRowCount = 5;
    const float RowSpacing = 0.7f;
    // 자리까지 RushDistance 보다 멀면 이동 속도 RushSpeedRate 배
    const float RushDistance = 2f;
    const float RushSpeedRate = 3f;
    const float RushAnimationRate = 1.5f;
    const float ArriveDistance = 0.1f;

    Character_Summon summon = null;
    float searchTime = 0f;
    public Character_Summon_ShieldMove(Character_Summon _parent) : base(_parent) { summon = _parent; }

    public override void Enter()
    {
        searchTime = 0f;
        summon.PlayAnimation("move", true);
    }

    public override void Update()
    {
        searchTime -= Time.deltaTime;
        if (searchTime <= 0f || !summon.IsValidTarget)
        {
            searchTime = Character_Summon_Move.SearchInterval;
            summon.Target = summon.FindTarget();
        }
        if (summon.Target == null)
        {
            summon.ChangeState(State.Idle);
            return;
        }
        if (summon.IsTargetInAttackRange)
        {
            summon.ChangeState(State.Attack);
            return;
        }

        Vector3 targetPosition = summon.Target.transform.position;
        Vector3 linePosition = GetLinePosition(targetPosition);
        float distance = Vector2.Distance(summon.transform.position, linePosition);
        if (distance <= ArriveDistance)
        {
            summon.ChangeState(State.Attack);
            return;
        }

        bool isRush = distance > RushDistance;
        float moveSpeed = (float)summon.Status.GetValue(StatType.MoveSpeed) * (isRush ? RushSpeedRate : 1f);
        summon.transform.position = Vector3.MoveTowards(summon.transform.position, linePosition, moveSpeed * Time.deltaTime);
        summon.SkeletonAnim.timeScale = isRush ? RushAnimationRate : 1f;
        // 옆이나 뒤로 움직여도 적을 바라봄
        summon.LookAt(targetPosition);
        summon.UpdateSortingOrder();
    }

    // 줄의 중심 : 타겟에서 주인 쪽으로 StandDistance. 살아 있는 방패병 순서대로 좌우에 나란히, 두 줄이면 앞줄을 먼저 채움
    Vector3 GetLinePosition(Vector3 _targetPosition)
    {
        int index = 0;
        int count = 0;
        foreach (CharacterBase character in InGameCharacterManager.Instance.Summons)
        {
            Character_Summon other = (Character_Summon)character;
            if (other.State == State.Dead || !other.IsShield || other.Owner != summon.Owner)
                continue;

            if (character == summon)
                index = count;
            count++;
        }

        int perRow = count >= TwoRowCount ? (count + 1) / 2 : count;
        int row = index / perRow;
        int rowCount = Mathf.Min(perRow, count - row * perRow);
        Vector2 direction = (_targetPosition - summon.Owner.transform.position).normalized;
        Vector2 side = new Vector2(-direction.y, direction.x);
        Vector2 position = (Vector2)_targetPosition - direction * (StandDistance + row * RowSpacing) + side * ((index % perRow - (rowCount - 1) * 0.5f) * LineSpacing);
        return InGameMapManager.Instance.ClampPosition(position);
    }
}

public class Character_Summon_Attack : FSM
{
    Character_Summon summon = null;
    // 투사체 조준 위치 : 공격을 시작할 때 타겟 몸통, 쏘는 순간 타겟이 살아 있으면 그 위치 (먼저 죽어도 그쪽으로 쏨)
    Vector3 aimPosition = Vector3.zero;
    public Character_Summon_Attack(Character_Summon _parent) : base(_parent)
    {
        summon = _parent;
        summon.SkeletonAnim.AnimationState.Event += HandleAnimEvent;
        summon.SkeletonAnim.AnimationState.Complete += HandleAnimComplete;
    }

    public override void Enter()
    {
        Attack();
    }

    void Attack()
    {
        if (!summon.IsValidTarget)
        {
            summon.ChangeState(State.Idle);
            return;
        }

        aimPosition = summon.Target.Bone_BodyTr.position;
        summon.LookAt(summon.Target.transform.position);
        summon.PlayAnimation(summon.AttackAnimation, false, (float)summon.Status.GetValue(StatType.AttackSpeed));
    }

    // 공격 애니메이션의 damage 이벤트 시점에 타겟 타격. 투사체는 타겟이 이미 죽었어도 조준 위치로 쏨 (닿은 상대를 타격)
    void HandleAnimEvent(TrackEntry _trackEntry, Spine.Event _e)
    {
        if (summon.State != State.Attack || _e.Data.Name != "damage")
            return;

        BigDouble damage = summon.Status.GetValue(StatType.Attack);
        if (string.IsNullOrEmpty(summon.ProjectileKey))
        {
            if (summon.IsValidTarget)
            {
                summon.Target.TakeDamage(damage, summon);
                ObjectPoolManager.Instance.GetObject<HitEffect>("Effect").Setup(summon.Target.Bone_BodyTr.position, summon.SkeletonAnim.Skeleton.ScaleX < 0f, 0);
            }
            return;
        }
        if (summon.IsValidTarget)
            aimPosition = summon.Target.Bone_BodyTr.position;
        ObjectPoolManager.Instance.GetObject<ProjectileBase>("Projectile", summon.ProjectileKey).Fire(summon.Bone_BodyTr.position, aimPosition, damage, summon);
    }

    // 주인 타겟이 바뀌었으면 Idle 에서 다시 찾음
    void HandleAnimComplete(TrackEntry _trackEntry)
    {
        if (summon.State != State.Attack || _trackEntry.Animation.Name != summon.AttackAnimation)
            return;

        if (summon.IsTargetInAttackRange && summon.FindTarget() == summon.Target)
            Attack();
        else
            summon.ChangeState(State.Idle);
    }
}

public class Character_Summon_Dead : FSM
{
    Character_Summon summon = null;
    public Character_Summon_Dead(Character_Summon _parent) : base(_parent)
    {
        summon = _parent;
        summon.SkeletonAnim.AnimationState.Complete += HandleAnimComplete;
    }

    public override void Enter()
    {
        summon.PlayAnimation("dead", false);
    }

    // 종료 시 InGameCharacterManager 가 풀로 반환
    void HandleAnimComplete(TrackEntry _trackEntry)
    {
        if (summon.State == State.Dead && _trackEntry.Animation.Name == "dead")
            summon.CompleteDead();
    }
}
