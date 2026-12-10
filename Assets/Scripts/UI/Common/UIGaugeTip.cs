using UnityEngine;
using UnityEngine.UI;

// 게이지 끝 빛 : 가로 채움(Filled) 이미지에 붙여 자식 tip 을 채워진 끝으로 옮김 (타이틀 게이지처럼 얇은 선 위 고정 크기 빛). 비었거나 다 차면 숨김
public class UIGaugeTip : MonoBehaviour
{
    const float GlowSize = 80f;

    [SerializeField] Image fillImage = null;
    [SerializeField] RectTransform tipTransform = null;

    void LateUpdate()
    {
        float fill = fillImage.fillAmount;
        bool isShow = fill > 0f && fill < 1f;
        if (tipTransform.gameObject.activeSelf != isShow)
            tipTransform.gameObject.SetActive(isShow);
        tipTransform.anchorMin = tipTransform.anchorMax = new Vector2(fill, 0.5f);
        tipTransform.sizeDelta = Vector2.one * GlowSize;
    }
}
