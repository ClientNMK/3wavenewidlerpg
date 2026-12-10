using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum InGameType
{
    Stage_Normal = 1,
    Stage_Boss,
    Dungeon,
    GuildBoss,
    GuildSiege,
    Pvp,
    Raid,
}

public class InGameManager : MonoBehaviour
{
    // 랭킹 점수 갱신 주기 (바뀐 점수만 전송)
    const float RankUpdateInterval = 300f;

    public static InGameManager Instance { get; private set; }

    public InGameType CurInGameType = InGameType.Stage_Normal;
    public UIInGameScene UIInGameScene = null;
    public CameraManager CameraManager = null;
    public Canvas HpBarCanvas = null;
    public Canvas DamageTextCanvas = null;

    Dictionary<InGameType, InGameController> inGameControllers = new();
    InGameController curController = null;
    public InGameController CurController => curController;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        GameManager.Instance.gameType = GameType.InGame;
        SoundManager.Instance.PlayBgm(BGMType.InGame);

        InGameBuffManager.Instance.Setup();
        InGameGrowthManager.Instance.Setup();
        ItemManager.Instance.Setup();
        InGameMissionManager.Instance.Setup();
        InGameMapManager.Instance.Setup();
        InGameSkillManager.Instance.Setup();
        InGameCharacterManager.Instance.Setup();
        UIInGameScene.Setup();
        CameraManager.Setup(InGameCharacterManager.Instance.MainCharacter.transform, InGameMapManager.Instance.MapBounds);

        CheckOfflineReward();
        ItemManager.Instance.RechargeDungeonTickets();
        BackendManager.Instance.BackendChat.Setup();
        BackendManager.Instance.BackendGuild.Setup();
        BackendManager.Instance.BackendPvp.Setup();
        // static 이라 InGameScene 을 다시 열어도 남음
        UIInGameContentsSettingPopup.StopAutoChallenge();
        ChangeController(InGameType.Stage_Normal);
        InvokeRepeating(nameof(UpdateRankScores), RankUpdateInterval, RankUpdateInterval);
    }

    void UpdateRankScores() => BackendManager.Instance.BackendRank.UpdateMyScores();

    // 앱 시작 및 백그라운드 복귀 시 호출
    public void CheckOfflineReward()
    {
        long lastSave = UserManager.Instance.UserProfileData.LastSaveTimestamp;
        if (lastSave <= 0)
            return;

        long offlineSeconds = TimeManager.Instance.GetCurrentTimeStamp() - lastSave;
        Debug.Log($"[InGame] Offline seconds : {offlineSeconds}");
        // TODO : 오프라인 보상 지급
    }

    public void ChangeController(InGameType _inGameType)
    {
        curController?.Release();

        InGameType prevInGameType = CurInGameType;
        CurInGameType = _inGameType;
        if (!inGameControllers.TryGetValue(_inGameType, out curController))
        {
            curController = CreateController(_inGameType);
            inGameControllers.Add(_inGameType, curController);
        }
        curController.Setup();

        // 던전·길드 콘텐츠에서 일반 스테이지로 돌아오면 들어갈 때 보던 팝업을 다시 엶 (컨텐츠 팝업은 마지막 탭 그대로)
        if (_inGameType != InGameType.Stage_Normal)
            return;
        switch (prevInGameType)
        {
            case InGameType.Dungeon:
            case InGameType.Raid:
                UIInGameScene.MainMenuButtonPanel.OnClickMenuButton(MenuId.Contents);
                break;
            case InGameType.GuildBoss:
                PopupManager.Instance.ShowPopup<UIInGameGuildPopup>();
                PopupManager.Instance.ShowPopup<UIInGameGuildBossPopup>();
                break;
            case InGameType.GuildSiege:
                PopupManager.Instance.ShowPopup<UIInGameGuildPopup>();
                PopupManager.Instance.ShowPopup<UIInGameGuildSiegePopup>();
                break;
        }
    }

    // 페이드·딤이 끝난 뒤 현재 컨트롤러의 전투 시작 (화면이 가려진 동안 전투가 진행되지 않게). 다시 부르면 이전 대기는 취소
    Coroutine readyBattleRoutine = null;
    public void ReadyBattle()
    {
        if (readyBattleRoutine != null)
            StopCoroutine(readyBattleRoutine);
        readyBattleRoutine = StartCoroutine(CoReadyBattle());
    }

    IEnumerator CoReadyBattle()
    {
        yield return new WaitWhile(() => UIInGameScene.IsScreenCovered);
        readyBattleRoutine = null;
        curController.StartBattle();
    }

    InGameController CreateController(InGameType _inGameType)
    {
        switch (_inGameType)
        {
            case InGameType.Stage_Boss:
                return new InGameController_BossStage();
            case InGameType.Dungeon:
                return new InGameController_Dungeon();
            case InGameType.GuildBoss:
                return new InGameController_GuildBoss();
            case InGameType.GuildSiege:
                return new InGameController_GuildSiege();
            case InGameType.Raid:
                return new InGameController_Raid();
            case InGameType.Pvp:
                return new InGameController_Pvp();
            case InGameType.Stage_Normal:
            default:
                return new InGameController_NormalStage();
        }
    }

    void FixedUpdate()
    {
        curController?.UpdateController();
    }
}
