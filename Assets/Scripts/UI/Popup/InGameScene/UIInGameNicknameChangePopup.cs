using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 닉네임 변경 : 오류는 입력칸 아래 (입력을 바꾸면 지움)
public class UIInGameNicknameChangePopup : UIPopup
{
    [SerializeField] TMP_InputField nicknameInputField = null;
    [SerializeField] TMP_Text errorText = null;
    [SerializeField] Button cancelButton = null;
    [SerializeField] Button confirmButton = null;

    public override void Init()
    {
        base.Init();
        cancelButton.onClick.AddListener(OnClickBackButton);
        confirmButton.onClick.AddListener(OnClickConfirmButton);
        nicknameInputField.onValueChanged.AddListener(_ => errorText.text = string.Empty);
    }

    public override void Setup()
    {
        base.Setup();
        nicknameInputField.text = string.Empty;
        errorText.text = string.Empty;
    }

    void OnClickConfirmButton()
    {
        string nickname = nicknameInputField.text;
        if (string.IsNullOrWhiteSpace(nickname))
            return;

        GameManager.Instance.UISystemScene.ShowSmallLoadingPanel();
        BackendManager.Instance.BackendLogin.UpdateNickname(nickname, callback =>
        {
            GameManager.Instance.UISystemScene.CloseSmallLoadingPanel();
            if (!callback.IsSuccess())
            {
                // 409 : 닉네임 중복. 그 외는 사용할 수 없는 닉네임으로 안내
                errorText.text = StringManager.Instance.GetStringText(callback.GetStatusCode() == "409" ? "Msg_DuplicateNickname" : "Msg_NotCorrectNickname");
                return;
            }

            UserInfo userInfo = UserManager.Instance.UserInfo;
            userInfo.nickname = nickname;
            userInfo.OnChangeNickname?.Invoke();
            PopupManager.Instance.ClosePopup(this);
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_NicknameChanged"));
        });
    }
}
