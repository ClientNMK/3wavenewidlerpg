using UnityEngine;
using Spine;
using Spine.Unity;

// 불화살 비 (Spine : FireArrowRain). 사용 시점의 타겟 위치에 깔리고, damage 이벤트마다 타원 안의 상대 팀 전부 타격
public class Skill_001 : SkillBase
{
    // 그림의 타원 반지름 (스케일 1 기준). 프리팹 스케일을 바꾸면 판정도 같이 커짐
    const float AreaX = 1.18f;
    const float AreaY = 0.4f;

    // 바닥(불꽃 테두리)과 화살은 정렬 레이어가 달라 같은 SkeletonData 를 두 오브젝트로 나눠 재생. damage 이벤트는 화살 쪽
    [SerializeField] SkeletonAnimation groundSkeletonAnim = null;
    [SerializeField] SkeletonAnimation arrowSkeletonAnim = null;

    public override void Init()
    {
        base.Init();
        arrowSkeletonAnim.AnimationState.Event += HandleAnimEvent;
        arrowSkeletonAnim.AnimationState.Complete += HandleAnimComplete;
    }

    public override void UseSkill(InGameSkillData _skillData)
    {
        base.UseSkill(_skillData);

        transform.position = eventInstigator.Target.transform.position;
        // 아트는 오른쪽을 봄 : 화살이 사용한 캐릭터의 등 뒤쪽 하늘에서 날아옴
        arrowSkeletonAnim.Skeleton.ScaleX = eventInstigator.SkeletonAnim.Skeleton.ScaleX;
        int sortingOrder = Mathf.RoundToInt(-transform.position.y * 100);
        foreach (MeshRenderer skeletonRenderer in SkeletonRenderers)
            skeletonRenderer.sortingOrder = sortingOrder;
        groundSkeletonAnim.AnimationState.SetAnimation(0, "ground", false);
        arrowSkeletonAnim.AnimationState.SetAnimation(0, "arrow", false);
    }

    void HandleAnimEvent(TrackEntry _trackEntry, Spine.Event _e)
    {
        if (_e.Data.Name != "damage" || eventInstigator.State == State.Dead)
            return;

        Vector2 position = transform.position;
        float radius = AreaX * transform.localScale.x;
        BigDouble damage = GetDamage();
        InGameCharacterManager.Instance.FindTargets(eventInstigator, position, radius, targets);
        foreach (CharacterBase target in targets)
        {
            // 세로를 가로 비율로 늘려 원으로 판정
            Vector2 delta = (Vector2)target.transform.position - position;
            delta.y *= AreaX / AreaY;
            if (delta.magnitude < radius)
                target.TakeDamage(damage, eventInstigator);
        }
    }

    void HandleAnimComplete(TrackEntry _trackEntry)
    {
        Release();
    }
}
