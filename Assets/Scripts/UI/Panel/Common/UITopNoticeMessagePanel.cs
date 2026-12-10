using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

// 상단 알림 : 위에서 내려와(0.25초) 2초 뒤 올라감(0.15초, 나갈 때 더 빠르게). 안내 문구가 없으면 제목만
public class UITopNoticeMessagePanel : UIPanel
{
    const float EnterTime = 0.25f;
    const float ExitTime = 0.15f;

    [SerializeField] UI_Tweener startTweener = null;
    [SerializeField] RectTransform contentPanel = null;
    [SerializeField] TMP_Text titleText = null;
    [SerializeField] TMP_Text descText = null;

    Vector2 startPos;
    Vector2 endPos;

    float time = 0;
    public override void Init()
    {
        if (bInitialized)
            return;
        startPos = new Vector2(0, 60);
        endPos = new Vector2(0, -250);

        bInitialized = true;
    }
    public void ShowMessage(string _title, string _desc)
    {
        time = 0f;
        titleText.text = _title;
        descText.text = _desc;
        descText.gameObject.SetActive(!string.IsNullOrEmpty(_desc));
        SetActiveMessagePanel(true);
        startTweener.From = startPos;
        startTweener.To = endPos;
        startTweener.Duration = EnterTime;
        startTweener.StartTween(()=>
        {
            StartCo();
        });
    }
    void CloseMessage()
    {
        startTweener.From = endPos;
        startTweener.To = startPos;
        startTweener.Duration = ExitTime;
        startTweener.StartTween(() =>
        {
            SetActiveMessagePanel(false);
            ClosePanel();
        });
    }
    public void StartCo()
    {
        StopAllCoroutines();
        StartCoroutine(CoCheckTimer());
    }
    void SetActiveMessagePanel(bool _bActive)
    {
        if (contentPanel != null && contentPanel.gameObject.activeSelf != _bActive)
        {
            contentPanel.gameObject.SetActive(_bActive);
        }
    }
    IEnumerator CoCheckTimer()
    {
        while (true)
        {
            time += Time.deltaTime;
            if (time >= 2f)
            {
                CloseMessage();
                yield break;
            }
            yield return null;
        }
    }
}
