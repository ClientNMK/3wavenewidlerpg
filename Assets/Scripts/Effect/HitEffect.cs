using UnityEngine;
using Spine.Unity;

// 타격 이펙트 (Spine : HitEffect, hit_0~hit_4). 주인공 평타는 전직 단계(그 위 단계는 hit_4), 소환수 공격은 hit_0. 프리팹 : Resources/Prefabs/Effect/HitEffect
// 맞은 캐릭터의 몸통(Bone_BodyTr)에 그림 중심을 맞춤. 끝나면 풀로 반환
public class HitEffect : MonoBehaviour
{
    const int MaxAnimationIdx = 4;
    // 그림 중심이 루트(그림 아래 가운데)에서 64px 위
    const float CenterHeight = 0.64f;

    [SerializeField] SkeletonAnimation skeletonAnim = null;

    void Awake()
    {
        skeletonAnim.Initialize(false);
        skeletonAnim.AnimationState.Complete += _ => ObjectPoolManager.Instance.ReturnObject(gameObject);
    }

    // _position : 그림 중심 자리, _flipX : 왼쪽으로 때릴 때, _tier : hit_ 번호
    public void Setup(Vector3 _position, bool _flipX, int _tier)
    {
        transform.position = _position + Vector3.down * CenterHeight;
        skeletonAnim.Skeleton.ScaleX = _flipX ? -1f : 1f;
        skeletonAnim.AnimationState.SetAnimation(0, $"hit_{Mathf.Min(_tier, MaxAnimationIdx)}", false);
    }
}
