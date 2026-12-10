using System;
using System.Collections.Generic;
using UnityEngine;
using BackndChat;

public enum ChatKind
{
    Normal,
    Whisper,
    // 신화 이상 장비 소환 알림 (Text = 장비 Id)
    Summon,
    // 콘솔 공지
    Notice,
    // 레이드 방 링크 (Text = "방 번호,단계")
    RaidHelp,
}

public class ChatMessage
{
    public ChatKind Kind;
    public string Nickname;
    public int JobTier;
    public int Level;
    // 스테이지 랭킹 (0 = 순위 없음)
    public int Rank;
    public string Text;
    public string Time;
    public bool IsMine;
    // 내가 보낸 귓속말의 상대
    public string WhisperTo;
    // 신고용
    public ulong Index;
    public string Tag;
}

// 뒤끝 채팅 : 오픈 채널 하나(기존 프로젝트와 같은 이름, 개발 빌드는 server-dev), 귓속말, 차단, 신고.
// 보내는 글 = "종류|전직|레벨|순위|본문" (받는 쪽이 아바타·랭킹 테두리를 그림)
public class BackendChat : IChatClientListener
{
    const string ChannelName = "server-1";
    const int MaxMessages = 100;

    ChatClient client = null;
    ChannelInfo channel = null;
    int myRank = 0;

    // 오래된 것부터
    public List<ChatMessage> Messages { get; } = new();
    public Action<ChatMessage> OnMessage = null;
    // 입장, 차단, 콘솔 숨김/삭제로 목록이 다시 정해지면
    public Action OnChangeMessages = null;

    public bool IsConnected => channel != null;

    // 인게임 진입·채팅 팝업 열 때. 채널에 못 들어가 있으면(처음, 입장 실패) 다시 입장 요청
    public void Setup()
    {
        if (client == null)
            client = new ChatClient(this, new ChatClientArguments { Avatar = "default" });
        if (!IsConnected)
            client.SendJoinOpenChannel(GameManager.Instance.IsDevelopBuild ? "server-dev" : "server-kr", ChannelName);
        RefreshMyRank();
    }

    public void RefreshMyRank() => BackendManager.Instance.BackendRank.GetMyRank(RankType.Stage, _rank => myRank = _rank);

    public void Update() => client?.Update();
    public void Dispose() => client?.Dispose();

    public void Send(string _text, string _whisperTo = null)
    {
        string body = Format(ChatKind.Normal, _text);
        if (_whisperTo == null)
        {
            client.SendChatMessage(channel.ChannelGroup, channel.ChannelName, channel.ChannelNumber, body);
            return;
        }

        // 보낸 귓속말은 서버가 돌려주는지와 상관없이 바로 표시 (돌아온 내 귓속말은 OnWhisperMessage 에서 버림)
        client.SendWhisperMessage(_whisperTo, body);
        ChatMessage message = Parse(UserManager.Instance.UserInfo.nickname, body, DateTime.Now.ToString("O"), 0, null, true);
        message.WhisperTo = _whisperTo;
        Add(message);
    }

    public void SendSummonNotice(int _equipmentId)
    {
        if (IsConnected)
            client.SendChatMessage(channel.ChannelGroup, channel.ChannelName, channel.ChannelNumber, Format(ChatKind.Summon, _equipmentId.ToString()));
    }

    public void SendRaidHelp(ulong _roomId, int _step)
    {
        if (IsConnected)
            client.SendChatMessage(channel.ChannelGroup, channel.ChannelName, channel.ChannelNumber, Format(ChatKind.RaidHelp, $"{_roomId},{_step}"));
    }

    public void Block(string _nickname)
    {
        client.SendAddBlockGamer(_nickname);
        Messages.RemoveAll(x => x.Nickname == _nickname);
        OnChangeMessages?.Invoke();
    }

    // 콘솔에 정한 첫 신고 사유로
    public void Report(ChatMessage _message)
    {
        foreach (KeyValuePair<string, string> reason in client.GetReportReasons())
        {
            client.SendReportChatMessage(_message.Index, _message.Tag, reason.Key, reason.Value);
            return;
        }
    }

