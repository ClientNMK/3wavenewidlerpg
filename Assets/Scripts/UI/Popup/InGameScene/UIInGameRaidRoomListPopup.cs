using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 방 찾기 (시안 Raid_RoomList) : 들어갈 수 있는 단계 안내, 새로고침, 방 목록(참여), 비면 안내, 방 만들기(레이드 탭에서 고른 단계).
// 방에 들어가면 닫힘 (대기실은 RaidManager 가 엶)
public class UIInGameRaidRoomListPopup : UIPopup
{
    [SerializeField] Button closeButton = null;
    [SerializeField] TMP_Text joinableText = null;
    [SerializeField] Button refreshButton = null;
    [SerializeField] UIInGameRaidRoomItem itemOrigin = null;
    [SerializeField] GameObject emptyObject = null;
    [SerializeField] Button createButton = null;

    readonly List<UIInGameRaidRoomItem> items = new();
    int step = 0;

    public override void Init()
    {
        base.Init();
        closeButton.onClick.AddListener(OnClickBackButton);
        refreshButton.onClick.AddListener(RaidManager.Instance.RefreshRoomList);
        createButton.onClick.AddListener(() => RaidManager.Instance.CreateRoom(step));
        items.Add(itemOrigin);
        itemOrigin.JoinButton.onClick.AddListener(() => RaidManager.Instance.JoinRoom(itemOrigin.Room));
    }

    // _step : 방 만들기 단계 (레이드 탭에서 고른 단계)
    public void Show(int _step)
    {
        step = _step;
        int maxStep = Mathf.Min(UserManager.Instance.UserDungeonData.GetStep(DungeonType.Raid) + 1, RaidManager.StepCount);
        joinableText.text = StringManager.Instance.GetStringText("Msg_RaidJoinable", maxStep);
        Refresh();
        RaidManager.Instance.RefreshRoomList();
    }

    void OnEnable()
    {
        RaidManager.Instance.OnRoomListChanged += Refresh;
        RaidManager.Instance.OnRoomJoined += HandleRoomJoined;
    }

    void OnDisable()
    {
        if (RaidManager.IsDestroyed)
            return;
        RaidManager.Instance.OnRoomListChanged -= Refresh;
        RaidManager.Instance.OnRoomJoined -= HandleRoomJoined;
    }

    void HandleRoomJoined() => PopupManager.Instance.ClosePopup(this);

    void Refresh()
    {
        IReadOnlyList<RaidRoomInfo> rooms = RaidManager.Instance.Rooms;
        while (items.Count < rooms.Count)
        {
            UIInGameRaidRoomItem item = Instantiate(itemOrigin, itemOrigin.transform.parent);
            item.JoinButton.onClick.AddListener(() => RaidManager.Instance.JoinRoom(item.Room));
            items.Add(item);
        }
        for (int i = 0; i < items.Count; i++)
        {
            items[i].gameObject.SetActive(i < rooms.Count);
            if (i < rooms.Count)
                items[i].Setup(rooms[i]);
        }
        emptyObject.SetActive(rooms.Count == 0);
    }
}
