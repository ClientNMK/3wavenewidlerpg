using System.Collections.Generic;
using UnityEngine;

// 프리팹 경로 : Resources/Prefabs/Projectile/{key}. 아트는 오른쪽을 봄
// 쏠 때의 조준 방향으로 곧게 maxDistance 만큼 날아가며 처음 닿은 상대 팀을 타격, 못 맞히면 끝에서 사라짐 (타겟이 먼저 죽어도 발사). 끝점·궤적은 하위 클래스에서 GetEndPosition·GetPosition 으로 바꿈
public class ProjectileBase : MonoBehaviour
{
    // 상대 몸통(Bone_BodyTr)에 이 거리 안이면 맞음. 후보는 발밑 기준 SearchRadius 안에서만 찾음
    const float HitRadius = 0.6f;
    const float SearchRadius = 3f;
    static readonly List<CharacterBase> hits = new();

    [SerializeField] float moveSpeed = 10f;
    [SerializeField] float maxDistance = 8f;
    [SerializeField] TrailRenderer trailRenderer = null;

    protected Vector3 startPosition = Vector3.zero;
    protected Vector3 endPosition = Vector3.zero;
    CharacterBase eventInstigator = null;
    BigDouble damage = BigDouble.Zero;
    float curTime = 0f;
    float timeLength = 0f;

    // _aimPosition : 쏘는 순간의 타겟 몸통 위치, _eventInstigator : 투사체를 쏜 캐릭터
    public void Fire(Vector3 _startPosition, Vector3 _aimPosition, BigDouble _damage, CharacterBase _eventInstigator)
    {
        startPosition = _startPosition;
        endPosition = GetEndPosition(_startPosition, _aimPosition);
        eventInstigator = _eventInstigator;
        damage = _damage;
        curTime = 0f;
        timeLength = Vector2.Distance(startPosition, endPosition) / moveSpeed;
        SetProgress(0f);
        // 풀에서 다시 꺼냈을 때 이전 위치에서 궤적이 이어지지 않게
        trailRenderer.Clear();
    }

    virtual protected Vector3 GetEndPosition(Vector3 _startPosition, Vector3 _aimPosition)
    {
        return _startPosition + (_aimPosition - _startPosition).normalized * maxDistance;
    }

    // _t : 진행도 (0 : 발사 위치, 1 : 끝점)
    virtual protected Vector3 GetPosition(float _t)
    {
        return Vector3.LerpUnclamped(startPosition, endPosition, _t);
    }

    void SetProgress(float _t)
    {
        Vector3 position = GetPosition(_t);
        Vector3 direction = GetPosition(_t + 0.01f) - position;
        transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
    }

    void Update()
    {
        curTime += Time.deltaTime;
        SetProgress(Mathf.Min(curTime / timeLength, 1f));
        InGameCharacterManager.Instance.FindTargets(eventInstigator, transform.position, SearchRadius, hits);
        foreach (CharacterBase hit in hits)
        {
            if (Vector2.Distance(hit.Bone_BodyTr.position, transform.position) > HitRadius)
                continue;
            hit.TakeDamage(damage, eventInstigator);
            ObjectPoolManager.Instance.GetObject<HitEffect>("Effect").Setup(hit.Bone_BodyTr.position, endPosition.x < startPosition.x, 0);
            ObjectPoolManager.Instance.ReturnObject(gameObject);
            return;
        }
        if (curTime >= timeLength)
            ObjectPoolManager.Instance.ReturnObject(gameObject);
    }
}