    string Format(ChatKind _kind, string _text)
    {
        UserProfileData profile = UserManager.Instance.UserProfileData;
        return $"{(int)_kind}|{profile.JobTier}|{profile.Level}|{myRank}|{_text}";
    }

    // 형식이 다른 글(다른 버전·콘솔)은 본문 그대로
    ChatMessage Parse(string _nickname, string _body, string _time, ulong _index, string _tag, bool _isWhisper)
    {
        ChatMessage message = new() { Kind = ChatKind.Normal, Nickname = _nickname, Text = _body, Time = _time, Index = _index, Tag = _tag,
            IsMine = _nickname == UserManager.Instance.UserInfo.nickname };
        string[] parts = _body.Split('|', 5);
        if (parts.Length == 5 && int.TryParse(parts[0], out int kind) && int.TryParse(parts[1], out message.JobTier) && int.TryParse(parts[2], out message.Level)
            && int.TryParse(parts[3], out message.Rank))
        {
            message.Kind = (ChatKind)kind;
            message.Text = parts[4];
        }
        if (_isWhisper)
            message.Kind = ChatKind.Whisper;
        return message;
    }

    ChatMessage ToMessage(MessageInfo _info)
    {
        if (_info.MessageType == MESSAGE_TYPE.SYSTEM_MESSAGE)
            return new ChatMessage { Kind = ChatKind.Notice, Text = _info.Message, Time = _info.Time, Index = _info.Index, Tag = _info.Tag };
        return Parse(_info.GamerName, _info.Message, _info.Time, _info.Index, _info.Tag, false);
    }

    void Add(ChatMessage _message)
    {
        if (_message.Kind != ChatKind.Notice && client.GetBlockGamers().Exists(x => x.GamerName == _message.Nickname))
            return;

        Messages.Add(_message);
        if (Messages.Count > MaxMessages)
            Messages.RemoveAt(0);
        OnMessage?.Invoke(_message);
    }

    void Remove(MessageInfo _info)
    {
        Messages.RemoveAll(x => x.Index == _info.Index && x.Tag == _info.Tag);
        OnChangeMessages?.Invoke();
    }

    static void Toast(string _key) => GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText(_key));

    // ------------------------------------------------------------------ IChatClientListener (client.Update 안에서 호출)
    public void OnJoinChannel(ChannelInfo _channel)
    {
        channel = _channel;
        Messages.Clear();
        foreach (MessageInfo info in _channel.Messages)
            Messages.Add(ToMessage(info));
        if (Messages.Count > MaxMessages)
            Messages.RemoveRange(0, Messages.Count - MaxMessages);
        OnChangeMessages?.Invoke();
    }

    public void OnLeaveChannel(ChannelInfo _channel) => channel = null;
    public void OnChatMessage(MessageInfo _info) => Add(ToMessage(_info));
    public void OnWhisperMessage(WhisperMessageInfo _info)
    {
        if (_info.FromGamerName != UserManager.Instance.UserInfo.nickname)
            Add(Parse(_info.FromGamerName, _info.Message, _info.Time, _info.Index, _info.Tag, true));
    }

    public void OnHideMessage(MessageInfo _info) => Remove(_info);
    public void OnDeleteMessage(MessageInfo _info) => Remove(_info);

    public void OnSuccess(SUCCESS_MESSAGE _success, object _param)
    {
        if (_success == SUCCESS_MESSAGE.REPORT)
            Toast("Msg_ChatReported");
    }

    public void OnError(ERROR_MESSAGE _error, object _param)
    {
        if (_error == ERROR_MESSAGE.CHAT_BAN)
            Toast("Msg_ChatBan");
        else
            Debug.Log($"[Chat] {_error}");
    }

    public void OnJoinChannelPlayer(string _channelGroup, string _channelName, ulong _channelNumber, PlayerInfo _player) { }
    public void OnLeaveChannelPlayer(string _channelGroup, string _channelName, ulong _channelNumber, PlayerInfo _player) { }
    public void OnUpdatePlayerInfo(string _channelGroup, string _channelName, ulong _channelNumber, PlayerInfo _player) { }
    public void OnChangeGamerName(string _oldGamerName, string _newGamerName) { }
    public void OnTranslateMessage(Dictionary<string, MessageInfo> _messages) { }
}
