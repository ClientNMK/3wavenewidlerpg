using System.Globalization;
using UnityEngine;

public enum GameType
{
    Title = 1,
    InGame,
}

public class GameManager : Singleton<GameManager>
{
    public GameType gameType = GameType.Title;

    public StoreType StoreType = StoreType.GoogleStore;
    public bool IsDevelopBuild = true;

    // 하위 UISystem 은 씬 전환 시에도 유지 (뒤로가기는 InputManager)
    public Canvas SystemCanvas = null;
    public UISystemScene UISystemScene = null;
    public InputManager InputManager = null;

    bool isPause = false;
    public bool IsPaused { get { return isPause; } }

    void Start()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        Application.runInBackground = true;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
    }

    // 인게임에서는 저장 커밋 완료 후 종료
    public void QuitGame()
    {
        if (gameType != GameType.InGame)
        {
            QuitApplication();
            return;
        }

        UserManager.Instance.SaveUserDatasImmediately(isSuccess =>
        {
            if (isSuccess)
                QuitApplication();
            else
                PopupManager.Instance.ShowPopup<UIConfirmPopup>()
                    .Setup(null, "저장에 실패했습니다.\n종료하면 최근 진행 내용이 사라질 수 있습니다.")
                    .SetCancel(null)
                    .SetConfirm("종료", QuitApplication);
        });
    }

    // 저장 없이 즉시 종료 (서버 점검, 중복 로그인 등 치명적 오류)
    public void QuitApplication()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void OnApplicationPause(bool _pause)
    {
        SetPause(_pause);
    }
    void OnApplicationFocus(bool _focus)
    {
        SetPause(!_focus);
    }

    void SetPause(bool _pause)
    {
        if (isPause == _pause || !BackendManager.Instance.IsInitialized)
            return;

        isPause = _pause;
        if (isPause)
        {
            if (gameType == GameType.InGame)
                UserManager.Instance.SaveUserDatasImmediately();
            return;
        }

        // 복귀 시 서버 시간 재동기화 후 오프라인 보상 처리
        BackendManager.Instance.BackendUtils.GetServerTime(callback =>
        {
            if (!callback.IsSuccess())
                return;

            TimeManager.Instance.SetTimestamp(BackendManager.Instance.BackendUtils.ServerTime);
            if (gameType == GameType.InGame)
                InGameManager.Instance.CheckOfflineReward();
        });
    }

    protected override void OnApplicationQuit()
    {
        base.OnApplicationQuit();
        if (gameType == GameType.InGame)
            UserManager.Instance.SaveUserDatasImmediately();
    }
}
