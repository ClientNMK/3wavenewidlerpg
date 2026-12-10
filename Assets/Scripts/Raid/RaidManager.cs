using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BACKND;

public class RaidRoomInfo
{
    public ulong RoomId;
    public int Step;
    public string LeaderName;
    public int MemberCount;
    public int MaxMemberCount;
}

// 디펜스 레이드 대기실 (뒤끝 월드 파티 = 방). 레이드 탭을 열 때 접속, 벗어나면 끊음(방·시작 중이면 유지).
// 방 이름 "Raid:{빌드}:{단계}:{방장}" (월드는 개발·라이브 빌드가 같이 써서 같은 빌드의 방만 보임). 입장 = 준비, 방장이 시작하면
// 서버가 방을 닫고 전원에게 승인 → 각자 InGameController_Raid 로. 방장이 나가면 남은 인원도 나가 방을 없앰. 초대는 채팅에 방 링크
public class RaidManager : Singleton<RaidManager>
{
    public const int MaxMembers = 4;
    public static int StepCount => DataManager.Instance.DungeonData.Datas.Values.Count(x => x.Dungeon_Type == DungeonType.Raid);
    const long HelpCoolTime = 60L;

    readonly List<RaidRoomInfo> rooms = new();
    readonly List<RaidMemberSnapshot> members = new();
    readonly List<ChatMessage> chats = new();
    ulong leaderNetId = 0;
    bool joining = false;
    bool leaving = false;
    bool starting = false;
    // 채팅 방 링크로 들어갈 방 (방 목록을 받은 뒤 처리)
    ulong helpRoomId = 0;
    // 빠른 매칭 단계 (방 목록을 받은 뒤 빈자리 방에 들어가거나 새로 만듦)
    int quickStep = 0;

    public IReadOnlyList<RaidRoomInfo> Rooms => rooms;
    public IReadOnlyList<RaidMemberSnapshot> Members => members;
    public IReadOnlyList<ChatMessage> Chats => chats;
    public RaidRoomInfo CurrentRoom { get; private set; } = null;
    public bool IsLeader => NetworkClient.Party.IsLeader;
    public RaidCombatClient Combat { get; } = new();

    public event Action OnRoomListChanged;
    public event Action OnRoomJoined;
    public event Action OnRoomLeft;
    public event Action OnMembersChanged;
    public event Action OnChatsChanged;

    static string BuildKey => GameManager.Instance.IsDevelopBuild ? "Dev" : "Kr1";
    string HelpTimeKey => $"RaidHelpTime_{UserManager.Instance.UserInfo.inDate}";

    // 없으면 기본값 (프로필이 아직 안 온 파티원)
    public RaidMemberSnapshot FindMember(ulong _netId) => members.Find(x => x.netId == _netId);

    public static DungeonData GetDungeonData(int _step) => DataManager.Instance.DungeonData.GetData(DungeonData.GetId(DungeonType.Raid, _step));

    // 레이드 탭을 열 때. 접속돼 있으면 방 목록만 다시
    public void Connect()
    {
        if (NetworkClient.isConnected)
        {
            RefreshRoomList();
            return;
        }
        if (NetworkClient.active)
            return;

        // NetworkClient.Shutdown 이 핸들러·이벤트를 비우므로 접속마다 다시 등록
        NetworkClient.Party.OnUpdated -= OnPartyUpdated;
        NetworkClient.Party.OnDisbanded -= OnPartyDisbanded;
        NetworkClient.Party.OnListReceived -= OnPartyListReceived;
        NetworkClient.Party.OnError -= OnPartyError;
        NetworkClient.Party.OnUpdated += OnPartyUpdated;
        NetworkClient.Party.OnDisbanded += OnPartyDisbanded;
        NetworkClient.Party.OnListReceived += OnPartyListReceived;
        NetworkClient.Party.OnError += OnPartyError;
        NetworkClient.ReplaceHandler<RaidSnapshotMessage>(OnSnapshot);
        NetworkClient.ReplaceHandler<RaidChatBroadcastMessage>(OnChat);
        NetworkClient.ReplaceHandler<RaidStartApprovedMessage>(OnStartApproved);
        NetworkClient.ReplaceHandler<RaidWorldErrorMessage>(_msg => Toast(_msg.key));
        NetworkManager.Instance.StartClient(UserManager.Instance.UserInfo.inDate);
        // StartClient 가 두 이벤트를 대입(=)으로 덮어쓰므로 호출 뒤에 구독
        NetworkClient.OnConnectedEvent += RefreshRoomList;
        NetworkClient.OnDisconnectedEvent += OnWorldDisconnected;
    }

