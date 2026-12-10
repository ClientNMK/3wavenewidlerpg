using Spine;

public class Monster_Stage_Attack : FSM
{
    MonsterBase monster = null;
    public Monster_Stage_Attack(MonsterBase _parent) : base(_parent)
    {
        monster = _parent;
        monster.SkeletonAnim.AnimationState.Event += HandleAnimEvent;
        monster.SkeletonAnim.AnimationState.Complete += HandleAnimComplete;
    }

    public override void Enter()
    {
        Attack();
    }

    void Attack()
    {
        if (!monster.IsValidTarget)
        {
            monster.ChangeState(State.Idle);
            return;
        }

        monster.LookAt(monster.Target.transform.position);
        monster.PlayAnimation("attack", false, (float)monster.Status.GetValue(StatType.AttackSpeed));
    }

    // 공격 애니메이션의 damage 이벤트 시점에 타겟 타격
    void HandleAnimEvent(TrackEntry _trackEntry, Event _e)
    {
        if (monster.State != State.Attack || _e.Data.Name != "damage" || !monster.IsValidTarget)
            return;

        BigDouble damage = monster.Status.GetValue(StatType.Attack);
        monster.Target.TakeDamage(damage, monster);
    }

    void HandleAnimComplete(TrackEntry _trackEntry)
    {
        if (monster.State != State.Attack || _trackEntry.Animation.Name != "attack")
            return;

        if (monster.IsTargetInAttackRange)
            Attack();
        else
            monster.ChangeState(State.Idle);
    }
}

public class Monster_Stage_Dead : FSM
{
    MonsterBase monster = null;
    public Monster_Stage_Dead(MonsterBase _parent) : base(_parent)
    {
        monster = _parent;
        monster.SkeletonAnim.AnimationState.Complete += HandleAnimComplete;
    }

    public override void Enter()
    {
        monster.PlayAnimation("dead", false);
    }

    // 종료 시 InGameController 가 풀로 반환
    void HandleAnimComplete(TrackEntry _trackEntry)
    {
        if (monster.State == State.Dead && _trackEntry.Animation.Name == "dead")
            monster.CompleteDead();
    }
}
