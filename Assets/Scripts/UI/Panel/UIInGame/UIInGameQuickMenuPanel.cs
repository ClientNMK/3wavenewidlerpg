using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 왼쪽 빠른 메뉴 (미션, 패스, 채팅, 길드). 받을 보상이 있으면 레드닷, 채팅은 안 읽은 수와 새 글 말풍선(잠깐)
public class UIInGameQuickMenuPanel : UIPanel
{
    [SerializeField] Button missionButton = null;
    [SerializeField] UIRedDot missionRedDot = null;
    [SerializeField] Button passButton = null;
    [SerializeField] UIRedDot passRedDot = null;
    [SerializeField] Button chatButton = null;
    [SerializeField] GameObject unreadObject = null;
    [SerializeField] TMP_Text unreadText = null;
    [SerializeField] GameObject bubbleObject = null;
    [SerializeField] TMP_Text bubbleText = null;
    [SerializeField] Button guildButton = null;

    const float BubbleTime = 3f;
    int unreadCount = 0;

    public override void Init()
    {
        base.Init();
        missionButton.onClick.AddListener(() => PopupManager.Instance.ShowPopup<UIInGameMissionPopup>());
        passButton.onClick.AddListener(() => PopupManager.Instance.ShowPopup<UIInGamePassPopup>());
        chatButton.onClick.AddListener(() =>
        {
            SetUnread(0);
            HideBubble();
            PopupManager.Instance.ShowPopup<UIInGameChatPopup>();
        });
        guildButton.onClick.AddListener(() => PopupManager.Instance.ShowPopup<UIInGameGuildPopup>());
        InGameMissionManager.Instance.OnChangeMission += RefreshRedDot;
        BackendManager.Instance.BackendChat.OnMessage += HandleChatMessage;
    }

    public override void Setup()
    {
        base.Setup();
        RefreshRedDot();
        SetUnread(0);
        HideBubble();
    }

    void RefreshRedDot()
    {
        missionRedDot.SetActiveRedDot(InGameMissionManager.Instance.HasClaimableMission());
        passRedDot.SetActiveRedDot(InGameMissionManager.Instance.HasClaimablePass());
    }

    // 채팅 창이 닫혀 있을 때 다른 사람 글이면
    void HandleChatMessage(ChatMessage _message)
    {
        if (_message.IsMine || PopupManager.Instance.GetOpenedPopup<UIInGameChatPopup>() != null)
            return;

        SetUnread(unreadCount + 1);
        bool isNotice = _message.Kind == ChatKind.Notice || _message.Kind == ChatKind.Summon;
        string text = _message.Kind == ChatKind.RaidHelp ? UIInGameChatItem.GetRaidHelpTitle(_message) : _message.Text;
        bubbleText.text = isNotice ? UIInGameChatItem.GetNoticeText(_message) : $"{_message.Nickname} : {text}";
        bubbleObject.SetActive(true);
        CancelInvoke(nameof(HideBubble));
        Invoke(nameof(HideBubble), BubbleTime);
    }

    void SetUnread(int _count)
    {
        unreadCount = _count;
        unreadObject.SetActive(_count > 0);
        unreadText.text = _count > 99 ? "99+" : _count.ToString();
    }

    void HideBubble() => bubbleObject.SetActive(false);

    void OnDestroy()
    {
        if (!BackendManager.IsDestroyed)
            BackendManager.Instance.BackendChat.OnMessage -= HandleChatMessage;
    }
}