    // 월드 동시 접속 한도를 아끼려고 레이드 탭을 벗어나면 끊음 (방 참여·입장 중이면 유지)
    public void Disconnect()
    {
        if (!NetworkClient.active || NetworkClient.Party.IsInParty || joining || starting)
            return;

        // 의도한 종료라 끊김 안내 없음. 다음 Connect 에서 다시 구독
        NetworkClient.OnConnectedEvent -= RefreshRoomList;
        NetworkClient.OnDisconnectedEvent -= OnWorldDisconnected;
        helpRoomId = 0;
        quickStep = 0;
        NetworkManager.Instance.StopClient();
    }

    public void RefreshRoomList()
    {
        if (!NetworkClient.isConnected)
        {
            Toast("Msg_WorldNotConnected");
            return;
        }
        NetworkClient.Party.RequestList();
    }

    public void CreateRoom(int _step)
    {
        if (!CanJoin() || !CanEnterStep(_step))
            return;

        joining = true;
        NetworkClient.Party.Create($"Raid:{BuildKey}:{_step}:{UserManager.Instance.UserInfo.nickname}", MaxMembers, true);
    }

    public void JoinRoom(RaidRoomInfo _room)
    {
        if (!CanJoin() || !CanEnterStep(_room.Step))
            return;

        joining = true;
        NetworkClient.Party.Join(_room.RoomId);
    }

    public void QuickMatch(int _step)
    {
        if (!CanJoin() || !CanEnterStep(_step))
            return;

        quickStep = _step;
        NetworkClient.Party.RequestList();
    }

    public void LeaveRoom()
    {
        if (leaving || !NetworkClient.Party.IsInParty)
            return;

        // 끝은 OnDisbanded 에서 (UI 를 먼저 닫지 않음)
        leaving = true;
        NetworkClient.Party.Leave();
    }

    public void SendRaidChat(string _text)
    {
        if (!NetworkClient.Party.IsInParty || starting || string.IsNullOrWhiteSpace(_text))
            return;

        _text = _text.Trim();
        if (_text.Length > 200)
            _text = _text.Substring(0, 200);
        if (!_text.Contains("<") && !_text.Contains(">"))
            NetworkClient.Send(new RaidChatSendMessage { message = _text });
    }

    // 입장 = 준비. 인원(1~4명)과 상관없이 방장이 바로 시작
    public void StartRaid()
    {
        if (!starting && IsLeader)
            NetworkClient.Send(new RaidStartRequestMessage());
    }

