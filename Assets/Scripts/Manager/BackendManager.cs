using System;
using UnityEngine;
using BackEnd;

public class BackendManager : Singleton<BackendManager>
{
    public BackendUtils BackendUtils { get; } = new();
    public BackendLogin BackendLogin { get; } = new();
    public BackendGameData BackendGameData { get; } = new();
    // 캐릭터 단위 (ResetCharacter 에서 새로)
    public BackendPost BackendPost { get; private set; } = new();
    public BackendRank BackendRank { get; private set; } = new();
    public BackendChat BackendChat { get; private set; } = new();
    public BackendGuild BackendGuild { get; private set; } = new();
    public BackendPvp BackendPvp { get; private set; } = new();
    public BackendError BackendError { get; } = new();

    public bool IsInitialized { get { return Backend.IsInitialized; } }

    public void Init(Action _onInitialized)
    {
        if (Backend.IsInitialized)
        {
            HandleInitializedComplete(_onInitialized);
            return;
        }

        Backend.InitializeAsync(callback =>
        {
            if (callback.IsSuccess())
                HandleInitializedComplete(_onInitialized);
            else
                BackendError.ShowErrPopup(callback);
        });
    }

    // 캐릭터를 바꿀 때 : 채팅 연결과 길드·PVP·랭킹·우편 캐시를 버림 (구독도 함께 끊김)
    public void ResetCharacter()
    {
        BackendChat.Dispose();
        BackendPost = new();
        BackendRank = new();
        BackendChat = new();
        BackendGuild = new();
        BackendPvp = new();
    }

    void HandleInitializedComplete(Action _onInitialized)
    {
        // 뒤끝 콘솔에 등록할 구글 해시키
        if (Application.platform == RuntimePlatform.Android)
            Debug.Log("GoogleHash : " + Backend.Utils.GetGoogleHash());

        BackendError.Setup();
        _onInitialized?.Invoke();
    }

    void Update()
    {
        if (Backend.IsInitialized)
            SendQueue.Poll();
        BackendChat.Update();
    }

    protected override void OnApplicationQuit()
    {
        base.OnApplicationQuit();
        BackendChat.Dispose();
    }
}
