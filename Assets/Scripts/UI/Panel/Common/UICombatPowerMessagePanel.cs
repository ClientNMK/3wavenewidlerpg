using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 전투력 변화 : 전체 값이 이전 값에서 굴러 올라가고, 변화량은 화살표 칩 (보이는 동안 같은 방향이면 누적). 0.15초 나타나고 마지막 0.5초 사라짐
public class UICombatPowerMessagePanel : UIPanel
{
    const float RollTime = 0.4f;
    const float AppearTime = 0.15f;
    const float FadeTime = 0.5f;
    static readonly Color UpColor = new Color(0.59f, 0.94f, 0.55f);
    static readonly Color DownColor = new Color(1f, 0.51f, 0.47f);

    [SerializeField] RectTransform textPanelContent = null;
    [SerializeField] Image bgImage = null;
    // 변화량 칩 : 0 증가, 1 감소
    [SerializeField] Sprite[] bgSprites = null;
    [SerializeField] Image arrowImage = null;
    [SerializeField] TMP_Text combatPowerText = null;
    [SerializeField] TMP_Text changeValueText = null;
    [SerializeField] UI_Tweener tweener = null;
    [SerializeField] CanvasGroup canvasGroup = null;
    float time = 0;
    double rollFrom = 0;
    double rollTo = 0;
    float rollTime = RollTime;

    float fCurShowTime = 0f;
    float fShowTimeLength = 0.1f;
    bool bShowMessage = false;

    BigDouble changedValue = BigDouble.Zero;

    public override void Init()
    {
        if (bInitialized)
            return;

        canvasGroup.alpha = 1;
        bShowMessage = false;
        SetActiveMessagePanel(false);

        bInitialized = true;
    }

    public void ShowMessage(BigDouble _combatPower, BigDouble _changedValue)
    {
        // 굴러가는 중이면 지금 보이는 값부터
        rollFrom = bShowMessage ? rollFrom + (rollTo - rollFrom) * (rollTime / RollTime) : (_combatPower - _changedValue).ToDouble();
        rollTo = _combatPower.ToDouble();
        rollTime = 0f;
        combatPowerText.text = GameUtils.GameUtils.ToCurrencyString(rollFrom);
        if (bShowMessage == false)
            changedValue = _changedValue;
        else if ((changedValue > BigDouble.Zero && _changedValue < BigDouble.Zero) ||
            (changedValue < BigDouble.Zero && _changedValue > BigDouble.Zero))
            changedValue = _changedValue;
        else
            changedValue += _changedValue;

        SetChangedValuePanel();

        bShowMessage = true;
        SetActiveMessagePanel(true);
        canvasGroup.alpha = 1;

        tweener.StartTween(() =>
        {
            SetActiveMessagePanel(false);
            bShowMessage = false;
            fCurShowTime = 0;
            changedValue = BigDouble.Zero;

            ClosePanel();
        });

        time = 0f;
        StopAllCoroutines();
        StartCoroutine(Cor_MoveProcess());
    }

    void SetChangedValuePanel()
    {
        changeValueText.text = (changedValue >= BigDouble.Zero) ?
            string.Format("+{0}", GameUtils.GameUtils.ToCurrencyString(changedValue)) :
            string.Format("{0}", GameUtils.GameUtils.ToCurrencyString(changedValue));

        bool isUp = changedValue >= BigDouble.Zero;
        bgImage.sprite = isUp ? bgSprites[0] : bgSprites[1];
        arrowImage.transform.localRotation = Quaternion.Euler(0f, 0f, isUp ? 0f : 180f);
        changeValueText.color = arrowImage.color = isUp ? UpColor : DownColor;

        LayoutRebuilder.ForceRebuildLayoutImmediate(changeValueText.rectTransform);
        LayoutRebuilder.ForceRebuildLayoutImmediate(textPanelContent);
    }

    void SetActiveMessagePanel(bool _bActive)
    {
        if (textPanelContent != null && textPanelContent.gameObject.activeSelf != _bActive)
        {
            textPanelContent.gameObject.SetActive(_bActive);
        }
    }
    
    WaitForSeconds wfs = new WaitForSeconds(0.9f);
    IEnumerator CoCheckTimer()
    {
        bShowMessage = true;
        SetActiveMessagePanel(true);
        yield return wfs;
        while (true)
        {
            canvasGroup.alpha -= Time.deltaTime * 10;
            if (fCurShowTime >= fShowTimeLength)
                break;
            yield return null;
        }
        SetActiveMessagePanel(false);
        bShowMessage = false;
        fCurShowTime = 0;
        changedValue = BigDouble.Zero;

        ClosePanel();
    }
    private IEnumerator Cor_MoveProcess()
    {
        float du = tweener.Duration;
        while (true)
        {
            time += Time.deltaTime;
            canvasGroup.alpha = Mathf.Clamp01(Mathf.Min(time / AppearTime, (du - time) / FadeTime));
            if (rollTime < RollTime)
            {
                rollTime = Mathf.Min(rollTime + Time.deltaTime, RollTime);
                combatPowerText.text = GameUtils.GameUtils.ToCurrencyString(rollFrom + (rollTo - rollFrom) * (rollTime / RollTime));
            }
            if (time >= du)
                yield break;
            yield return null;
        }
    }
}
