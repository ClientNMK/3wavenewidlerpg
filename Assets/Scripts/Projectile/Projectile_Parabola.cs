using UnityEngine;

// 포물선 궤적 : 중간에서 이동 거리 * heightRate 만큼 떠오름. 떠오르면 조준 위치(쏠 때의 타겟 몸통)에 떨어짐
public class Projectile_Parabola : ProjectileBase
{
    [SerializeField] float heightRate = 0.3f;

    protected override Vector3 GetEndPosition(Vector3 _startPosition, Vector3 _aimPosition)
    {
        return heightRate > 0f ? _aimPosition : base.GetEndPosition(_startPosition, _aimPosition);
    }

    protected override Vector3 GetPosition(float _t)
    {
        float height = Vector2.Distance(startPosition, endPosition) * heightRate;
        return base.GetPosition(_t) + Vector3.up * (height * 4f * _t * (1f - _t));
    }
}
