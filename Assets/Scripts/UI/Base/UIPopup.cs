using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class UIPopup : UIBase
{
    public string PopupName { get; set; } = "";

    [SerializeField] protected Button touchPanel = null;
    // 있으면 열 때 아래에서 밀려 올라옴
    [SerializeField] protected RectTransform slideTarget = null;
    // 열 때 뒤 화면 흐림 (하단 메인 메뉴 팝업은 끔)
    [SerializeField] bool isBlur = true;
    public bool IsBlur => isBlur;
    const float SlideDuration = 0.25f;
    Vector2 slidePosition = Vector2.zero;

    public Action OnCloseOnce = null;

    virtual public void Init()
    {
        if (touchPanel != null)
            touchPanel.onClick.AddListener(OnClickBackButton);
        if (slideTarget != null)
            slidePosition = slideTarget.anchoredPosition;
        bInitialized = true;
    }
    virtual public void Setup()
    {
        if (!bInitialized)
            Init();
    }

    virtual public void ShowPopup()
    {
        gameObject.SetActive(true);
        Setup();
        if (slideTarget != null)
            StartCoroutine(CoSlide());
    }

    // 자기 높이만큼 아래에서 제자리로 (끝에서 감속)
    IEnumerator CoSlide()
    {
        float startY = slidePosition.y - slideTarget.rect.height;
        for (float time = 0f; time < SlideDuration; time += Time.unscaledDeltaTime)
        {
            slideTarget.anchoredPosition = new Vector2(slidePosition.x, Mathf.Lerp(startY, slidePosition.y, 1f - Mathf.Pow(1f - time / SlideDuration, 3f)));
            yield return null;
        }
        slideTarget.anchoredPosition = slidePosition;
    }
    virtual public void ClosePopup()
    {
        gameObject.SetActive(false);
        OnCloseOnce?.Invoke();
        OnCloseOnce = null;
    }

    virtual public void OnClickBackButton()
    {
        PopupManager.Instance.ClosePopup(this);
    }
}
