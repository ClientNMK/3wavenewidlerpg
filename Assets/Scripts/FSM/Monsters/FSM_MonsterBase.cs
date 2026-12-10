using UnityEngine;

// 몬스터 공용 상태 : 탐지 거리 안의 메인 캐릭터 추적(도망형은 도망), 없으면 주변 배회
public class Monster_Idle : FSM
{
    // 타겟이 없으면 이 시간 후 배회
    const float WanderDelay = 3f;

    MonsterBase monster = null;
    float delayTime = 0f;
    public Monster_Idle(MonsterBase _parent) : base(_parent) { monster = _parent; }

    public override void Enter()
    {
        monster.Target = null;
        delayTime = 0f;
        if (monster.SkeletonAnim.AnimationName != "idle")
            monster.PlayAnimation("idle", true);
    }

    public override void Update()
    {
        // 전투 시작 전(보스 도전 연출 등)에는 대기
        if (!InGameManager.Instance.CurController.isStartGame)
            return;

        if (!monster.IsValidTarget)
        {
            monster.Target = monster.FindTarget();
            if (monster.Target == null)
            {
                // 보스 스테이지는 대열 유지
                if (InGameManager.Instance.CurInGameType == InGameType.Stage_Boss)
                    return;

                delayTime += Time.deltaTime;
                if (delayTime >= WanderDelay)
                    monster.ChangeState(State.Move);
                return;
            }
            monster.LookAt(monster.Target.transform.position);
        }

        monster.ChangeState(monster.IsTargetInAttackRange ? State.Attack : State.Move);
    }
}

public class Monster_Move : FSM
{
    const float WanderRadius = 2f;
    // 추적 중 0.5초마다 더 가까운 상대(메인 캐릭터/소환수)로 교체. 0.5 이상 가까울 때만 바꿔 둘 사이를 오가지 않게 함
    const float SearchInterval = 0.5f;
    const float TargetChangeMinDistance = 0.5f;

    MonsterBase monster = null;
    float searchTime = 0f;
    Vector3 wanderCenter = Vector3.zero;
    Vector3 wanderPosition = Vector3.zero;
    bool isWander = false;
    public Monster_Move(MonsterBase _parent) : base(_parent) { monster = _parent; }

    public override void Enter()
    {
        isWander = false;
        searchTime = 0f;
        wanderCenter = monster.transform.position;
        monster.PlayAnimation("move", true);
    }

    public override void Update()
    {
        if (!monster.IsValidTarget)
        {
            Wander();
            return;
        }

        searchTime += Time.deltaTime;
        if (searchTime > SearchInterval)
        {
            searchTime = 0f;
            RefreshTarget();
        }

        bool isRunAway = monster.MonsterData.Monster_Detection_Type == MonsterDetectionType.DetectRunAway;
        if (!isRunAway && monster.IsTargetInAttackRange)
        {
            monster.ChangeState(State.Attack);
            return;
        }

        // 탐지 거리를 벗어나면 추적/도망 중단 (레이드 수호석은 거리와 상관없이 향함)
        if (monster.Target != InGameCharacterManager.Instance.Stone && Vector2.Distance(monster.transform.position, monster.Target.transform.position) > monster.DetectionRange)
        {
            monster.ChangeState(State.Idle);
            return;
        }

        Vector3 targetPosition = monster.Target.transform.position;
        MoveTo(isRunAway ? 2 * monster.transform.position - targetPosition : targetPosition);
    }

    void RefreshTarget()
    {
        Vector3 position = monster.transform.position;
        CharacterBase nearest = monster.FindTarget();
        if (nearest == null || nearest == monster.Target)
            return;

        if (Vector2.Distance(nearest.transform.position, position) + TargetChangeMinDistance < Vector2.Distance(monster.Target.transform.position, position))
            monster.Target = nearest;
    }

    void Wander()
    {
        monster.Target = monster.FindTarget();
        if (monster.Target != null)
        {
            monster.ChangeState(State.Idle);
            return;
        }

        if (!isWander)
        {
            wanderPosition = InGameMapManager.Instance.ClampPosition(wanderCenter + (Vector3)(Random.insideUnitCircle * WanderRadius));
            isWander = true;
        }

        if (Vector2.Distance(monster.transform.position, wanderPosition) <= 0.1f)
        {
            monster.ChangeState(State.Idle);
            return;
        }

        MoveTo(wanderPosition);
    }

    void MoveTo(Vector3 _position)
    {
        Vector3 direction = (_position - monster.transform.position).normalized;
        monster.transform.position = InGameMapManager.Instance.ClampPosition(
            monster.transform.position + direction * (float)monster.Status.GetValue(StatType.MoveSpeed) * Time.deltaTime);
        monster.LookAt(_position);
        monster.UpdateSortingOrder();
    }
}
