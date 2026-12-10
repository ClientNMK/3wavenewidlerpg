using System;
using UnityEngine;

public class UIInGameScene : UIScene
{
    // 사망 시 DEFEAT 를 전환 대기보다 더 오래 보여줌
    const float DefeatHoldTime = 1f;

    [SerializeField] UIInGameFadeInOutPanel inGameFadeInOutPanel = null;
    [SerializeField] GameObject defeatImage = null;
    [SerializeField] UIInGameSkillDimPanel skillDimPanel = null;
    [SerializeField] UIInGameStageNoticePanel stageNoticePanel = null;
    public UIInGameStageNoticePanel StageNoticePanel => stageNoticePanel;
    // 페이드·딤·스테이지 문구 연출 중 (전투 시작 대기)
    public bool IsScreenCovered => inGameFadeInOutPanel.IsPlaying || skillDimPanel.IsDimming || stageNoticePanel.gameObject.activeSelf;

    [Header("HUD")]
    [SerializeField] UIInGameMainProfilePanel profilePanel = null;
    [SerializeField] UIInGameMainGoodsPanel goodsPanel = null;
    [SerializeField] UIInGameMainStagePanel stagePanel = null;
    public UIInGameMainStagePanel StagePanel => stagePanel;
    [SerializeField] UIInGameMainSkillPanel skillPanel = null;
    public UIInGameMainSkillPanel SkillPanel => skillPanel;
    [SerializeField] UIInGameMainMenuButtonPanel mainMenuButtonPanel = null;
    public UIInGameMainMenuButtonPanel MainMenuButtonPanel => mainMenuButtonPanel;
    [SerializeField] UIInGameExpandMenuPanel expandMenuPanel = null;
    [SerializeField] UIInGameQuickMenuPanel quickMenuPanel = null;
    [SerializeField] UIInGamePvpPanel pvpPanel = null;
    public UIInGamePvpPanel PvpPanel => pvpPanel;
    [SerializeField] UIInGameRaidPanel raidPanel = null;
    public UIInGameRaidPanel RaidPanel => raidPanel;
    public JoystickController JoystickController = null;

    [SerializeField] float fadeOutDuration = 0.6f;
    [SerializeField] float fadeOutDelayDuration = 0.35f;
    [SerializeField] float fadeInDuration = 0.7f;
    [SerializeField] float fadeInDelayDuration = 0f;

    void Awake()
    {
        defeatImage.SetActive(false);
    }

    // 인게임 매니저 Setup 이후 호출 (메인 캐릭터, 유저 데이터 필요)
    public void Setup()
    {
        profilePanel.Setup();
        goodsPanel.Setup();
        stagePanel.Setup();
        skillPanel.Setup();
        mainMenuButtonPanel.Setup();
        expandMenuPanel.Setup();
        quickMenuPanel.Setup();
    }

    // PVP 전투 화면 : 프로필·재화·스테이지·메뉴 대신 PVP 패널, 하단 스킬 줄은 소환수 쪽만 숨김
    public void SetPvpMode(bool _active)
    {
        SetActiveMainHud(!_active);
        pvpPanel.gameObject.SetActive(_active);
    }

    public void SetRaidMode(bool _active)
    {
        SetActiveMainHud(!_active);
        raidPanel.gameObject.SetActive(_active);
    }

    // PVP·레이드 전투 화면에서는 프로필·재화·스테이지·메뉴, 스킬 줄의 소환수 쪽을 숨김
    void SetActiveMainHud(bool _active)
    {
        profilePanel.gameObject.SetActive(_active);
        goodsPanel.gameObject.SetActive(_active);
        stagePanel.gameObject.SetActive(_active);
        mainMenuButtonPanel.gameObject.SetActive(_active);
        expandMenuPanel.gameObject.SetActive(_active);
        quickMenuPanel.gameObject.SetActive(_active);
        skillPanel.SetActiveSummon(_active);
    }

    // _fadeOutAction : 완전히 어두워졌을 때 (화면 재구성), _fadeInAction : 다시 밝아진 뒤, _isBoss : 보스 도전 (경계 빛 붉게)
    public void FadeInOut(Action _fadeOutAction = null, Action _fadeInAction = null, bool _isBoss = false)
    {
        inGameFadeInOutPanel.FadeOut(fadeOutDuration, fadeOutDelayDuration, _fadeOutAction,
            () => inGameFadeInOutPanel.FadeIn(fadeInDuration, fadeInDelayDuration, _fadeInAction), _isBoss);
    }

    // 메인 캐릭터 사망 : 어두워지는 동안 DEFEAT 표시, 밝아지기 시작할 때 숨김
    public void ShowDefeat(Action _fadeOutAction, Action _fadeInAction = null)
    {
        defeatImage.SetActive(true);
        inGameFadeInOutPanel.FadeOut(fadeOutDuration, fadeOutDelayDuration + DefeatHoldTime, _fadeOutAction, () =>
        {
            defeatImage.SetActive(false);
            inGameFadeInOutPanel.FadeIn(fadeInDuration, fadeInDelayDuration, _fadeInAction);
        });
    }
}
