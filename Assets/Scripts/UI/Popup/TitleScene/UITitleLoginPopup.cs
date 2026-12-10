using System;
using UnityEngine;
using UnityEngine.UI;
using BackEnd;

public class UITitleLoginPopup : UIPopup
{
    const string privacyUrl_KR = "https://sites.google.com/view/3wavestudio-personal";
    const string serviceUrl_KR = "https://sites.google.com/view/3wavestudio-service";
    const string privacyUrl_US = "https://sites.google.com/view/3wavestudio-personal-us";
    const string serviceUrl_US = "https://sites.google.com/view/3wavestudio-service-us";

    [SerializeField] Button guestLoginButton = null;
    [SerializeField] UICheckBoxButton privacyButton = null;
    [SerializeField] UICheckBoxButton termsButton = null;
    [SerializeField] Button privacyLinkButton = null;
    [SerializeField] Button termsLinkButton = null;

    public Action<BackendReturnObject> OnLoginComplete = null;

    static bool IsKorean => StringManager.Instance.GetLanguageType() == SystemLanguage.Korean;
    public static string PrivacyUrl => IsKorean ? privacyUrl_KR : privacyUrl_US;
    public static string TermsUrl => IsKorean ? serviceUrl_KR : serviceUrl_US;

    public override void Init()
    {
        base.Init();
        guestLoginButton.onClick.AddListener(OnClickGuestLoginButton);
        privacyButton.Button.onClick.AddListener(() => privacyButton.SetActiveCheckImage(!privacyButton.IsActivate));
        termsButton.Button.onClick.AddListener(() => termsButton.SetActiveCheckImage(!termsButton.IsActivate));
        privacyLinkButton.onClick.AddListener(() => Application.OpenURL(PrivacyUrl));
        termsLinkButton.onClick.AddListener(() => Application.OpenURL(TermsUrl));
    }

    public override void Setup()
    {
        base.Setup();
        privacyButton.SetActiveCheckImage(true);
        termsButton.SetActiveCheckImage(true);
    }

    // 로그인 전에는 닫지 않음
    public override void OnClickBackButton() { }

    void OnClickGuestLoginButton()
    {
        if (!privacyButton.IsActivate || !termsButton.IsActivate)
        {
            PopupManager.Instance.ShowPopup<UIConfirmPopup>()
                .Setup(null, StringManager.Instance.GetStringText("Msg_CheckRequiredAgreement"))
                .SetConfirm(null);
            return;
        }

        // 개발 빌드 : ID 입력 로그인 (테스트 계정 전환용)
        if (Debug.isDebugBuild)
        {
            PopupManager.Instance.ShowPopup<UITitleCustomLoginPopup>().OnLoginComplete = HandleLoginComplete;
            return;
        }

        PopupManager.Instance.ShowPopup<UIConfirmPopup>()
            .Setup(null, StringManager.Instance.GetStringText("Msg_GuestLogin_Confirm"))
            .SetConfirm(null, () =>
            {
                GameManager.Instance.UISystemScene.ShowSmallLoadingPanel();
                BackendManager.Instance.BackendLogin.GuestLogin(HandleLoginComplete);
            })
            .SetCancel(null);
    }

    void HandleLoginComplete(BackendReturnObject _bro)
    {
        GameManager.Instance.UISystemScene.CloseSmallLoadingPanel();
        PopupManager.Instance.ClosePopup(this);
        Action<BackendReturnObject> action = OnLoginComplete;
        OnLoginComplete = null;
        action?.Invoke(_bro);
    }
}
