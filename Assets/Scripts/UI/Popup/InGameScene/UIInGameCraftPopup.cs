using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 대장간 (하단 메뉴 가운데 보석, 아래에서 올라오는 시트) : 확률 정보, 제작 레벨·게이지, 제작 장비 칸, 가운데 보석을 누르면 제작 (n회 제작이면 연속).
// 자동 분해면 전투력이 오르지 않는 장비는 바로 분해, 그 밖은(빈 칸 포함) 비교 팝업에서 장착/분해를 고를 때까지 기다렸다가 이어서 제작
public class UIInGameCraftPopup : UIPopup
{
    const string MultiKey = "Craft_Multi", AutoKey = "Craft_AutoDismantle";
    const float CraftInterval = 0.12f;

    [SerializeField] Button rateButton = null;
    [SerializeField] TMP_Text levelText = null;
    [SerializeField] Image gaugeImage = null;
    [SerializeField] TMP_Text gaugeText = null;
    // CraftEquipChart 종류 순
    [SerializeField] UIInGameCraftSlot[] slots = null;
    [SerializeField] Button gemButton = null;
    [SerializeField] UICraftGemEffect gemEffect = null;
    [SerializeField] TMP_Text countText = null;
    [SerializeField] UICheckBoxButton multiButton = null;
    [SerializeField] TMP_Text multiText = null;
    [SerializeField] UICheckBoxButton autoButton = null;

    bool isCrafting = false;

    public override void Init()
    {
        base.Init();
        rateButton.onClick.AddListener(() => PopupManager.Instance.ShowPopup<UIInGameCraftRatePopup>().Show());
        gemButton.onClick.AddListener(OnClickGemButton);
        multiButton.Button.onClick.AddListener(() => Toggle(multiButton, MultiKey));
        autoButton.Button.onClick.AddListener(() => Toggle(autoButton, AutoKey));
        ItemManager.Instance.OnAddItem += HandleAddItem;
        ItemManager.Instance.OnChangeCraft += Refresh;
    }

    public override void Setup()
    {
        base.Setup();
        multiButton.SetActiveCheckImage(PlayerPrefs.GetInt(MultiKey, 0) == 1);
        autoButton.SetActiveCheckImage(PlayerPrefs.GetInt(AutoKey, 0) == 1);
        multiText.text = StringManager.Instance.GetStringText("Msg_CraftMulti", DataManager.Instance.SystemData.Craft_Multi);
        Refresh();
    }

    void OnDisable() => isCrafting = false;

    void Refresh()
    {
        if (!gameObject.activeInHierarchy)
            return;

        ItemManager itemManager = ItemManager.Instance;
        CraftData levelData = itemManager.GetCraftLevelData();
        double max = levelData.Exp_End - levelData.Exp_Start;
        double cur = System.Math.Min(UserManager.Instance.UserCraftData.Count - levelData.Exp_Start, max);
        levelText.text = $"Lv.{levelData.Craft_Level}";
        gaugeText.text = $"{cur:N0} / {max:N0}";
        gaugeImage.fillAmount = (float)(cur / max);
        for (int i = 0; i < slots.Length; i++)
            slots[i].Setup(itemManager.GetCraftItem(i + 1), itemManager.IsCraftOpen(i + 1));
        RefreshCount();
    }

    void RefreshCount() => countText.text = ItemManager.Instance.GetItemCount(DataManager.Instance.SystemData.Craft_Cost.DataId).ToCurrencyString();

    void HandleAddItem(ItemData _itemData, double _addValue)
    {
        if (gameObject.activeInHierarchy && _itemData.Item_Type == ItemType.Goods)
            RefreshCount();
    }

    static void Toggle(UICheckBoxButton _button, string _key)
    {
        bool isOn = !_button.IsActivate;
        _button.SetActiveCheckImage(isOn);
        PlayerPrefs.SetInt(_key, isOn ? 1 : 0);
    }

    bool HasCost()
    {
        RewardData cost = DataManager.Instance.SystemData.Craft_Cost;
        return ItemManager.Instance.GetItemCount(cost.DataId) >= cost.Count;
    }

    void OnClickGemButton()
    {
        if (isCrafting)
            return;
        if (!HasCost())
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_NotEnoughCraftCost"));
            return;
        }
        StartCoroutine(CoCraft());
    }

    IEnumerator CoCraft()
    {
        isCrafting = true;
        ItemManager itemManager = ItemManager.Instance;
        int count = multiButton.IsActivate ? DataManager.Instance.SystemData.Craft_Multi : 1;
        for (int i = 0; i < count && HasCost(); i++)
        {
            if (i > 0)
                yield return new WaitForSeconds(CraftInterval);

            CraftItem item = itemManager.Craft();
            gemEffect.Hit();
            bool isAuto = autoButton.IsActivate;
            if (isAuto && itemManager.GetCraftCombatPower(item) <= InGameBuffManager.Instance.GetCombatPower())
            {
                itemManager.DismantleCraft(item);
                continue;
            }

            bool isDone = false;
            PopupManager.Instance.ShowPopup<UIInGameCraftComparePopup>().Show(item, i + 1, count, isAuto, () => isDone = true);
            yield return new WaitUntil(() => isDone);
        }
        isCrafting = false;
    }

    void OnDestroy()
    {
        if (!ItemManager.IsDestroyed)
        {
            ItemManager.Instance.OnAddItem -= HandleAddItem;
            ItemManager.Instance.OnChangeCraft -= Refresh;
        }
    }
}
