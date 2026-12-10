using UnityEngine;
using UnityEngine.UI;

// 게임 설정 : 바꾸면 바로 적용·저장. 아직 시스템이 없는 항목(이펙트, 화면 흔들림, 절전 모드, 푸시, 야간 푸시)은 준비 중 안내
public class UIInGameSettingPopup_GamePanel : UIPanel
{
    static readonly SystemLanguage[] Languages = { SystemLanguage.Korean, SystemLanguage.English };

    [SerializeField] UICheckBoxButton bgmButton = null;
    [SerializeField] UICheckBoxButton sfxButton = null;
    [SerializeField] UICheckBoxButton damageTextButton = null;
    [SerializeField] Button[] languageButtons = null;
    [SerializeField] GameObject[] languageOnObjects = null;
    [SerializeField] Button[] comingSoonButtons = null;

    public override void Init()
    {
        base.Init();
        bgmButton.Button.onClick.AddListener(() =>
        {
            SoundManager.Instance.BgmVolume = bgmButton.IsActivate ? 0f : 1f;
            Refresh();
        });
        sfxButton.Button.onClick.AddListener(() =>
        {
            SoundManager.Instance.SfxVolume = sfxButton.IsActivate ? 0f : 1f;
            Refresh();
        });
        damageTextButton.Button.onClick.AddListener(() =>
        {
            DamageTextManager.Instance.IsShow = !damageTextButton.IsActivate;
            Refresh();
        });
        for (int i = 0; i < languageButtons.Length; i++)
        {
            SystemLanguage language = Languages[i];
            languageButtons[i].onClick.AddListener(() =>
            {
                StringManager.Instance.ChangeLanguage(language);
                Refresh();
            });
        }
        foreach (Button button in comingSoonButtons)
            button.onClick.AddListener(() => GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_ComingSoon")));
    }

    public override void Setup()
    {
        base.Setup();
        Refresh();
    }

    void Refresh()
    {
        bgmButton.SetActiveCheckImage(SoundManager.Instance.BgmVolume > 0f);
        sfxButton.SetActiveCheckImage(SoundManager.Instance.SfxVolume > 0f);
        damageTextButton.SetActiveCheckImage(DamageTextManager.Instance.IsShow);
        for (int i = 0; i < languageOnObjects.Length; i++)
            languageOnObjects[i].SetActive(StringManager.Instance.GetLanguageType() == Languages[i]);
    }
}
