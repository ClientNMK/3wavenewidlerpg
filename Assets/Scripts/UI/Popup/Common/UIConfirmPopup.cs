using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIConfirmPopup : UIPopup
{
    [SerializeField] TMP_Text titleText = null;
    [SerializeField] TMP_Text descText = null;
    [SerializeField] Button cancelButton = null;
    [SerializeField] Button confirmButton = null;
    [SerializeField] TMP_Text cancelButtonText = null;
    [SerializeField] TMP_Text confirmButtonText = null;

    Action OnCancel = null;
    Action OnConfirm = null;

    public override void Init()
    {
        base.Init();
        cancelButton.onClick.AddListener(OnClickCancelButton);
        confirmButton.onClick.AddListener(OnClickConfirmButton);
    }

    public UIConfirmPopup Setup(string _title, string _desc)
    {
        base.Setup();
        titleText.text = string.IsNullOrEmpty(_title) ? "알림" : _title;
        descText.text = _desc;

        cancelButton.gameObject.SetActive(false);
        confirmButton.gameObject.SetActive(false);
        return this;
    }
    public UIConfirmPopup SetCancel(string _text, Action _onCancel = null)
    {
        cancelButtonText.text = string.IsNullOrEmpty(_text) ? "취소" : _text;
        OnCancel = _onCancel;
        cancelButton.gameObject.SetActive(true);
        return this;
    }
    public UIConfirmPopup SetConfirm(string _text, Action _onConfirm = null)
    {
        confirmButtonText.text = string.IsNullOrEmpty(_text) ? "확인" : _text;
        OnConfirm = _onConfirm;
        confirmButton.gameObject.SetActive(true);
        return this;
    }

    // 뒤로가기 = 취소 (바깥 터치로는 닫지 않음 : touchPanel 없음)
    public override void OnClickBackButton() => OnClickCancelButton();

    void OnClickCancelButton()
    {
        Action action = OnCancel;
        OnCancel = null;
        PopupManager.Instance.ClosePopup(this);
        action?.Invoke();
    }
    void OnClickConfirmButton()
    {
        Action action = OnConfirm;
        OnConfirm = null;
        PopupManager.Instance.ClosePopup(this);
        action?.Invoke();
    }
}
