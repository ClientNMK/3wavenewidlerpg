using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 성장 강화·레벨업 연출 : 줄을 훑는 빛, 테두리 빛, 아이콘 고리, 레벨 글자 튐, 떠오르는 글자. 강화할 때마다 처음부터
// 스크롤 마스크에 잘리지 않게 그래픽은 Maskable 을 끄고, 아래 줄에 가리지 않게 Canvas 를 팝업보다 한 칸 위로 그림
public class UIInGameGrowthEffect : MonoBehaviour
{
    const float SweepTime = 0.35f;
    const float PopTime = 0.2f;
    const float PopScale = 0.35f;
    const float FloatDistance = 40f;
    // 처음 켤 때처럼 긴 프레임 하나에 연출 시간이 다 지나가 바로 꺼지지 않게 한 프레임 시간 상한
    const float MaxFrameTime = 1f / 30f;

    [SerializeField] float duration = 0.6f;
    [SerializeField] Canvas canvas = null;
    [SerializeField] Image sweepImage = null;
    [SerializeField] Image edgeImage = null;
    [SerializeField] Image ringImage = null;
    [SerializeField] Image haloImage = null;
    [SerializeField] CanvasGroup floatGroup = null;
    [SerializeField] TMP_Text floatText = null;
    [SerializeField] Transform popTarget = null;

    Vector3 floatPosition = Vector3.zero;
    float curTime = 0f;

    void Awake() => floatPosition = floatGroup.transform.localPosition;

    void OnDisable() => popTarget.localScale = Vector3.one;

    public void Play(string _text)
    {
        Canvas parentCanvas = transform.parent.GetComponentInParent<Canvas>();
        canvas.sortingLayerID = parentCanvas.sortingLayerID;
        canvas.sortingOrder = parentCanvas.sortingOrder + 1;
        floatText.text = _text;
        curTime = 0f;
        gameObject.SetActive(true);
    }

    void Update()
    {
        curTime += Mathf.Min(Time.unscaledDeltaTime, MaxFrameTime);
        if (curTime >= duration)
        {
            gameObject.SetActive(false);
            return;
        }

        float t = curTime / duration;
        float sweep = Mathf.Min(curTime / SweepTime, 1f);
        sweepImage.rectTransform.anchoredPosition = new Vector2((sweep - 0.5f) * ((RectTransform)transform).rect.width, 0f);
        SetAlpha(sweepImage, Mathf.Sin(sweep * Mathf.PI));
        SetAlpha(edgeImage, 1f - t);
        ringImage.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.6f, 1f - (1f - t) * (1f - t));
        SetAlpha(ringImage, 1f - t);
        SetAlpha(haloImage, (1f - t) * (1f - t));

        Vector3 pop = Vector3.one * (1f + PopScale * Mathf.Max(0f, 1f - curTime / PopTime));
        popTarget.localScale = pop;
        floatGroup.transform.localScale = pop;
        floatGroup.transform.localPosition = floatPosition + Vector3.up * (FloatDistance * t);
        floatGroup.alpha = 1f - t * t;
    }

    static void SetAlpha(Image _image, float _alpha)
    {
        Color color = _image.color;
        color.a = _alpha;
        _image.color = color;
    }
}
