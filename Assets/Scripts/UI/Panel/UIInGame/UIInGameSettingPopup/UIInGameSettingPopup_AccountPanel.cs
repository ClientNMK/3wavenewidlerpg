using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 계정 : 닉네임 변경, UID 복사, 버전, 약관 링크, 캐릭터 선택(저장 후 타이틀의 선택 화면), 로그아웃·계정 삭제(확인 후 종료). 연동·쿠폰·구매 복원·문의·커뮤니티는 준비 중 안내
public class UIInGameSettingPopup_AccountPanel : UIPanel
{
    [SerializeField] TMP_Text nicknameText = null;
    [SerializeField] TMP_Text uidText = null;
    [SerializeField] TMP_Text versionText = null;
    [SerializeField] Button changeButton = null;
    [SerializeField] Button copyButton = null;
    [SerializeField] Button termsButton = null;
    [SerializeField] Button privacyButton = null;
    [SerializeField] Button characterSelectButton = null;
    [SerializeField] Button logoutButton = null;
    [SerializeField] Button deleteButton = null;
    [SerializeField] Button[] comingSoonButtons = null;

    public override void Init()
    {
        base.Init();
        changeButton.onClick.AddListener(() => PopupManager.Instance.ShowPopup<UIInGameNicknameChangePopup>());
        copyButton.onClick.AddListener(() =>
        {
            GUIUtility.systemCopyBuffer = UserManager.Instance.UserInfo.gamerId;
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_Copied"));
        });
        termsButton.onClick.AddListener(() => Application.OpenURL(UITitleLoginPopup.TermsUrl));
        privacyButton.onClick.AddListener(() => Application.OpenURL(UITitleLoginPopup.PrivacyUrl));
        characterSelectButton.onClick.AddListener(OnClickCharacterSelectButton);
        logoutButton.onClick.AddListener(OnClickLogoutButton);
        deleteButton.onClick.AddListener(OnClickDeleteButton);
        foreach (Button button in comingSoonButtons)
            button.onClick.AddListener(() => GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_ComingSoon")));
        UserManager.Instance.UserInfo.OnChangeNickname += () => nicknameText.text = UserManager.Instance.UserInfo.nickname;
    }

    public override void Setup()
    {
        base.Setup();
        UserInfo userInfo = UserManager.Instance.UserInfo;
        nicknameText.text = userInfo.nickname;
        uidText.text = $"UID  {userInfo.gamerId}";
        versionText.text = $"ver {Application.version} ({(GameManager.Instance.IsDevelopBuild ? "dev" : "live")})";
    }

    // 저장 후 로그인 유지한 채 캐릭터 선택 화면으로 (보스 도전·컨텐츠 중에는 안내)
    void OnClickCharacterSelectButton()
    {
        if (InGameManager.Instance.CurInGameType != InGameType.Stage_Normal)
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_CannotInContent"));
            return;
        }
        PopupManager.Instance.ShowPopup<UIConfirmPopup>()
            .Setup(null, StringManager.Instance.GetStringText("Msg_CharacterSelectConfirm"))
            .SetCancel(null)
            .SetConfirm(null, () =>
            {
                GameManager.Instance.UISystemScene.ShowSmallLoadingPanel();
                UserManager.Instance.SaveUserDatasImmediately(isSuccess =>
                {
                    GameManager.Instance.UISystemScene.CloseSmallLoadingPanel();
                    if (!isSuccess)
                    {
                        GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_SaveFailed"));
                        return;
                    }
                    TitleManager.IsReturnToSelect = true;
                    LoadingManager.LoadScene("TitleScene");
                });
            });
    }

    // 저장 후 로그아웃하고 종료 (다음 실행 때 로그인 화면)
    void OnClickLogoutButton()
    {
        PopupManager.Instance.ShowPopup<UIConfirmPopup>()
            .Setup(null, StringManager.Instance.GetStringText("Msg_LogoutConfirm"))
            .SetCancel(null)
            .SetConfirm(null, () =>
            {
                GameManager.Instance.UISystemScene.ShowSmallLoadingPanel();
                UserManager.Instance.SaveUserDatasImmediately(isSuccess =>
                {
                    if (!isSuccess)
                    {
                        GameManager.Instance.UISystemScene.CloseSmallLoadingPanel();
                        GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_LogoutFailed"));
                        return;
                    }
                    BackendManager.Instance.BackendLogin.Logout(callback => HandleAccountExit(callback.IsSuccess(), "Msg_LogoutFailed"));
                });
            });
    }

    void OnClickDeleteButton()
    {
        PopupManager.Instance.ShowPopup<UIConfirmPopup>()
            .Setup(StringManager.Instance.GetStringText("Name_DeleteAccount"), StringManager.Instance.GetStringText("Msg_DeleteAccountConfirm"))
            .SetCancel(null)
            .SetConfirm(StringManager.Instance.GetStringText("Name_Delete"), () =>
            {
                GameManager.Instance.UISystemScene.ShowSmallLoadingPanel();
                BackendManager.Instance.BackendLogin.WithdrawAccount(callback => HandleAccountExit(callback.IsSuccess(), "Msg_DeleteAccountFailed"));
            });
    }

    void HandleAccountExit(bool _isSuccess, string _failKey)
    {
        GameManager.Instance.UISystemScene.CloseSmallLoadingPanel();
        if (_isSuccess)
            GameManager.Instance.QuitApplication();
        else
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText(_failKey));
    }
}
