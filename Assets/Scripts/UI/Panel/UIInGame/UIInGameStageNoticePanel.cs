using System;
using System.Collections;
using UnityEngine;
using TMPro;

// 화면 가운데 금선 띠 문구 (보스 도전, 스테이지 클리어) : 나타나서 잠시 머문 뒤 사라짐. 입력은 막지 않음
public class UIInGameStageNoticePanel : MonoBehaviour
{
    const float FadeInTime = 0.25f;
    const float HoldTime = 1.2f;
    const float FadeOutTime = 0.4f;

    [SerializeField] CanvasGroup canvasGroup = null;
    [SerializeField] TMP_Text labelText = null;
    [SerializeField] TMP_Text titleText = null;
    [SerializeField] TMP_Text descText = null;

    // _onComplete : 다 사라진 뒤
    public void Show(string _label, string _title, string _desc, Action _onComplete = null)
    {
        labelText.text = _label;
        titleText.text = _title;
        descText.text = _desc;
        gameObject.SetActive(true);
        StopAllCoroutines();
        StartCoroutine(CoShow(_onComplete));
    }

    IEnumerator CoShow(Action _onComplete)
    {
        float total = FadeInTime + HoldTime + FadeOutTime;
        for (float time = 0f; time < total; time += Time.deltaTime)
        {
            canvasGroup.alpha = Mathf.Clamp01(Mathf.Min(time / FadeInTime, (total - time) / FadeOutTime));
            yield return null;
        }
        gameObject.SetActive(false);
        _onComplete?.Invoke();
    }
}
