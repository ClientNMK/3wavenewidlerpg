using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 한 줄 안내 : 0.15초 나타나고 마지막 0.5초 사라짐 (전체 길이 = tweener.Duration). 잠금 안내는 자물쇠, 그 외는 알림 아이콘
public class UIToastMessagePanel : UIPanel
{
    const float AppearTime = 0.15f;
    const float FadeTime = 0.5f;

    [SerializeField] RectTransform messagePanel = null;
    [SerializeField] TMP_Text messageText = null;
    [SerializeField] Image iconImage = null;
    // 0 알림, 1 잠금
    [SerializeField] Sprite[] iconSprites = null;

    [SerializeField] UI_Tweener tweener = null;
    [SerializeField] CanvasGroup canvasGroup = null;

    float time = 0;
    bool bShowMessage = false;

    public override void Init()
    {
        if (bInitialized)
            return;

        bShowMessage = false;
        SetActiveMessagePanel(false);

        bInitialized = true;
    }

    public void ShowMessage(string _strText, bool _isLock)
    {
        SetActiveMessagePanel(true);
        messageText.text = _strText;
        iconImage.sprite = iconSprites[_isLock ? 1 : 0];
        canvasGroup.alpha = 0;
        time = 0;
        tweener.StartTween(() =>
        {
            SetActiveMessagePanel(false);
            bShowMessage = false;

            ClosePanel();
        });
        StopAllCoroutines();
        StartCoroutine(Cor_MoveProcess());
    }

    void SetActiveMessagePanel(bool _bActive)
    {
        if (messagePanel != null && messagePanel.gameObject.activeSelf != _bActive)
        {
            messagePanel.gameObject.SetActive(_bActive);
        }
    }
    private IEnumerator Cor_MoveProcess()
    {
        float du = tweener.Duration;
        while (true)
        {
            time += Time.deltaTime;
            canvasGroup.alpha = Mathf.Clamp01(Mathf.Min(time / AppearTime, (du - time) / FadeTime));
            if (time >= du)
                yield break;
            yield return null;
        }
    }
    //IEnumerator CoCheckTimer()
    //{
    //    bShowMessage = true;
    //    Vector3 scale = new Vector3(1, 0, 1);
    //    messagePanel.transform.localScale = scale;
    //    while (true)
    //    {
    //        scale.y = animCurve.Evaluate(fCurShowTime / fShowTimeLength);
    //        messagePanel.transform.localScale = scale;

    //        fCurShowTime += Time.deltaTime;
    //        if (fCurShowTime >= fShowTimeLength)
    //            break;
    //        yield return null;
    //    }

    //    messagePanel.transform.localScale = scale = Vector3.one;
    //    SetActiveMessagePanel(false);
    //    bShowMessage = false;
    //    fCurShowTime = 0;

    //    ClosePanel();
    //}
}
