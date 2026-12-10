using UnityEngine;
using TMPro;
using GameUtils;

// 하단 메뉴 가운데 대장간 보석 : 아래 명판에 제작 재화 수. 대장간이 열려 있으면 보석 대신 닫기 (보석은 팝업 안에)
public class UIInGameMainMenuButton_Craft : UIInGameMainMenuButton
{
    [SerializeField] GameObject gemObject = null;
    [SerializeField] TMP_Text countText = null;

    public override void Setup()
    {
        base.Setup();
        ItemManager.Instance.OnAddItem -= HandleAddItem;
        ItemManager.Instance.OnAddItem += HandleAddItem;
        Refresh();
    }

    public override void SetOpened(bool _opened)
    {
        base.SetOpened(_opened);
        gemObject.SetActive(!_opened);
    }

    void HandleAddItem(ItemData _itemData, double _addValue) => Refresh();

    // 아이템 매니저는 씬이 바뀌어도 남음
    void OnDestroy()
    {
        if (!ItemManager.IsDestroyed)
            ItemManager.Instance.OnAddItem -= HandleAddItem;
    }

    void Refresh() => countText.text = ItemManager.Instance.GetItemCount(DataManager.Instance.SystemData.Craft_Cost.DataId).ToCurrencyString();
}
