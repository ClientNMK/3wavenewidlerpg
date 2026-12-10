using System.Collections.Generic;
using UnityEngine;
using TMPro;
using GameUtils;

// 골드 강화 : 보유 골드, x1/x10/x100/MAX, 골드 강화 줄 (차트 순, 첫 줄을 복제)
public class UIInGameGrowthPopup_GoldUpgradePanel : UIPanel
{
    [SerializeField] TMP_Text goldText = null;
    [SerializeField] UIMultipleToggle multipleToggle = null;
    [SerializeField] UIInGameGrowthStatItem itemOrigin = null;

    List<UIInGameGrowthStatItem> items = new();

    public override void Init()
    {
        base.Init();
        InGameGrowthManager growthManager = InGameGrowthManager.Instance;
        foreach (int goldId in growthManager.GoldIds)
        {
            UIInGameGrowthStatItem item = items.Count == 0 ? itemOrigin : Instantiate(itemOrigin, itemOrigin.transform.parent);
            item.Id = goldId;
            item.SetStat(growthManager.GetGoldData(goldId, 0).Upgrade_Stat_Id);
            item.UIButtonCtrl.OnPointerDownCallback += () =>
            {
                if (!item.CheckUpgrade())
                    return false;
                item.Effect.Play($"+{growthManager.UpgradeGold(item.Id, multipleToggle.Count)}");
                return true;
            };
            items.Add(item);
        }
        multipleToggle.OnChange = Refresh;
        growthManager.OnChangeGrowth += Refresh;
        ItemManager.Instance.OnAddItem += HandleAddItem;
    }

    public override void Setup()
    {
        base.Setup();
        Refresh();
    }

    // 전투 중 골드가 들어와도 갱신
    void HandleAddItem(ItemData _itemData, double _addValue) => Refresh();

    void Refresh()
    {
        if (!gameObject.activeInHierarchy)
            return;

        InGameGrowthManager growthManager = InGameGrowthManager.Instance;
        goldText.text = ItemManager.Instance.GetItemCount((int)DataId.Gold).ToCurrencyString();
        foreach (UIInGameGrowthStatItem item in items)
        {
            int level = growthManager.GetGoldLevel(item.Id);
            int maxLevel = growthManager.GetGoldData(item.Id, 0).Max_Gold;
            (int count, double cost) = growthManager.GetGoldUpgrade(item.Id, multipleToggle.Count);
            string lockText = null;
            if (!growthManager.IsGoldOpen(item.Id))
            {
                StatData openStat = DataManager.Instance.StatData.GetData((int)growthManager.GetGoldData(growthManager.GetGoldData(item.Id, 0).Open_Gold_Id, 0).Upgrade_Stat_Id);
                lockText = StringManager.Instance.GetStringText("Msg_RequireGoldMaxLevel", StringManager.Instance.GetStringText(openStat.TextCode_Name));
            }
            item.Refresh(level, growthManager.GetGoldStat(item.Id, level), growthManager.GetGoldStat(item.Id, Mathf.Min(level + Mathf.Max(count, 1), maxLevel)),
                count, cost, level >= maxLevel, lockText, "Msg_NotEnoughGold");
        }
    }

    void OnDestroy()
    {
        if (!ItemManager.IsDestroyed)
            ItemManager.Instance.OnAddItem -= HandleAddItem;
    }
}
