using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 대장간 제작 결과 : 위 장착 중 장비(없으면 빈 칸 안내), 아래 새 장비(NEW) — 장착 효과·전투력 변화(▲ 초록 / ▼ 빨강), 분해(분해 보상) / 장착.
// 고르기 전에는 닫히지 않음 (뒤로가기 무시)
public class UIInGameCraftComparePopup : UIPopup
{
    static readonly Color UpColor = new(0.59f, 0.9f, 0.55f), DownColor = new(0.94f, 0.43f, 0.39f);

    [SerializeField] TMP_Text titleText = null;
    [SerializeField] TMP_Text progressText = null;
    [SerializeField] GameObject curObject = null;
    [SerializeField] GameObject emptyObject = null;
    [SerializeField] TMP_Text emptyText = null;
    [SerializeField] Image curBarImage = null;
    [SerializeField] TMP_Text curNameText = null;
    [SerializeField] UIInGameCraftSlot curSlot = null;
    [SerializeField] TMP_Text curStatNameText = null;
    [SerializeField] TMP_Text curStatValueText = null;
    [SerializeField] Image newBarImage = null;
    [SerializeField] TMP_Text newNameText = null;
    [SerializeField] UIInGameCraftSlot newSlot = null;
    [SerializeField] TMP_Text newStatNameText = null;
    [SerializeField] TMP_Text newStatValueText = null;
    [SerializeField] TMP_Text newStatDiffText = null;
    [SerializeField] TMP_Text powerValueText = null;
    [SerializeField] TMP_Text powerDiffText = null;
    [SerializeField] Button dismantleButton = null;
    [SerializeField] Image dismantleIconImage = null;
    [SerializeField] TMP_Text dismantleText = null;
    [SerializeField] Button equipButton = null;

    CraftItem item;
    Action onDone = null;

    public override void Init()
    {
        base.Init();
        dismantleButton.onClick.AddListener(() => Close(false));
        equipButton.onClick.AddListener(() => Close(true));
    }

    // _index / _count : n회 제작 중 몇 번째, _isAuto : 자동 분해 중 (전투력이 오르는 장비만 옴)
    public void Show(CraftItem _item, int _index, int _count, bool _isAuto, Action _onDone)
    {
        item = _item;
        onDone = _onDone;
        ItemManager itemManager = ItemManager.Instance;
        StringManager stringManager = StringManager.Instance;
        CraftEquipData data = DataManager.Instance.CraftEquipData.GetData(_item.Kind);
        StatData statData = DataManager.Instance.StatData.GetData((int)data.Stat_Id);
        CraftItem curItem = itemManager.GetCraftItem(_item.Kind);
        bool hasCur = curItem.Grade > 0;
        double curPower = InGameBuffManager.Instance.GetCombatPower();
        double newPower = itemManager.GetCraftCombatPower(_item);

        titleText.text = stringManager.GetStringText(!hasCur ? "Name_CraftFirst" : newPower > curPower ? "Name_CraftBetter" : "Name_NewEquip");
        string progress = _count > 1 ? stringManager.GetStringText("Msg_CraftProgress", _count, _index) : "";
        if (_isAuto)
            progress = progress.Length > 0 ? $"{stringManager.GetStringText("Name_AutoDismantle")}  ·  {progress}" : stringManager.GetStringText("Name_AutoDismantle");
        progressText.text = progress;

        curObject.SetActive(hasCur);
        emptyObject.SetActive(!hasCur);
        if (hasCur)
            SetItem(curBarImage, curNameText, curSlot, curStatNameText, curStatValueText, curItem, statData);
        else
            emptyText.text = stringManager.GetStringText("Msg_CraftEmpty", stringManager.GetStringText(data.TextCode_Name));

        SetItem(newBarImage, newNameText, newSlot, newStatNameText, newStatValueText, _item, statData);
        double statDiff = itemManager.GetCraftStat(_item) - (hasCur ? itemManager.GetCraftStat(curItem) : 0);
        SetDiff(newStatValueText, newStatDiffText, statDiff, statData.ToValueString(Math.Abs(statDiff)));
        powerValueText.text = newPower.ToCurrencyString();
        SetDiff(powerValueText, powerDiffText, newPower - curPower, Math.Abs(newPower - curPower).ToCurrencyString());

        RewardData reward = DataManager.Instance.SystemData.Craft_Dismantle_Reward[_item.Grade - 1];
        dismantleIconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, itemManager.GetItemData(reward.DataId).Icon);
        dismantleText.text = $"+{reward.Count.ToCurrencyString()}";
    }

    // 고를 때까지 안 닫힘
    public override void OnClickBackButton() { }

    // 등급색 이름 띠, 칸, 장착 효과
    static void SetItem(Image _barImage, TMP_Text _nameText, UIInGameCraftSlot _slot, TMP_Text _statNameText, TMP_Text _statValueText, CraftItem _item, StatData _statData)
    {
        StringManager stringManager = StringManager.Instance;
        _barImage.color = UIInGameEquipmentItem.GradeColors[_item.Grade - 1];
        _nameText.text = $"{stringManager.GetStringText($"Name_EquipGrade_{_item.Grade}")} {stringManager.GetStringText(DataManager.Instance.CraftEquipData.GetData(_item.Kind).TextCode_Name)}  Lv.{_item.Level}";
        _slot.Setup(_item, true);
        _statNameText.text = stringManager.GetStringText(_statData.TextCode_Name);
        _statValueText.text = $"+{_statData.ToValueString(ItemManager.Instance.GetCraftStat(_item))}";
    }

    // 값과 차이를 오르면 초록 ▲, 내리면 빨강 ▼
    static void SetDiff(TMP_Text _valueText, TMP_Text _diffText, double _diff, string _value)
    {
        _diffText.text = _diff > 0 ? $"▲ {_value}" : _diff < 0 ? $"▼ {_value}" : "-";
        _valueText.color = _diffText.color = _diff > 0 ? UpColor : _diff < 0 ? DownColor : Color.white;
    }

    void Close(bool _isEquip)
    {
        if (_isEquip)
            ItemManager.Instance.EquipCraft(item);
        else
            ItemManager.Instance.DismantleCraft(item);
        PopupManager.Instance.ClosePopup(this);
        onDone?.Invoke();
    }
}
