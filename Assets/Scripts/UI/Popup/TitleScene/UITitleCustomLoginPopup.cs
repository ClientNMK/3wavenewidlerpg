using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BackEnd;

// 개발 빌드 전용 : 입력한 ID 로 로그인 (없으면 가입)
public class UITitleCustomLoginPopup : UIPopup
{
    const string DevPassword = "123";

    [SerializeField] TMP_InputField idInputField = null;
    [SerializeField] Button loginButton = null;

    public Action<BackendReturnObject> OnLoginComplete = null;

    public override void Init()
    {
        base.Init();
        loginButton.onClick.AddListener(OnClickLoginButton);
    }

    public override void Setup()
    {
        base.Setup();
        idInputField.text = string.Empty;
    }

    void OnClickLoginButton()
    {
        if (string.IsNullOrEmpty(idInputField.text))
            return;

        GameManager.Instance.UISystemScene.ShowSmallLoadingPanel();
        BackendManager.Instance.BackendLogin.CustomLogin(idInputField.text, DevPassword, callback =>
        {
            GameManager.Instance.UISystemScene.CloseSmallLoadingPanel();
            if (!callback.IsSuccess())
            {
                Debug.Log(callback);
                return;
            }

            PopupManager.Instance.ClosePopup(this);
            Action<BackendReturnObject> action = OnLoginComplete;
            OnLoginComplete = null;
            action?.Invoke(callback);
        });
    }
}
