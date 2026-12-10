using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 채팅 : 전체 / 길드(준비 중) / 시스템 탭, 아래로 쌓이는 목록(위로 올려 보는 중이면 '새 메시지 N'), 닉네임 메뉴(프로필·귓속말·차단·신고),
// 입력(채널 또는 귓속말 대상, 50자, 도배 방지). 보내기는 버튼으로만 (한글 조합 중 Enter 로 보내지지 않게)
public class UIInGameChatPopup : UIPopup
{
    const float SendInterval = 3f;
    const int GuildTab = 1;
    const int SystemTab = 2;

    [SerializeField] Button closeButton = null;
    // 전체, 길드, 시스템
    [SerializeField] Button[] tabButtons = null;
    [SerializeField] GameObject[] tabOnObjects = null;
    [SerializeField] ScrollRect scrollRect = null;
    [SerializeField] UIInGameChatItem itemOrigin = null;
    [SerializeField] Button newMessageButton = null;
    [SerializeField] TMP_Text newMessageText = null;
    // 닉네임 메뉴 : 뒤를 누르면 닫힘
    [SerializeField] Button menuCloseButton = null;
    [SerializeField] RectTransform menuRect = null;
    [SerializeField] Button profileMenuButton = null;
    [SerializeField] Button whisperMenuButton = null;
    [SerializeField] Button blockMenuButton = null;
    [SerializeField] Button reportMenuButton = null;
    // 누르면 귓속말 취소
    [SerializeField] Button channelButton = null;
    [SerializeField] TMP_Text channelText = null;
    [SerializeField] TMP_InputField inputField = null;
    [SerializeField] Button sendButton = null;

    List<UIInGameChatItem> items = new();
    int tab = 0;
    int newCount = 0;
    float lastSendTime = -SendInterval;
    string whisperTo = null;
    ChatMessage menuMessage = null;

    BackendChat Chat => BackendManager.Instance.BackendChat;

    public override void Init()
    {
        base.Init();
        closeButton.onClick.AddListener(OnClickBackButton);
        for (int i = 0; i < tabButtons.Length; i++)
        {
            int idx = i;
            tabButtons[i].onClick.AddListener(() =>
            {
                if (idx == GuildTab)
                {
                    Toast("Msg_ComingSoon");
                    return;
                }
                tab = idx;
                Refresh();
            });
        }
        AddItem(itemOrigin);
        newMessageButton.onClick.AddListener(Refresh);
        menuCloseButton.onClick.AddListener(CloseMenu);
        profileMenuButton.onClick.AddListener(() =>
        {
            CloseMenu();
            Toast("Msg_ComingSoon");
        });
        whisperMenuButton.onClick.AddListener(() =>
        {
            SetWhisper(menuMessage.Nickname);
            CloseMenu();
            inputField.ActivateInputField();
        });
        blockMenuButton.onClick.AddListener(() =>
        {
            Chat.Block(menuMessage.Nickname);
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_ChatBlocked", menuMessage.Nickname));
            CloseMenu();
        });
        reportMenuButton.onClick.AddListener(() =>
        {
            Chat.Report(menuMessage);
            CloseMenu();
        });
        channelButton.onClick.AddListener(() => SetWhisper(null));
        sendButton.onClick.AddListener(OnClickSendButton);
        ((TMP_Text)inputField.placeholder).text = StringManager.Instance.GetStringText("Msg_ChatInput");
        Chat.OnMessage += HandleMessage;
        Chat.OnChangeMessages += HandleChangeMessages;
    }

    public override void Setup()
    {
        base.Setup();
        tab = 0;
        SetWhisper(null);
        CloseMenu();
        Refresh();
        Chat.Setup();
    }

    void AddItem(UIInGameChatItem _item)
    {
        _item.ProfileButton.onClick.AddListener(() => OpenMenu(_item));
        items.Add(_item);
    }

    // 탭에 맞는 글로 다시 채우고 맨 아래로
    void Refresh()
    {
        for (int i = 0; i < tabOnObjects.Length; i++)
            tabOnObjects[i].SetActive(i == tab);

        int count = 0;
        foreach (ChatMessage message in Chat.Messages)
        {
            if (!IsVisible(message))
                continue;
            if (count == items.Count)
                AddItem(Instantiate(itemOrigin, itemOrigin.transform.parent));
            items[count].gameObject.SetActive(true);
            items[count++].Setup(message);
        }
        for (int i = count; i < items.Count; i++)
            items[i].gameObject.SetActive(false);

        newCount = 0;
        newMessageButton.gameObject.SetActive(false);
        LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRect.content);
        scrollRect.verticalNormalizedPosition = 0f;
    }

    bool IsVisible(ChatMessage _message) => tab != SystemTab || _message.Kind == ChatKind.Notice || _message.Kind == ChatKind.Summon;

    // 맨 아래를 보고 있으면 바로 붙이고, 위로 올려 보는 중이면 '새 메시지 N'
    void HandleMessage(ChatMessage _message)
    {
        if (!gameObject.activeInHierarchy || !IsVisible(_message))
            return;

        bool isBottom = scrollRect.verticalNormalizedPosition <= 0.01f || scrollRect.content.rect.height <= scrollRect.viewport.rect.height;
        if (isBottom || _message.IsMine)
        {
            Refresh();
            return;
        }
        newCount++;
        newMessageButton.gameObject.SetActive(true);
        newMessageText.text = StringManager.Instance.GetStringText("Msg_ChatNew", newCount);
    }

    void HandleChangeMessages()
    {
        if (gameObject.activeInHierarchy)
            Refresh();
    }

    // 다른 사람 아바타를 누르면 그 오른쪽 아래에
    void OpenMenu(UIInGameChatItem _item)
    {
        menuMessage = _item.Message;
        menuCloseButton.gameObject.SetActive(true);
        menuRect.position = _item.ProfileButton.transform.position;
        menuRect.anchoredPosition += new Vector2(50f, -20f);
    }

    void CloseMenu() => menuCloseButton.gameObject.SetActive(false);

    void SetWhisper(string _nickname)
    {
        whisperTo = _nickname;
        StringManager stringManager = StringManager.Instance;
        channelText.text = _nickname == null ? stringManager.GetStringText("Name_ChatAll") : stringManager.GetStringText("Msg_ChatWhisperTo", _nickname);
    }

    void OnClickSendButton()
    {
        string text = inputField.text.Trim();
        if (text.Length == 0)
            return;
        if (!Chat.IsConnected)
        {
            Toast("Msg_ChatConnecting");
            return;
        }
        if (Time.unscaledTime - lastSendTime < SendInterval)
        {
            Toast("Msg_ChatCooldown");
            return;
        }

        lastSendTime = Time.unscaledTime;
        Chat.Send(text, whisperTo);
        inputField.text = string.Empty;
    }

    static void Toast(string _key) => GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText(_key));

    void OnDestroy()
    {
        if (BackendManager.IsDestroyed)
            return;
        Chat.OnMessage -= HandleMessage;
        Chat.OnChangeMessages -= HandleChangeMessages;
    }
}
