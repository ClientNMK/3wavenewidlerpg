using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 컨텐츠 : 탭 던전 | 시련 던전(UIInGameContentsPopup_JobPanel). 던전 탭은 던전 목록 (WorldChart 의 던전 중 시련 던전 제외, 첫 항목을 복제).
// 열 때 입장권 충전 확인, 입장하면 팝업을 모두 닫고 암전 중 던전으로, 소탕은 소탕 팝업, 자동 도전은 자동 도전 팝업
public class UIInGameContentsPopup : UIInGameTabPopup
{
    [SerializeField] Button autoChallengeButton = null;
    [SerializeField] UIInGameDungeonItem itemOrigin = null;

    List<UIInGameDungeonItem> items = new();

    public override void Init()
    {
        base.Init();
        autoChallengeButton.onClick.AddListener(() => PopupManager.Instance.ShowPopup<UIInGameContentsSettingPopup>());
        foreach (WorldData worldData in DataManager.Instance.WorldData.Datas.Values)
        {
            if (worldData.World_Type != WorldType.Dungeon || worldData.Dungeon_Type == DungeonType.Job)
                continue;

            UIInGameDungeonItem item = items.Count == 0 ? itemOrigin : Instantiate(itemOrigin, itemOrigin.transform.parent);
            item.Setup(worldData);
            item.EnterButton.onClick.AddListener(() => OnClickEnterButton(item));
            item.SweepButton.onClick.AddListener(() => OnClickSweepButton(item));
            items.Add(item);
        }
        ItemManager.Instance.OnAddItem += HandleAddItem;
    }

    public override void Setup()
    {
        base.Setup();
        ItemManager.Instance.RechargeDungeonTickets();
        Refresh();
    }

    // 입장권·보상이 바뀌면
    void HandleAddItem(ItemData _itemData, double _addValue) => Refresh();

    void Refresh()
    {
        if (!gameObject.activeInHierarchy)
            return;

        foreach (UIInGameDungeonItem item in items)
            item.Refresh();
    }

    // 보스 도전·던전 중이거나 입장권이 없으면 안내
    void OnClickEnterButton(UIInGameDungeonItem _item)
    {
        string errorKey = InGameManager.Instance.CurInGameType != InGameType.Stage_Normal ? "Msg_CannotMoveStage" : !_item.HasTicket ? "Msg_NotEnoughTicket" : null;
        if (errorKey != null)
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText(errorKey));
            return;
        }

        PopupManager.Instance.CloseAllPopup();
        InGameManager.Instance.UIInGameScene.FadeInOut(() => InGameMapManager.Instance.MoveInGameStage(InGameType.Dungeon, _item.DungeonData));
    }

    // 보스 도전·컨텐츠 중이거나 깬 단계·입장권이 없으면 안내
    void OnClickSweepButton(UIInGameDungeonItem _item)
    {
        string errorKey = InGameManager.Instance.CurInGameType != InGameType.Stage_Normal ? "Msg_CannotInContent" : _item.SweepData == null ? "Msg_NoSweepStep" : !_item.HasTicket ? "Msg_NotEnoughTicket" : null;
        if (errorKey != null)
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText(errorKey));
            return;
        }

        PopupManager.Instance.ShowPopup<UIInGameDungeonSweepPopup>().ShowSweep(_item.WorldData, _item.SweepData);
    }

    void OnDestroy()
    {
        if (!ItemManager.IsDestroyed)
            ItemManager.Instance.OnAddItem -= HandleAddItem;
    }
}
