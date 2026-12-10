using UnityEngine;

// 대쉬 잔상(그림자 분신). 프리팹 : Resources/Prefabs/Effect/DashGhost, 그림 : Resources/Textures/Aura/T{전직 단계}/ghost
// 놓인 자리에서 옅어지다 풀로 반환
public class DashGhost : MonoBehaviour
{
    [SerializeField] SpriteRenderer spriteRenderer = null;

    const float StartAlpha = 1f;
    const float LifeTime = 0.75f;

    float curTime = 0f;

    // _flipX : 캐릭터가 왼쪽을 볼 때. 정렬은 캐릭터와 같은 기준에서 한 칸 뒤
    public void Setup(Vector3 _position, bool _flipX)
    {
        // 오라가 없는 0 단계는 T1 그림
        int tier = Mathf.Max(CharacterAura.Tier, 1);
        spriteRenderer.sprite = ResourceManager.Instance.Load<Sprite>($"Textures/Aura/T{tier}/ghost");
        transform.position = _position;
        spriteRenderer.flipX = _flipX;
        spriteRenderer.sortingOrder = Mathf.RoundToInt(-_position.y * 100) - 1;
        curTime = 0f;
    }

    void Update()
    {
        curTime += Time.deltaTime;
        // 앞쪽은 진하게 유지하다 끝에서 빠르게 사라짐
        float rate = curTime / LifeTime;
        spriteRenderer.color = new Color(1f, 1f, 1f, StartAlpha * (1f - rate * rate));

        if (curTime >= LifeTime)
            ObjectPoolManager.Instance.ReturnObject(gameObject);
    }
}
