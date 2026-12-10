using UnityEngine;
using UnityEngine.UI;

// 우측 상단 펼침 메뉴 (랭킹, 우편, 설정, 절전모드). showButton 으로 펼치고 closeButton 으로 접음
public class UIInGameExpandMenuPanel : UIPanel
{
    [SerializeField] UIInGameExpandMenuButton showButton = null;

    [Header("ExpandMenuPanel")]
    [SerializeField] GameObject expandMenuPanel = null;
    [SerializeField] Button closeButton = null;
    [SerializeField] UIInGameExpandMenuButton rankButton = null;
    [SerializeField] UIInGameExpandMenuButton postButton = null;
    [SerializeField] UIInGameExpandMenuButton settingButton = null;
    [SerializeField] UIInGameExpandMenuButton sleepModeButton = null;

    public override void Init()
    {
        base.Init();
        showButton.Button.onClick.AddListener(() => SetActiveExpandMenu(true));
        closeButton.onClick.AddListener(() => SetActiveExpandMenu(false));
        settingButton.Button.onClick.AddListener(() =>
        {
            SetActiveExpandMenu(false);
            PopupManager.Instance.ShowPopup<UIInGameSettingPopup>();
        });
        postButton.Button.onClick.AddListener(() =>
        {
            SetActiveExpandMenu(false);
            PopupManager.Instance.ShowPopup<UIInGamePostPopup>();
        });
        rankButton.Button.onClick.AddListener(() =>
        {
            SetActiveExpandMenu(false);
            PopupManager.Instance.ShowPopup<UIInGameRankPopup>();
        });
        sleepModeButton.Button.onClick.AddListener(() =>
        {
            SetActiveExpandMenu(false);
            PopupManager.Instance.ShowPopup<UIInGameSleepModePopup>();
        });
        SetActiveExpandMenu(false);
    }

    public override void Setup()
    {
        base.Setup();
        showButton.Setup();
        rankButton.Setup();
        postButton.Setup();
        settingButton.Setup();
        sleepModeButton.Setup();
    }

    void SetActiveExpandMenu(bool _active)
    {
        expandMenuPanel.SetActive(_active);
        showButton.gameObject.SetActive(!_active);
    }
}
