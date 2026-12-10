using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 장비 : 장비 | 장신구 탭. 직업 모습 둘레에 종류별 장착 슬롯(누르면 그 종류 탭), 장비는 전투력·보유 효과 합계, 장신구는 열별 소환 수,
// 종류 탭과 그 종류의 장비 목록, 고른 장비의 효과와 합성·강화·장착, 강화 재화, 일괄 합성·자동 장착 (보고 있는 탭의 것만)
public class UIInGameEquipmentPopup : UIPopup
{
    [SerializeField] Button closeButton = null;
    // 장비, 장신구 순
    [SerializeField] Button[] modeButtons = null;
    [SerializeField] GameObject[] modeOnObjects = null;
    [SerializeField] GameObject[] modePanels = null;
    [SerializeField] Image jobImage = null;
    // EquipType 순 (무기 ~ 후위 휘장)
    [SerializeField] UIInGameEquipmentItem[] equipSlots = null;
    [SerializeField] TMP_Text combatPowerText = null;
    // 1 ~ 3열 소환 수
    [SerializeField] TMP_Text[] summonCountTexts = null;
    [SerializeField] Button haveEffectButton = null;
    [SerializeField] Button[] tabButtons = null;
    [SerializeField] GameObject[] tabOnObjects = null;
    [SerializeField] UIInGameEquipmentItem itemOrigin = null;

