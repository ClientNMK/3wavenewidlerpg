using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UITitleScene : UIScene
{
    [SerializeField] TMP_Text versionText = null;
    [SerializeField] GameObject loadingPanel = null;
    [SerializeField] TMP_Text loadingText = null;
    [SerializeField] Image gaugeBarImage = null;
    [SerializeField] TMP_Text percentText = null;
    // 게이지 끝을 따라가는 불씨 (앵커 x = 채운 비율)
    [SerializeField] RectTransform gaugeHead = null;

    float gaugeTarget = 0f;

    void Awake()
    {
        versionText.text = $"ver.{Application.version} ({(GameManager.Instance.IsDevelopBuild ? "dev" : "live")})";
        SetLoadingText(string.Empty);
        SetGaugeBar(0f);
    }

    void Update()
    {
        float fill = Mathf.MoveTowards(gaugeBarImage.fillAmount, gaugeTarget, Time.deltaTime * 2f);
        gaugeBarImage.fillAmount = fill;
        percentText.text = $"{Mathf.RoundToInt(fill * 100f)}%";
        gaugeHead.anchorMin = gaugeHead.anchorMax = new Vector2(fill, 0.5f);
    }

    public void SetLoadingText(string _text)
    {
        loadingText.text = _text;
    }
    // 감소(단계 리셋)는 즉시, 증가는 보간
    public void SetGaugeBar(float _fillAmount)
    {
        gaugeTarget = _fillAmount;
        if (_fillAmount < gaugeBarImage.fillAmount)
            gaugeBarImage.fillAmount = _fillAmount;
    }
    // 캐릭터 선택 중에는 로딩 표시를 숨김
    public void SetActiveLoadingPanel(bool _active)
    {
        loadingPanel.SetActive(_active);
    }
}