    // 채팅에 방 링크 (다음 요청 가능 시각은 재시작해도 유지되게 계정별 PlayerPrefs)
    public void SendHelp()
    {
        if (CurrentRoom == null)
            return;

        long now = TimeManager.Instance.GetCurrentTimeStamp();
        long remain = long.Parse(PlayerPrefs.GetString(HelpTimeKey, "0")) - now;
        if (remain > 0L)
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_RaidHelpCoolTime", remain));
            return;
        }
        PlayerPrefs.SetString(HelpTimeKey, (now + HelpCoolTime).ToString());
        BackendManager.Instance.BackendChat.SendRaidHelp(CurrentRoom.RoomId, CurrentRoom.Step);
        Toast("Msg_RaidHelpSent");
    }

    // 채팅의 방 링크를 누르면
    public void JoinHelpRoom(ulong _roomId)
    {
        helpRoomId = _roomId;
        Connect();
    }

    // 다른 컨텐츠 중, 내 도전 단계(클리어 단계 + 1) 초과, 추천 스테이지 미도달이면 안내
    public static bool CanEnterStep(int _step)
    {
        string message = InGameManager.Instance.CurInGameType != InGameType.Stage_Normal ? StringManager.Instance.GetStringText("Msg_CannotMoveStage") : GetStepLockText(_step);
        if (message == null)
            return true;

        GameManager.Instance.UISystemScene.ShowToastMessagePanel(message);
        return false;
    }

    // 입장 불가 사유. 입장 가능하면 null
    public static string GetStepLockText(int _step)
    {
        // 단계는 방 이름에서 오므로 차트에 없는 값일 수 있음
        DungeonData dungeonData = GetDungeonData(_step);
        if (dungeonData == null || _step > UserManager.Instance.UserDungeonData.GetStep(DungeonType.Raid) + 1)
            return StringManager.Instance.GetStringText("Msg_RaidStepLimit");

        int stage = dungeonData.Recommended_Stage;
        if (stage > UserManager.Instance.UserProfileData.MaxStage)
            return StringManager.Instance.GetStringText("Msg_RequiredStage", $"{(stage - 1) / 25 + 1}-{(stage - 1) % 25 + 1}");
        return null;
    }

    bool CanJoin()
    {
        string key = NetworkClient.isConnecting ? "Msg_WorldConnecting" : !NetworkClient.isConnected ? "Msg_WorldNotConnected"
            : NetworkClient.Party.IsInParty ? "Msg_RaidAlreadyInRoom" : joining || leaving || starting ? "Msg_RaidWait" : null;
        if (key == null)
            return true;

        Toast(key);
        return false;
    }

    // 결과 뒤 나가기 : 파티 해산 + 일반 스테이지 (받은 보상이 있으면 밝아진 뒤 보상 팝업)
    public void ExitRaid(List<RewardData> _rewards = null)
    {
        LeaveRoom();
        PopupManager.Instance.CloseAllPopup();
        InGameManager.Instance.UIInGameScene.FadeInOut(() => InGameMapManager.Instance.MoveInGameStage(InGameType.Stage_Normal),
            _rewards == null || _rewards.Count == 0 ? null : () => PopupManager.Instance.ShowPopup<UIInGameRewardPopup>().ShowResult(_rewards));
    }

    void OnPartyListReceived(IReadOnlyList<NetworkPartyListItem> _parties)
    {
        rooms.Clear();
        foreach (NetworkPartyListItem party in _parties)
        {
            if (TryParseRoomName(party.partyName, out int step, out string leaderName))
                rooms.Add(new RaidRoomInfo { RoomId = party.partyId, Step = step, LeaderName = leaderName, MemberCount = party.memberCount, MaxMemberCount = party.maxMembers });
        }
        OnRoomListChanged?.Invoke();

        if (quickStep > 0)
        {
            int step = quickStep;
            quickStep = 0;
            RaidRoomInfo room = rooms.Find(x => x.Step == step && x.MemberCount < x.MaxMemberCount);
            if (room != null)
                JoinRoom(room);
            else
                CreateRoom(step);
            return;
        }

        if (helpRoomId == 0)
            return;

        ulong roomId = helpRoomId;
        helpRoomId = 0;
        RaidRoomInfo helpRoom = rooms.Find(x => x.RoomId == roomId);
        if (helpRoom != null)
        {
            JoinRoom(helpRoom);
            return;
        }
        // 가득 찬 방·시작한 방은 목록에 없으므로 직접 들어가 보고 서버 답으로 안내 (OnPartyError)
        if (!CanJoin())
            return;

        joining = true;
        NetworkClient.Party.Join(roomId);
    }

    static bool TryParseRoomName(string _name, out int _step, out string _leaderName)
    {
        _step = 0;
        _leaderName = string.Empty;
        string[] tokens = string.IsNullOrEmpty(_name) ? Array.Empty<string>() : _name.Split(':', 4);
        if (tokens.Length != 4 || tokens[0] != "Raid" || tokens[1] != BuildKey || !int.TryParse(tokens[2], out _step) || _step <= 0)
            return false;

        _leaderName = tokens[3];
        return true;
    }

    void OnPartyUpdated(NetworkPartyInstance _party)
    {
        if (!NetworkClient.Party.IsInParty)
            return;

        bool firstJoin = CurrentRoom == null || CurrentRoom.RoomId != NetworkClient.Party.PartyId;
        // 방 링크로 바로 들어간 다른 빌드 방이면 바로 나감
        if (!TryParseRoomName(NetworkClient.Party.PartyName, out int step, out string leaderName))
        {
            joining = false;
            Toast("Msg_RaidRoomNotFound");
            NetworkClient.Party.Leave();
            return;
        }
        // SDK 는 방장이 나가면 방장을 넘기므로, 방장이 바뀌면 남은 인원도 나가 방을 없앰 (전투 중에는 서버가 실패 처리)
        if (!firstJoin && !starting && leaderNetId != NetworkClient.Party.LeaderNetId)
        {
            Toast("Msg_RaidRoomDisbanded");
            LeaveRoom();
            return;
        }

        leaderNetId = NetworkClient.Party.LeaderNetId;
        CurrentRoom = new RaidRoomInfo { RoomId = NetworkClient.Party.PartyId, Step = step, LeaderName = leaderName, MemberCount = NetworkClient.Party.MemberCount,
            MaxMemberCount = NetworkClient.Party.MaxMembers };
        joining = leaving = false;
        if (firstJoin)
        {
            chats.Clear();
            members.Clear();
            OnRoomJoined?.Invoke();
            PopupManager.Instance.ShowPopup<UIInGameRaidRoomPopup>();
        }
        OnMembersChanged?.Invoke();
        // 인원이 바뀔 때마다 서버에 파티 프로필을 다시 요청하고 내 프로필을 보냄
        NetworkClient.Send(new RaidSnapshotRequestMessage());
        PvpData myData = new();
        myData.TakeSnapshot();
        NetworkClient.Send(new RaidProfileMessage { profile = RaidProfile.From(myData) });
    }

    void OnSnapshot(RaidSnapshotMessage _msg)
    {
        if (CurrentRoom == null || CurrentRoom.RoomId != _msg.partyId)
            return;

        members.Clear();
        if (_msg.members != null)
            members.AddRange(_msg.members);
        OnMembersChanged?.Invoke();
    }

    void OnChat(RaidChatBroadcastMessage _msg)
    {
        if (CurrentRoom == null || CurrentRoom.RoomId != _msg.partyId)
            return;

        chats.Add(new ChatMessage { Kind = ChatKind.Normal, Nickname = _msg.nickname, JobTier = _msg.jobTier, Text = _msg.message, Time = _msg.time,
            IsMine = _msg.nickname == UserManager.Instance.UserInfo.nickname });
        if (chats.Count > 30)
            chats.RemoveAt(0);
        OnChatsChanged?.Invoke();
    }

    // 서버가 파티 전원에게 보냄
    void OnStartApproved(RaidStartApprovedMessage _msg)
    {
        if (CurrentRoom == null || CurrentRoom.RoomId != _msg.partyId || starting)
            return;

        starting = true;
        DungeonData dungeonData = GetDungeonData(CurrentRoom.Step);
        PopupManager.Instance.CloseAllPopup();
        InGameManager.Instance.UIInGameScene.FadeInOut(() => InGameMapManager.Instance.MoveInGameStage(InGameType.Raid, dungeonData));
    }

    void OnPartyDisbanded()
    {
        joining = leaving = starting = false;
        CurrentRoom = null;
        members.Clear();
        chats.Clear();
        OnRoomLeft?.Invoke();
    }

    // 접속 실패 때도 불림. SDK 끊김 처리가 끝난 뒤 실행 (콜백 안에서 다시 접속하면 남은 정리 코드가 새 연결을 지움)
    void OnWorldDisconnected() => StartCoroutine(CoHandleWorldDisconnected());

    IEnumerator CoHandleWorldDisconnected()
    {
        yield return null;
        helpRoomId = 0;
        quickStep = 0;
        OnPartyDisbanded();
        Toast("Msg_WorldNotConnected");
        if (InGameManager.Instance.CurInGameType == InGameType.Raid)
            ExitRaid();
    }

    // SDK 영문 오류(NetworkPartyManager)를 안내 문구로
    void OnPartyError(string _message)
    {
        joining = leaving = false;
        if (_message == "Party is full." || _message.StartsWith("Party is not public"))
            Toast("Msg_RaidRoomFull");
        else if (_message == "Party not found.")
            Toast("Msg_RaidRoomNotFound");
        else
        {
            Debug.LogWarning("[Raid] " + _message);
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(_message);
        }
    }

    static void Toast(string _key) => GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText(_key));

    void OnDestroy()
    {
        NetworkClient.Party.OnUpdated -= OnPartyUpdated;
        NetworkClient.Party.OnDisbanded -= OnPartyDisbanded;
        NetworkClient.Party.OnListReceived -= OnPartyListReceived;
        NetworkClient.Party.OnError -= OnPartyError;
    }
}
