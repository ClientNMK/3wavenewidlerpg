using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 소환 결과 (유물·소환수·장비 공용) : 카드가 하나씩 박힘(흔들림), 연출 스킵·자동 소환, 소환 레벨 (유물은 없음), 다시 소환 (마지막 버튼 x1~x5)
public class UIInGameSummonResultPopup : UIPopup
{
    const string SkipKey = "Skip_Summon";
    const int MultipleMax = 5;
    const float ShakeTime = 0.2f;
    static readonly WaitForSecondsRealtime CardWait = new(0.04f);
    static readonly WaitForSecondsRealtime EndWait = new(0.5f);

    [SerializeField] TMP_Text titleText = null;
    [SerializeField] ScrollRect cardScroll = null;
    // 제자리 (0, 0) 에서 흔들림
    [SerializeField] RectTransform shakeTarget = null;
    [SerializeField] UIInGameSummonResultCard cardOrigin = null;
    [SerializeField] UICheckBoxButton skipButton = null;
    [SerializeField] UICheckBoxButton autoButton = null;
    [SerializeField] GameObject levelObject = null;
    [SerializeField] TMP_Text summonLevelText = null;
    [SerializeField] Image gaugeImage = null;
    [SerializeField] TMP_Text gaugeText = null;
    [SerializeField] UIInGameSummonCostButton[] costButtons = null;
    [SerializeField] Button multipleButton = null;
    [SerializeField] TMP_Text multipleText = null;

    List<UIInGameSummonResultCard> cards = new();
    SummonType summonType = SummonType.Relic;
    List<int> resultIds = null;
    int buttonIdx = 0;
    int multiple = 1;
    // 카드가 박히는 중
    bool isShowing = false;
    // 남은 카드는 연출 없이
    bool isFast = false;
    float shakePower = 0f;
    float shakeTime = 0f;

    public override void Init()
    {
        base.Init();
        cards.Add(cardOrigin);
        skipButton.Button.onClick.AddListener(OnClickSkipButton);
        autoButton.Button.onClick.AddListener(() => autoButton.SetActiveCheckImage(!autoButton.IsActivate));
        multipleButton.onClick.AddListener(OnClickMultipleButton);
        for (int i = 0; i < costButtons.Length; i++)
        {
            int idx = i;
            costButtons[i].Button.onClick.AddListener(() => OnClickCostButton(idx));
        }
    }

    public override void ShowPopup()
    {
        multiple = 1;
        skipButton.SetActiveCheckImage(PlayerPrefs.GetInt(SkipKey, 0) == 1);
        autoButton.SetActiveCheckImage(false);
        base.ShowPopup();
    }

    // _summonType : 유물 또는 장비 종류, _buttonIdx : 자동 소환이 다시 누를 버튼
    public void ShowResult(SummonType _summonType, int _buttonIdx, List<int> _resultIds)
    {
        summonType = _summonType;
        buttonIdx = _buttonIdx;
        resultIds = _resultIds;
        titleText.text = StringManager.Instance.GetStringText($"Name_Summon_{(int)_summonType}");
        SetupGauge();
        SetupButtons();
        StartCoroutine(CoShowCards());
    }

    void SetupGauge()
    {
        levelObject.SetActive(summonType < SummonType.Relic);
        if (summonType >= SummonType.Relic)
            return;

        SummonData data = ItemManager.Instance.GetSummonLevelData(summonType);
        double max = data.Exp_End - data.Exp_Start;
        double cur = System.Math.Min(ItemManager.Instance.GetSummonCount(summonType) - data.Exp_Start, max);
        summonLevelText.text = $"LV.{data.Summon_Level}";
        gaugeText.text = $"{cur:N0} / {max:N0}";
        gaugeImage.fillAmount = (float)(cur / max);
    }

    void SetupButtons()
    {
        for (int i = 0; i < costButtons.Length; i++)
            costButtons[i].Setup(summonType, i, multiple);
        multipleText.text = $"x{multiple}";
    }

