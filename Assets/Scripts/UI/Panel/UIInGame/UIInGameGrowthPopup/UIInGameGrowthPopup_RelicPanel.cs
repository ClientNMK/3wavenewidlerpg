using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 유물 : 일반·고급 탭 (앞 탭 유물을 모두 만렙하면 열림), 만렙 목표 (유물마다 칸), 소환 확률 (만렙 아닌 유물 같은 확률), 유물 목록 (차트 순,
// 첫 줄·첫 칸을 복제), 확률 정보 (UIInGameRelicRatePopup), 일괄 강화, 1회·10회 소환 (결과는 소환 결과 팝업), 만렙 유물의 남은 조각 반환 (보상 팝업)
public class UIInGameGrowthPopup_RelicPanel : UIPanel
{
    static readonly SummonType[] SummonTypes = { SummonType.Relic, SummonType.AdvancedRelic };

    [SerializeField] Button[] tabButtons = null;
    [SerializeField] GameObject[] tabOnObjects = null;
    // 고급 탭 자물쇠
    [SerializeField] GameObject tabLockObject = null;
    [SerializeField] TMP_Text rateText = null;
    [SerializeField] Button rateButton = null;
    [SerializeField] TMP_Text goalNameText = null;
    [SerializeField] TMP_Text goalDescText = null;
    [SerializeField] TMP_Text goalCountText = null;
    [SerializeField] UIInGameRelicSlotItem slotOrigin = null;
    [SerializeField] UIInGameRelicItem itemOrigin = null;
    [SerializeField] Button enhanceAllButton = null;
    // SystemChart 소환 버튼 순 (1회, 10회)
    [SerializeField] UIInGameSummonCostButton[] summonButtons = null;

    List<UIInGameRelicSlotItem> slots = new();
    List<UIInGameRelicItem> items = new();
    SummonType summonType = SummonType.Relic;

    public override void Init()
    {
        base.Init();
        for (int i = 0; i < tabButtons.Length; i++)
        {
            int idx = i;
            tabButtons[i].onClick.AddListener(() => OnClickTabButton(idx));
        }
        slots.Add(slotOrigin);
        AddItem(itemOrigin);
        enhanceAllButton.onClick.AddListener(OnClickEnhanceAllButton);
        rateButton.onClick.AddListener(() => PopupManager.Instance.ShowPopup<UIInGameRelicRatePopup>().Show(summonType));
        for (int i = 0; i < summonButtons.Length; i++)
        {
            int idx = i;
            summonButtons[i].Button.onClick.AddListener(() => OnClickSummonButton(idx));
        }
        ItemManager.Instance.OnChangeRelic += Refresh;
        ItemManager.Instance.OnAddItem += HandleAddItem;
    }

    public override void Setup()
    {
        base.Setup();
        SetupTab();
    }

    void AddItem(UIInGameRelicItem _item)
    {
        _item.EnhanceButton.onClick.AddListener(() => OnClickEnhanceButton(_item.RelicId));
        _item.ReturnButton.onClick.AddListener(() => OnClickReturnButton(_item.RelicId));
        items.Add(_item);
    }

    // 다이아가 바뀌면 소환 버튼
    void HandleAddItem(ItemData _itemData, double _addValue) => Refresh();

    void SetupTab()
    {
        List<int> relicIds = ItemManager.Instance.GetRelicIds(summonType).ToList();
        while (items.Count < relicIds.Count)
        {
            slots.Add(Instantiate(slotOrigin, slotOrigin.transform.parent));
            AddItem(Instantiate(itemOrigin, itemOrigin.transform.parent));
        }
        for (int i = 0; i < items.Count; i++)
        {
            bool isOn = i < relicIds.Count;
            slots[i].gameObject.SetActive(isOn);
            items[i].gameObject.SetActive(isOn);
            if (!isOn)
                continue;

            slots[i].Setup(relicIds[i]);
            items[i].Setup(relicIds[i]);
        }
        for (int i = 0; i < tabOnObjects.Length; i++)
            tabOnObjects[i].SetActive(SummonTypes[i] == summonType);

        StringManager stringManager = StringManager.Instance;
        goalNameText.text = stringManager.GetStringText($"Name_RelicGoal_{(int)summonType}");
        goalDescText.text = stringManager.GetStringText("Msg_RelicGoal", stringManager.GetStringText($"Name_Summon_{(int)summonType}"), relicIds.Count, ItemManager.Instance.GetRelicData(relicIds[0], 0).Max_Level);
        Refresh();
    }

    void Refresh()
    {
        if (!gameObject.activeInHierarchy)
            return;

        ItemManager itemManager = ItemManager.Instance;
        for (int i = 0; i < items.Count && items[i].gameObject.activeSelf; i++)
        {
            slots[i].Refresh();
            items[i].Refresh();
        }
        List<int> relicIds = itemManager.GetRelicIds(summonType).ToList();
        int maxCount = relicIds.Count(itemManager.IsMaxRelic);
        int restCount = relicIds.Count - maxCount;
        goalCountText.text = $"{maxCount} / {relicIds.Count}";
        rateText.text = restCount > 0 ? StringManager.Instance.GetStringText("Msg_RelicSummonRate", restCount, (100f / restCount).ToString("0.##")) : "-";
        tabLockObject.SetActive(!itemManager.IsOpenRelic(SummonType.AdvancedRelic));
        for (int i = 0; i < summonButtons.Length; i++)
            summonButtons[i].Setup(summonType, i, 1);
    }

    void OnClickTabButton(int _idx)
    {
        if (!ItemManager.Instance.IsOpenRelic(SummonTypes[_idx]))
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_NeedRelicMaxLevel"));
            return;
        }

        summonType = SummonTypes[_idx];
        SetupTab();
    }

    void OnClickEnhanceButton(int _relicId)
    {
        ItemManager itemManager = ItemManager.Instance;
        if (!itemManager.CanEnhanceRelic(_relicId))
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_NotEnoughRelicPiece"));
            return;
        }

        itemManager.EnhanceRelic(_relicId);
    }

    void OnClickReturnButton(int _relicId)
    {
        List<RewardData> rewards = new();
        ItemManager.Instance.ReturnRelic(_relicId, rewards);
        PopupManager.Instance.ShowPopup<UIInGameRewardPopup>().ShowResult(rewards);
    }

    void OnClickEnhanceAllButton()
    {
        ItemManager itemManager = ItemManager.Instance;
        if (!itemManager.GetRelicIds(summonType).Any(itemManager.CanEnhanceRelic))
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_NoRelicToEnhance"));
            return;
        }

        itemManager.EnhanceAllRelics(summonType);
    }

    // 모두 만렙이면 소환 불가
    void OnClickSummonButton(int _idx)
    {
        if (ItemManager.Instance.IsAllMaxRelic(summonType))
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_RelicAllMaxLevel"));
            return;
        }
        if (!summonButtons[_idx].CheckCost())
            return;

        List<int> results = ItemManager.Instance.SummonItems(summonType, _idx, 1);
        PopupManager.Instance.ShowPopup<UIInGameSummonResultPopup>().ShowResult(summonType, _idx, results);
    }

    void OnDestroy()
    {
        if (!ItemManager.IsDestroyed)
        {
            ItemManager.Instance.OnAddItem -= HandleAddItem;
            ItemManager.Instance.OnChangeRelic -= Refresh;
        }
    }
}
