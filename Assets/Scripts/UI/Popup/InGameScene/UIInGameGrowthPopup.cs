using UnityEngine;

// 성장 : 골드 강화 / 스탯 강화 / 전직 / 유물 탭. 전직 가능하면 전직 탭 레드닷
public class UIInGameGrowthPopup : UIInGameTabPopup
{
    [SerializeField] UIRedDot jobRedDot = null;

    public override void Init()
    {
        base.Init();
        InGameGrowthManager.Instance.OnChangeGrowth += RefreshRedDot;
    }

    public override void Setup()
    {
        base.Setup();
        RefreshRedDot();
    }

    void RefreshRedDot() => jobRedDot.SetActiveRedDot(InGameGrowthManager.Instance.CanJobAdvance);
}
