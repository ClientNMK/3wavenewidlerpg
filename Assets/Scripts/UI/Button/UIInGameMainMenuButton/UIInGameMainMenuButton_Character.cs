// 전직 가능하면 레드닷 (시련 던전 단계는 클리어 보상 지급(OnAddItem) 때, 전직은 OnChangeGrowth 때 바뀜)
public class UIInGameMainMenuButton_Character : UIInGameMainMenuButton
{
    public override void Setup()
    {
        base.Setup();
        InGameGrowthManager.Instance.OnChangeGrowth -= Refresh;
        InGameGrowthManager.Instance.OnChangeGrowth += Refresh;
        ItemManager.Instance.OnAddItem -= HandleAddItem;
        ItemManager.Instance.OnAddItem += HandleAddItem;
        Refresh();
    }

    void HandleAddItem(ItemData _itemData, double _addValue) => Refresh();

    // 아이템 매니저는 씬이 바뀌어도 남음
    void OnDestroy()
    {
        if (!ItemManager.IsDestroyed)
            ItemManager.Instance.OnAddItem -= HandleAddItem;
    }

    void Refresh() => redDot.SetActiveRedDot(InGameGrowthManager.Instance.CanJobAdvance);
}
