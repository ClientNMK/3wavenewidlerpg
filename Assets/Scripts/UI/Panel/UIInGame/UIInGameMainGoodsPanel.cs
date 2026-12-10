// 상단 재화 (골드, 보석)
public class UIInGameMainGoodsPanel : UIPanel
{
    [UnityEngine.SerializeField] UIInGameGoodsItem[] inGameGoodsItems = null;

    public override void Setup()
    {
        base.Setup();
        foreach (UIInGameGoodsItem item in inGameGoodsItems)
            item.Setup();
    }
}
