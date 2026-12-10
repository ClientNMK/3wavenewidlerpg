using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Spine.Unity;
using BACKND;

// 파티 대기실 (시안 Raid_Room) : 단계·추천 스테이지·인원, 4자리, 방 채팅(최근 줄 + 입력), 나가기 · 채팅에 알리기 · 시작(방장) / 파티원은 기다림 안내.
// 입장 = 준비. 닫기·뒤로 = 나가기 (방을 나가면 OnRoomLeft 로 닫힘), 시작하면 RaidManager 가 팝업을 모두 닫고 전투로
public class UIInGameRaidRoomPopup : UIPopup
{
    [SerializeField] Button closeButton = null;
    [SerializeField] TMP_Text infoText = null;
    [SerializeField] TMP_Text countText = null;
    [SerializeField] UIInGameRaidSeat[] seats = null;
    // 전직 단계(JobTier) 순서
    [SerializeField] SkeletonDataAsset[] jobSkeletonDatas = null;
    // 최근 줄부터 위로
    [SerializeField] TMP_Text[] chatTexts = null;
    [SerializeField] TMP_InputField chatInput = null;
    [SerializeField] Button sendButton = null;
    [SerializeField] Button leaveButton = null;
    [SerializeField] Button helpButton = null;
    [SerializeField] Button startButton = null;
    [SerializeField] GameObject waitObject = null;

    static RaidManager Raid => RaidManager.Instance;

    public override void Init()
    {
        base.Init();
        closeButton.onClick.AddListener(OnClickBackButton);
        sendButton.onClick.AddListener(OnClickSend);
        chatInput.onSubmit.AddListener(_ => OnClickSend());
        leaveButton.onClick.AddListener(Raid.LeaveRoom);
        helpButton.onClick.AddListener(Raid.SendHelp);
        startButton.onClick.AddListener(Raid.StartRaid);
    }

    public override void Setup()
    {
        base.Setup();
        chatInput.text = string.Empty;
        RefreshMembers();
        RefreshChats();
    }

    void OnEnable()
    {
        Raid.OnMembersChanged += RefreshMembers;
        Raid.OnChatsChanged += RefreshChats;
        Raid.OnRoomLeft += HandleRoomLeft;
    }

    void OnDisable()
    {
        if (RaidManager.IsDestroyed)
            return;
        Raid.OnMembersChanged -= RefreshMembers;
        Raid.OnChatsChanged -= RefreshChats;
        Raid.OnRoomLeft -= HandleRoomLeft;
    }

    // 닫기 = 방 나가기 (끝은 OnRoomLeft)
    public override void OnClickBackButton() => Raid.LeaveRoom();

    void HandleRoomLeft() => PopupManager.Instance.ClosePopup(this);

    void RefreshMembers()
    {
        RaidRoomInfo room = Raid.CurrentRoom;
        if (room == null)
            return;

        int stage = RaidManager.GetDungeonData(room.Step).Recommended_Stage;
        infoText.text = StringManager.Instance.GetStringText("Msg_RaidRoomInfo", room.Step, $"{(stage - 1) / 25 + 1}-{(stage - 1) % 25 + 1}");
        countText.text = $"{room.MemberCount} / {room.MaxMemberCount}";
        ulong myNetId = NetworkClient.localPlayer.netId;
        for (int i = 0; i < seats.Length; i++)
            seats[i].Setup(i < Raid.Members.Count ? Raid.Members[i] : null, i < Raid.Members.Count && Raid.Members[i].netId == myNetId, jobSkeletonDatas);
        startButton.gameObject.SetActive(Raid.IsLeader);
        waitObject.SetActive(!Raid.IsLeader);
    }

    void RefreshChats()
    {
        int count = Raid.Chats.Count;
        for (int i = 0; i < chatTexts.Length; i++)
        {
            int idx = count - 1 - i;
            chatTexts[i].gameObject.SetActive(idx >= 0);
            if (idx >= 0)
                chatTexts[i].text = $"<color=#BAA0FF>{Raid.Chats[idx].Nickname} :</color> {Raid.Chats[idx].Text}";
        }
    }

    void OnClickSend()
    {
        Raid.SendRaidChat(chatInput.text);
        chatInput.text = string.Empty;
    }
}
