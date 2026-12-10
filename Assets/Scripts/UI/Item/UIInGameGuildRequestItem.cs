using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 가입 신청 1줄 : 닉네임, 승인, 거절
public class UIInGameGuildRequestItem : MonoBehaviour
{
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] Button approveButton = null;
    [SerializeField] Button rejectButton = null;

    public Button ApproveButton => approveButton;
    public Button RejectButton => rejectButton;
    public string GamerInDate { get; private set; }

    public void Setup(string _gamerInDate, string _nickname)
    {
        GamerInDate = _gamerInDate;
        nameText.text = _nickname;
    }
}
