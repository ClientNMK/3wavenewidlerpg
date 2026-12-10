using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 스탯 강화 : 경험치로 레벨업(레벨업마다 스탯 포인트), 포인트로 스탯 강화, 초기화. x1/x10/x100/MAX 는 스탯 강화에만 적용, 레벨업은 경험치로 되는 만큼
public class UIInGameGrowthPopup_StatUpgradePanel : UIPanel
{
    [SerializeField] TMP_Text expText = null;
    [SerializeField] UIMultipleToggle multipleToggle = null;

    [Header("LevelUp")]
    [SerializeField] TMP_Text levelText = null;
    [SerializeField] TMP_Text nextLevelText = null;
    [SerializeField] TMP_Text levelUpPointText = null;
    [SerializeField] Button levelUpButton = null;
    [SerializeField] TMP_Text levelUpCostText = null;
    [SerializeField] UIInGameGrowthEffect levelUpEffect = null;

    [Header("StatPoint")]
    [SerializeField] TMP_Text statPointText = null;
    [SerializeField] Button resetButton = null;
    [SerializeField] UIInGameGrowthStatItem itemOrigin = null;

    List<UIInGameGrowthStatItem> items = new();

    public override void Init()
    {
        base.Init();
        InGameGrowthManager growthManager = InGameGrowthManager.Instance;
        foreach (int statPointId in growthManager.StatPointIds)
        {
            UIInGameGrowthStatItem item = items.Count == 0 ? itemOrigin : Instantiate(itemOrigin, itemOrigin.transform.parent);
            item.Id = statPointId;
            item.SetStat(growthManager.GetStatPointData(statPointId, 0).Upgrade_Stat_Id);
            item.UIButtonCtrl.OnPointerDownCallback += () =>
            {
                if (!item.CheckUpgrade())
                    return false;
                item.Effect.Play($"+{growthManager.UpgradeStatPoint(item.Id, multipleToggle.Count)}");
                return true;
            };
            items.Add(item);
        }
        levelUpButton.onClick.AddListener(OnClickLevelUpButton);
        resetButton.onClick.AddListener(OnClickResetButton);
        multipleToggle.OnChange = Refresh;
        growthManager.OnChangeGrowth += Refresh;
        ItemManager.Instance.OnAddItem += HandleAddItem;
    }

    public override void Setup()
    {
        base.Setup();
        Refresh();
    }

    // 전투 중 경험치가 들어와도 갱신
    void HandleAddItem(ItemData _itemData, double _addValue) => Refresh();

    void Refresh()
    {
        if (!gameObject.activeInHierarchy)
            return;

        InGameGrowthManager growthManager = InGameGrowthManager.Instance;
        UserGrowthData userGrowthData = UserManager.Instance.UserGrowthData;
        int level = UserManager.Instance.UserProfileData.Level;
        bool isMaxLevel = level >= growthManager.MaxLevel;
        (int levelUpCount, double levelUpCost) = growthManager.GetLevelUp(int.MaxValue);
        expText.text = ItemManager.Instance.GetItemCount((int)DataId.Exp).ToCurrencyString();
        levelText.text = $"Lv.{level}";
        nextLevelText.text = isMaxLevel ? "MAX" : $"Lv.{level + Mathf.Max(levelUpCount, 1)}";
        levelUpPointText.text = StringManager.Instance.GetStringText("Msg_LevelUpStatPoint", growthManager.GetLevelUpStatPoint(level));
        levelUpCostText.text = isMaxLevel ? "MAX" : levelUpCost.ToCurrencyString();

        statPointText.text = userGrowthData.StatPoint.ToString();
        foreach (UIInGameGrowthStatItem item in items)
        {
            int statLevel = growthManager.GetStatPointLevel(item.Id);
            StatPointData data = growthManager.GetStatPointData(item.Id, 0);
            (int count, double cost) = growthManager.GetStatPointUpgrade(item.Id, multipleToggle.Count);
            string lockText = growthManager.IsStatPointOpen(item.Id) ? null : StringManager.Instance.GetStringText("Msg_RequireCharLevel", data.Open_CharLevel);
            item.Refresh(statLevel, growthManager.GetStatPointStat(item.Id, statLevel), growthManager.GetStatPointStat(item.Id, Mathf.Min(statLevel + Mathf.Max(count, 1), data.Max_Level)),
                count, cost, statLevel >= data.Max_Level, lockText, "Msg_NotEnoughStatPoint");
        }
    }

    // 최대 레벨 > 경험치 부족 순으로 안내
    void OnClickLevelUpButton()
    {
        InGameGrowthManager growthManager = InGameGrowthManager.Instance;
        string errorKey = UserManager.Instance.UserProfileData.Level >= growthManager.MaxLevel ? "Msg_MaxLevel" : growthManager.GetLevelUp(int.MaxValue).count == 0 ? "Msg_NotEnoughExp" : null;
        if (errorKey != null)
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText(errorKey));
            return;
        }

        levelUpEffect.Play($"LEVEL UP +{growthManager.LevelUp(int.MaxValue)}");
    }

    void OnClickResetButton()
    {
        if (UserManager.Instance.UserGrowthData.StatPointLevels.Count == 0)
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_NoStatPointToReset"));
            return;
        }

        InGameGrowthManager.Instance.ResetStatPoint();
    }

    void OnDestroy()
    {
        if (!ItemManager.IsDestroyed)
            ItemManager.Instance.OnAddItem -= HandleAddItem;
    }
}