    IEnumerator CoShowCards()
    {
        isShowing = true;
        isFast = skipButton.IsActivate;
        foreach (UIInGameSummonResultCard card in cards)
            card.gameObject.SetActive(false);
        cardScroll.content.anchoredPosition = Vector2.zero;

        // 같은 Id 는 한 장에 개수로 (처음 나온 순)
        Dictionary<int, int> counts = new();
        foreach (int id in resultIds)
            counts[id] = counts.GetValueOrDefault(id) + 1;

        int idx = 0;
        foreach (KeyValuePair<int, int> pair in counts)
        {
            if (idx == cards.Count)
                cards.Add(Instantiate(cardOrigin, cardOrigin.transform.parent));
            UIInGameSummonResultCard card = cards[idx++];
            // 유물 : 1 일반, 2 고급, 장비 : 1 일반 ~ 6 초월 (같은 등급색)
            bool isRelic = summonType >= SummonType.Relic;
            RelicData relicData = isRelic ? ItemManager.Instance.GetRelicData(pair.Key, 0) : null;
            EquipmentData equipmentData = isRelic ? null : DataManager.Instance.EquipmentData.GetData(pair.Key);
            int grade = isRelic ? relicData.Grade : equipmentData.Grade;
            card.gameObject.SetActive(true);
            card.Setup(isRelic ? relicData.Icon : equipmentData.Icon, grade, UIInGameEquipmentItem.GradeColors[grade - 1], pair.Value);
            if (isFast)
            {
                card.PlayEffect();
                continue;
            }

            // 줄이 화면을 넘으면 아래로 따라감
            LayoutRebuilder.ForceRebuildLayoutImmediate(cardScroll.content);
            if (cardScroll.content.rect.height > cardScroll.viewport.rect.height)
                cardScroll.verticalNormalizedPosition = 0f;
            yield return card.CoSlam();
            shakePower = grade >= 4 ? 16f : 6f;
            shakeTime = ShakeTime;
            yield return CardWait;
        }
        yield return EndWait;
        isShowing = false;

        // 자동 소환 : 재화가 모자라면 끔
        if (autoButton.IsActivate)
        {
            if (CheckSummon(buttonIdx))
                OnClickCostButton(buttonIdx);
            else
                autoButton.SetActiveCheckImage(false);
        }
    }

    void Update()
    {
        if (shakeTime <= 0f)
            return;

        shakeTime -= Time.unscaledDeltaTime;
        shakeTarget.anchoredPosition = shakeTime > 0f ? Random.insideUnitCircle * (shakePower * shakeTime / ShakeTime) : Vector2.zero;
    }

    void OnClickSkipButton()
    {
        bool skip = !skipButton.IsActivate;
        skipButton.SetActiveCheckImage(skip);
        PlayerPrefs.SetInt(SkipKey, skip ? 1 : 0);
        isFast |= skip;
    }

    void OnClickMultipleButton()
    {
        multiple = multiple % MultipleMax + 1;
        SetupButtons();
    }

    void OnClickCostButton(int _idx)
    {
        if (isShowing)
        {
            isFast = true;
            return;
        }
        if (!CheckSummon(_idx))
            return;
        ShowResult(summonType, _idx, ItemManager.Instance.SummonItems(summonType, _idx, multiple));
    }

    // 유물을 모두 만렙하면 소환 불가, 재화가 모자라면 안내
    bool CheckSummon(int _idx)
    {
        if (summonType >= SummonType.Relic && ItemManager.Instance.IsAllMaxRelic(summonType))
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_RelicAllMaxLevel"));
            return false;
        }
        return costButtons[_idx].CheckCost();
    }

    // 자동 소환 중이면 자동 끄기, 박히는 중이면 남은 카드 한꺼번에 (이미 한꺼번이면 닫기), 아니면 닫기
    public override void OnClickBackButton()
    {
        if (autoButton.IsActivate)
            autoButton.SetActiveCheckImage(false);
        else if (isShowing && !isFast)
            isFast = true;
        else
            base.OnClickBackButton();
    }
}