    [Header("Info")]
    [SerializeField] UIInGameEquipmentItem infoItem = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] TMP_Text equipEffectText = null;
    [SerializeField] TMP_Text haveEffectText = null;
    [SerializeField] Button mergeButton = null;
    [SerializeField] TMP_Text mergeText = null;
    [SerializeField] Button enhanceButton = null;
    [SerializeField] TMP_Text enhanceCostText = null;
    [SerializeField] Button equipButton = null;
    [SerializeField] TMP_Text equipText = null;

    [Header("Bottom")]
    // 강화 비용·보유 강화 재화 아이콘
    [SerializeField] Image[] stoneIconImages = null;
    [SerializeField] TMP_Text stoneText = null;
    [SerializeField] Button mergeAllButton = null;
    [SerializeField] Button autoEquipButton = null;

    List<UIInGameEquipmentItem> items = new();
    EquipType curType = EquipType.Weapon;
    EquipmentData selectData = null;


    public override void Init()
    {
        base.Init();
        closeButton.onClick.AddListener(OnClickBackButton);
        modeButtons[0].onClick.AddListener(() => ChangeType(EquipType.Weapon));
        modeButtons[1].onClick.AddListener(() => ChangeType(EquipType.Ring));
        for (int i = 0; i < equipSlots.Length; i++)
        {
            EquipType type = (EquipType)(i + 1);
            equipSlots[i].Button.onClick.AddListener(() => ChangeType(type));
        }
        for (int i = 0; i < tabButtons.Length; i++)
        {
            EquipType type = (EquipType)(i + 1);
            tabButtons[i].onClick.AddListener(() => ChangeType(type));
        }
        AddItem(itemOrigin);
        haveEffectButton.onClick.AddListener(OnClickHaveEffectButton);
        mergeButton.onClick.AddListener(OnClickMergeButton);
        enhanceButton.onClick.AddListener(OnClickEnhanceButton);
        equipButton.onClick.AddListener(OnClickEquipButton);
        mergeAllButton.onClick.AddListener(() =>
        {
            if (!ItemManager.Instance.MergeAllEquipments(curType >= EquipType.Ring))
                ShowToast("Msg_NothingToMerge");
        });
        autoEquipButton.onClick.AddListener(() =>
        {
            if (!ItemManager.Instance.AutoEquip(curType >= EquipType.Ring))
                ShowToast("Msg_NothingToEquip");
        });
        ItemManager.Instance.OnChangeEquipment += Refresh;
        ItemManager.Instance.OnAddItem += HandleAddItem;
        InGameBuffManager.Instance.OnChangeCombatPower += RefreshCombatPower;
    }

    public override void Setup()
    {
        base.Setup();
        jobImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, InGameGrowthManager.Instance.CurJobData.Icon);
        ChangeType(curType);
        RefreshCombatPower();
    }

    // 그 종류의 장착 장비 (없으면 첫 장비) 를 골라 둠
    void ChangeType(EquipType _type)
    {
        curType = _type;
        int equipId = ItemManager.Instance.GetEquipId(_type);
        selectData = equipId != 0 ? DataManager.Instance.EquipmentData.GetData(equipId) : ItemManager.Instance.GetEquipmentDatas(_type)[0];
        Refresh();
    }

    void AddItem(UIInGameEquipmentItem _item)
    {
        _item.Button.onClick.AddListener(() =>
        {
            selectData = _item.EquipmentData;
            Refresh();
        });
        items.Add(_item);
    }

    void Refresh()
    {
        if (!gameObject.activeInHierarchy)
            return;

        int mode = curType >= EquipType.Ring ? 1 : 0;
        for (int i = 0; i < modePanels.Length; i++)
        {
            modeOnObjects[i].SetActive(i == mode);
            modePanels[i].SetActive(i == mode);
        }
        for (int i = 0; i < equipSlots.Length; i++)
        {
            int equipId = ItemManager.Instance.GetEquipId((EquipType)(i + 1));
            equipSlots[i].Setup(equipId != 0 ? DataManager.Instance.EquipmentData.GetData(equipId) : null);
        }
        Status status = InGameCharacterManager.Instance.MainCharacter.Status;
        for (int i = 0; i < summonCountTexts.Length; i++)
            summonCountTexts[i].text = StringManager.Instance.GetStringText("Msg_SummonRowCount", i + 1, status.GetValue(StatType.Summon_Count_1 + i));
        for (int i = 0; i < tabOnObjects.Length; i++)
            tabOnObjects[i].SetActive(i == (int)curType - 1);

        List<EquipmentData> datas = ItemManager.Instance.GetEquipmentDatas(curType);
        while (items.Count < datas.Count)
            AddItem(Instantiate(itemOrigin, itemOrigin.transform.parent));
        for (int i = 0; i < items.Count; i++)
        {
            items[i].gameObject.SetActive(i < datas.Count);
            if (i < datas.Count)
            {
                items[i].Setup(datas[i]);
                items[i].SetSelected(datas[i] == selectData);
            }
        }
        RefreshInfo();
    }

    // 미획득 장비는 Lv.1 기준
    void RefreshInfo()
    {
        StringManager stringManager = StringManager.Instance;
        int level = Mathf.Max(1, ItemManager.Instance.GetEquipmentLevel(selectData.Data_Id));
        infoItem.Setup(selectData);
        nameText.text = stringManager.GetStringText(selectData.TextCode_Name);
        equipEffectText.text = GetStatText(selectData.Equip_Stat_Id, selectData.GetEquipStat(level));
        haveEffectText.text = GetStatText(selectData.Have_Stat_Id, selectData.GetHaveStat(level));
        mergeText.text = stringManager.GetStringText("Msg_MergeCount", ItemManager.Instance.GetEquipmentCount(selectData.Data_Id), selectData.Merge_Count);
        enhanceCostText.text = selectData.GetUpgradeCost(level).ToCurrencyString();
        equipText.text = stringManager.GetStringText(ItemManager.Instance.GetEquipId(curType) == selectData.Data_Id ? "Name_Equipped" : "Name_Equip");
        foreach (Image image in stoneIconImages)
            image.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, ItemManager.Instance.GetItemData(selectData.Upgrade_Goods_Id).Icon);
        stoneText.text = ItemManager.Instance.GetItemCount(selectData.Upgrade_Goods_Id).ToCurrencyString();
    }

    void RefreshCombatPower()
    {
        if (gameObject.activeInHierarchy)
            combatPowerText.text = $"{StringManager.Instance.GetStringText("Name_CombatPower")}  {((BigDouble)InGameBuffManager.Instance.CombatPower).ToCurrencyString()}";
    }

    // 강화 재화가 바뀌면
    void HandleAddItem(ItemData _itemData, double _addValue)
    {
        if (gameObject.activeInHierarchy && _itemData.Item_Type == ItemType.Goods)
            RefreshInfo();
    }

    string GetStatText(StatType _statType, double _value)
    {
        StatData statData = DataManager.Instance.StatData.GetData((int)_statType);
        return $"{StringManager.Instance.GetStringText(statData.TextCode_Name)} +{statData.ToValueString(_value)}";
    }

    void ShowToast(string _key) => GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText(_key));

    // 보유한 장비들의 보유 효과 합 (스탯별, 장신구 제외)
    void OnClickHaveEffectButton()
    {
        Dictionary<StatType, double> sums = new();
        foreach (EquipmentData data in DataManager.Instance.EquipmentData.Datas.Values)
        {
            if (!data.IsAccessory && ItemManager.Instance.IsOwnedEquipment(data.Data_Id))
                sums[data.Have_Stat_Id] = sums.GetValueOrDefault(data.Have_Stat_Id) + data.GetHaveStat(ItemManager.Instance.GetEquipmentLevel(data.Data_Id));
        }
        if (sums.Count == 0)
        {
            ShowToast("Msg_NoHaveEffect");
            return;
        }

        List<string> lines = new();
        foreach (KeyValuePair<StatType, double> pair in sums)
            lines.Add(GetStatText(pair.Key, pair.Value));
        PopupManager.Instance.ShowPopup<UIConfirmPopup>().Setup(StringManager.Instance.GetStringText("Name_HaveEffect"), string.Join("\n", lines)).SetConfirm(null);
    }

    void OnClickMergeButton()
    {
        string errorKey = !ItemManager.Instance.IsOwnedEquipment(selectData.Data_Id) ? "Msg_NotOwnedEquip"
            : ItemManager.Instance.GetNextEquipment(selectData) == null ? "Msg_CannotMerge"
            : !ItemManager.Instance.CanMergeEquipment(selectData) ? "Msg_NotEnoughMerge" : null;
        if (errorKey != null)
        {
            ShowToast(errorKey);
            return;
        }
        ItemManager.Instance.MergeEquipment(selectData);
    }

    void OnClickEnhanceButton()
    {
        int level = ItemManager.Instance.GetEquipmentLevel(selectData.Data_Id);
        string errorKey = level == 0 ? "Msg_NotOwnedEquip"
            : level >= selectData.Max_Level ? "Msg_MaxLevel"
            : ItemManager.Instance.GetItemCount(selectData.Upgrade_Goods_Id) < selectData.GetUpgradeCost(level) ? (selectData.IsAccessory ? "Msg_NotEnoughAccessoryStone" : "Msg_NotEnoughEquipStone") : null;
        if (errorKey != null)
        {
            ShowToast(errorKey);
            return;
        }
        ItemManager.Instance.EnhanceEquipment(selectData);
    }

    void OnClickEquipButton()
    {
        string errorKey = !ItemManager.Instance.IsOwnedEquipment(selectData.Data_Id) ? "Msg_NotOwnedEquip"
            : ItemManager.Instance.GetEquipId(curType) == selectData.Data_Id ? "Msg_AlreadyEquipped" : null;
        if (errorKey != null)
        {
            ShowToast(errorKey);
            return;
        }
        ItemManager.Instance.Equip(selectData);
    }

    void OnDestroy()
    {
        if (!ItemManager.IsDestroyed)
        {
            ItemManager.Instance.OnAddItem -= HandleAddItem;
            ItemManager.Instance.OnChangeEquipment -= Refresh;
        }
        InGameBuffManager.Instance.OnChangeCombatPower -= RefreshCombatPower;
    }
}
