using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Spine.Unity;

public class UICharacterCreatePopup : UIPopup
{
    [SerializeField] TMP_InputField nicknameInputField = null;
    [SerializeField] Button createButton = null;
    // 닉네임 오류는 입력칸 아래에 표시 (입력을 바꾸면 지움)
    [SerializeField] TMP_Text errorText = null;
    [SerializeField] SkeletonGraphic characterSpine = null;

    public Action OnCreated = null;

    public override void Init()
    {
        base.Init();
        createButton.onClick.AddListener(OnClickCreateButton);
        nicknameInputField.onValueChanged.AddListener(_ => errorText.text = string.Empty);
        characterSpine.Initialize(false);
        MainCharacter.SetDefaultSkin(characterSpine.Skeleton);
    }

    public override void Setup()
    {
        base.Setup();
        nicknameInputField.text = string.Empty;
        errorText.text = string.Empty;
    }

    void OnClickCreateButton()
    {
        if (string.IsNullOrWhiteSpace(nicknameInputField.text))
            return;

        GameManager.Instance.UISystemScene.ShowSmallLoadingPanel();
        BackendManager.Instance.BackendLogin.CreateCharacter(nicknameInputField.text, callback =>
        {
            GameManager.Instance.UISystemScene.CloseSmallLoadingPanel();
            if (!callback.IsSuccess())
            {
                // 409 : 닉네임 중복. 그 외는 사용할 수 없는 닉네임으로 안내
                string msgKey = callback.GetStatusCode() == "409" ? "Msg_DuplicateNickname" : "Msg_NotCorrectNickname";
                errorText.text = StringManager.Instance.GetStringText(msgKey);
                return;
            }

            PopupManager.Instance.ClosePopup(this);
            Action action = OnCreated;
            OnCreated = null;
            action?.Invoke();
        });
    }
}
