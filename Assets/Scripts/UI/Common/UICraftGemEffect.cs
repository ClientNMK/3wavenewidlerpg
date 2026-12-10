using UnityEngine;
using UnityEngine.UI;

// 대장간 보석 연출 (시안 빛 파동, 2.4초 반복) : 뒤 빛 숨쉬기, 빛줄기 회전, 보석에서 퍼지는 빛 고리, 대각 광택 한 번, 광택 뒤 테두리 별.
// 없는 층은 비워 둠 (하단 메뉴 보석은 빛줄기·고리 없음). 보석 속불 일렁임은 보석 RawImage 의 UI/CraftGemShimmer 머티리얼
public class UICraftGemEffect : MonoBehaviour
{
    const float Period = 2.4f;
    const float RaysSpeed = 12.5f;
    const float ShineStart = 0.42f, ShineLength = 0.32f;
    const float StarStart = 0.76f, StarLength = 0.2f;
    const float HitTime = 0.2f, HitScale = 0.12f;

    [SerializeField] Graphic glowImage = null;
    [SerializeField] RectTransform raysTransform = null;
    [SerializeField] Graphic[] ringImages = null;
    // 고리가 퍼지는 최대 배율
    [SerializeField] float ringScale = 2.1f;
    // 보석 모양 마스크 안에서 왼쪽 → 오른쪽으로 지나가는 띠
    [SerializeField] RectTransform shineTransform = null;
    [SerializeField] float shineDistance = 200f;
    [SerializeField] Graphic starImage = null;
    // 제작할 때 튕김
    [SerializeField] RectTransform gemTransform = null;

    float glowAlpha = 0f;
    float hitTime = 0f;

    void Awake()
    {
        if (glowImage != null)
            glowAlpha = glowImage.color.a;
    }

    void Update()
    {
        float t = Time.time % Period / Period;
        if (glowImage != null)
            SetAlpha(glowImage, glowAlpha * (0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * t)));
        if (raysTransform != null)
            raysTransform.localEulerAngles = new Vector3(0f, 0f, -RaysSpeed * Time.time);
        for (int i = 0; i < ringImages.Length; i++)
        {
            float p = (t + (float)i / ringImages.Length) % 1f;
            ringImages[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, ringScale, p);
            SetAlpha(ringImages[i], Mathf.Pow(1f - p, 1.5f));
        }
        if (shineTransform != null)
        {
            float p = (t - ShineStart + 1f) % 1f / ShineLength;
            shineTransform.gameObject.SetActive(p < 1f);
            shineTransform.anchoredPosition = new Vector2(Mathf.Lerp(-shineDistance, shineDistance, p), 0f);
        }
        if (starImage != null)
        {
            float p = (t - StarStart + 1f) % 1f / StarLength;
            float a = p < 1f ? Mathf.Sin(Mathf.PI * p) : 0f;
            SetAlpha(starImage, a);
            starImage.rectTransform.localScale = Vector3.one * (0.5f + 0.5f * a);
        }
        if (gemTransform != null && hitTime > 0f)
        {
            hitTime = Mathf.Max(0f, hitTime - Time.unscaledDeltaTime);
            gemTransform.localScale = Vector3.one * (1f + HitScale * hitTime / HitTime);
        }
    }

    public void Hit() => hitTime = HitTime;

    static void SetAlpha(Graphic _graphic, float _alpha)
    {
        Color color = _graphic.color;
        color.a = _alpha;
        _graphic.color = color;
    }
}
