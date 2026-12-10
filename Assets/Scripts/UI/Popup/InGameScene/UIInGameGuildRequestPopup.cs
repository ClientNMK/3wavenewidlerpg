using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 가입 신청 (길드장·부길드장) : 신청자마다 승인 / 거절. 자리가 없으면 승인 불가
public class UIInGameGuildRequestPopup : UIPopup
{
    [SerializeField] Button closeButton = null;
    [SerializeField] UIInGameGuildRequestItem itemOrigin = null;
    [SerializeField] TMP_Text emptyText = null;

    List<UIInGameGuildRequestItem> items = new();

    BackendGuild Guild => BackendManager.Instance.BackendGuild;

    public override void Init()
    {
        base.Init();
        closeButton.onClick.AddListener(OnClickBackButton);
        AddItem(itemOrigin);
    }

    public override void Setup()
    {
        base.Setup();
        Refresh();
    }

    void AddItem(UIInGameGuildRequestItem _item)
    {
        _item.ApproveButton.onClick.AddListener(() =>
        {
            if (Guild.MyGuild.MemberCount >= DataManager.Instance.SystemData.Guild_Max_Member)
            {
                GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_GuildFull"));
                return;
            }
            Guild.Approve(_item.GamerInDate, Refresh);
        });
        _item.RejectButton.onClick.AddListener(() => Guild.Reject(_item.GamerInDate, Refresh));
        items.Add(_item);
    }

    void Refresh() => Guild.GetRequests(_requests =>
    {
        if (!gameObject.activeInHierarchy)
            return;
        while (items.Count < _requests.Count)
            AddItem(Instantiate(itemOrigin, itemOrigin.transform.parent));
        for (int i = 0; i < items.Count; i++)
        {
            items[i].gameObject.SetActive(i < _requests.Count);
            if (i < _requests.Count)
                items[i].Setup(_requests[i].inDate, _requests[i].nickname);
        }
        emptyText.gameObject.SetActive(_requests.Count == 0);
    });
}
