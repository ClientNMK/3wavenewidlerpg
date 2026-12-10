using System;
using System.Collections.Generic;
using BACKND;
using UnityEngine;

// 레이드 대기실 서버 (WorldServerScene 의 NetworkManager 오브젝트). 파티 = 방. 프로필 모음·방 채팅·시작 승인
// NetworkManager.Start(StartServer) 뒤에 등록되도록 실행 순서를 늦춘다
[DefaultExecutionOrder(100)]
public class RaidWorldServer : MonoBehaviour
{
    sealed class PlayerState
    {
        public RaidProfile profile;
        public DateTime lastChat = DateTime.MinValue;
    }

    static readonly Dictionary<ulong, PlayerState> states = new();
    static readonly HashSet<ulong> startingParties = new();
    bool registered = false;

    void Start()
    {
        if (registered || !NetworkServer.active)
            return;

        registered = true;
        NetworkServer.RegisterHandler<RaidProfileMessage>(OnProfile);
        NetworkServer.RegisterHandler<RaidSnapshotRequestMessage>(OnSnapshotRequest);
        NetworkServer.RegisterHandler<RaidChatSendMessage>(OnChat);
        NetworkServer.RegisterHandler<RaidStartRequestMessage>(OnStartRaid);
    }

    static bool TryParty(NetworkConnectionToClient _conn, out NetworkPartyInstance _party)
    {
        _party = null;
        if (_conn == null || _conn.identity == null)
            return false;

        _party = NetworkPartyManager.GetPlayerParty(_conn.identity.netId);
        return _party != null && _party.memberNetIds.Contains(_conn.identity.netId);
    }

    static PlayerState State(ulong _netId)
    {
        if (!states.TryGetValue(_netId, out PlayerState state))
            states[_netId] = state = new PlayerState();
        return state;
    }

    static void SendToParty<T>(NetworkPartyInstance _party, T _message) where T : struct, NetworkMessage
    {
        foreach (ulong netId in _party.memberNetIds)
            if (NetworkServer.connectionsByNetId.TryGetValue(netId, out NetworkConnectionToClient conn))
                conn.Send(_message);
    }

    static void BroadcastSnapshot(NetworkPartyInstance _party)
    {
        RaidSnapshotMessage snapshot = new() { partyId = _party.partyId, members = new List<RaidMemberSnapshot>() };
        foreach (ulong netId in _party.memberNetIds)
            snapshot.members.Add(new RaidMemberSnapshot { netId = netId, isLeader = netId == _party.leaderNetId, profile = State(netId).profile });
        SendToParty(_party, snapshot);
    }

    // 표시 전용 값 (전투·보상에 쓰지 않음)
    static void OnProfile(NetworkConnectionToClient _conn, RaidProfileMessage _msg)
    {
        if (!TryParty(_conn, out NetworkPartyInstance party) || startingParties.Contains(party.partyId))
            return;

        RaidProfile profile = _msg.profile;
        profile.nickname = Truncate(profile.nickname, 32);
        profile.gamerInDate = Truncate(profile.gamerInDate, 64);
        State(_conn.identity.netId).profile = profile;
        BroadcastSnapshot(party);
    }

    static string Truncate(string _s, int _max) => string.IsNullOrEmpty(_s) ? string.Empty : _s.Length <= _max ? _s : _s.Substring(0, _max);

    static void OnSnapshotRequest(NetworkConnectionToClient _conn, RaidSnapshotRequestMessage _msg)
    {
        if (TryParty(_conn, out NetworkPartyInstance party))
            BroadcastSnapshot(party);
    }

    static void OnChat(NetworkConnectionToClient _conn, RaidChatSendMessage _msg)
    {
        if (!TryParty(_conn, out NetworkPartyInstance party) || startingParties.Contains(party.partyId))
            return;

        string message = _msg.message?.Trim();
        if (string.IsNullOrEmpty(message) || message.Length > 200 || message.Contains("<") || message.Contains(">"))
            return;

        PlayerState state = State(_conn.identity.netId);
        if ((DateTime.UtcNow - state.lastChat).TotalSeconds < 0.6)
            return;

        state.lastChat = DateTime.UtcNow;
        SendToParty(party, new RaidChatBroadcastMessage { partyId = party.partyId, nickname = state.profile.nickname ?? string.Empty, jobTier = state.profile.jobTier,
            message = message, time = DateTime.UtcNow.ToString("O") });
    }

    static void OnStartRaid(NetworkConnectionToClient _conn, RaidStartRequestMessage _msg)
    {
        if (!TryParty(_conn, out NetworkPartyInstance party))
            return;

        if (party.leaderNetId != _conn.identity.netId)
        {
            _conn.Send(new RaidWorldErrorMessage { key = "Msg_RaidLeaderOnly" });
            return;
        }
        // 끝난 파티가 서버 수명 동안 쌓이지 않게 정리
        startingParties.RemoveWhere(x => NetworkPartyManager.GetParty(x) == null);
        if (!startingParties.Add(party.partyId))
            return;

        // 시작하면 방 목록에서 빼고 참가도 막음
        party.isPublic = false;
        SendToParty(party, new RaidStartApprovedMessage { partyId = party.partyId });
    }

    void OnDestroy()
    {
        states.Clear();
        startingParties.Clear();
    }
}
