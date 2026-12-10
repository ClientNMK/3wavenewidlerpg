using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 컨텐츠 › 레이드 탭 (시안 Raid_Tab) : 배너, 보상 횟수(보상권), 단계 줄(차트 단계마다 복제), 내 편성, 방 찾기 · 방 만들기 · 빠른 매칭.
// 탭을 열면 월드 서버에 접속하고 닫으면 끊음 (방에 들어가 있으면 RaidManager 가 유지). 방에 들어가면 RaidManager 가 대기실을 엶
public class UIInGameContentsPopup_RaidPanel : UIPanel
{
    [SerializeField] TMP_Text descText = null;
    [SerializeField] TMP_Text rewardCountText = null;
    [SerializeField] UIInGameRaidStepItem stepOrigin = null;
    [SerializeField] UIInGamePvpFormation formation = null;
    [SerializeField] Button formationButton = null;
    [SerializeField] Button findButton = null;
    [SerializeField] Button createButton = null;
    [SerializeField] Button quickButton = null;

    readonly List<UIInGameRaidStepItem> stepItems = new();
    int pickedStep = 0;

    public override void Init()
    {
        base.Init();
        foreach (DungeonData dungeonData in DataManager.Instance.DungeonData.Datas.Values.Where(x => x.Dungeon_Type == DungeonType.Raid).OrderBy(x => x.Step))
        {
            UIInGameRaidStepItem item = stepItems.Count == 0 ? stepOrigin : Instantiate(stepOrigin, stepOrigin.transform.parent);
            item.Setup(dungeonData);
            item.Button.onClick.AddListener(() => OnClickStep(item));
            stepItems.Add(item);
        }
        descText.text = StringManager.Instance.GetStringText("Msg_RaidDesc", DataManager.Instance.SystemData.Raid_Spawn_Time);
        formationButton.onClick.AddListener(() => PopupManager.Instance.ShowPopup<UIInGameFormationPopup>());
        findButton.onClick.AddListener(() => PopupManager.Instance.ShowPopup<UIInGameRaidRoomListPopup>().Show(pickedStep));
        createButton.onClick.AddListener(() => RaidManager.Instance.CreateRoom(pickedStep));
        quickButton.onClick.AddListener(() => RaidManager.Instance.QuickMatch(pickedStep));
        ItemManager.Instance.OnAddItem += HandleAddItem;
    }

    // 고른 단계 = 도전할 수 있는 가장 높은 단계 (클리어 단계 + 1, 마지막 단계까지)
    public override void Setup()
    {
        base.Setup();
        ItemManager.Instance.RechargeDungeonTickets();
        pickedStep = Mathf.Min(UserManager.Instance.UserDungeonData.GetStep(DungeonType.Raid) + 1, stepItems.Count);
        PvpData myData = new();
        myData.TakeSnapshot();
        formation.Setup(myData);
        Refresh();
        RaidManager.Instance.Connect();
    }

    void OnDisable()
    {
        if (!RaidManager.IsDestroyed)
            RaidManager.Instance.Disconnect();
    }

    void OnDestroy()
    {
        if (!ItemManager.IsDestroyed)
            ItemManager.Instance.OnAddItem -= HandleAddItem;
    }

    // 보상권이 바뀌면
    void HandleAddItem(ItemData _itemData, double _addValue)
    {
        if (gameObject.activeInHierarchy)
            Refresh();
    }

    void Refresh()
    {
        WorldData worldData = DataManager.Instance.WorldData.GetData((int)DungeonType.Raid);
        rewardCountText.text = StringManager.Instance.GetStringText("Msg_RaidRewardCount", ItemManager.Instance.GetItemCount(worldData.Goods_Id), worldData.Daily_Charge_Limit);
        foreach (UIInGameRaidStepItem item in stepItems)
            item.Refresh(item.DungeonData.Step == pickedStep);
    }

    // 잠긴 단계는 이유만 알림
    void OnClickStep(UIInGameRaidStepItem _item)
    {
        if (_item.LockText != null)
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(_item.LockText);
            return;
        }
        pickedStep = _item.DungeonData.Step;
        Refresh();
    }
}
