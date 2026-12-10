using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 채팅 1줄 : 공지·소환 알림(금색 띠) / 다른 사람(스테이지 랭킹 테두리 아바타·순위, Lv·닉네임·직업, 말풍선 또는 레이드 방 링크 카드, 시간) / 나(오른쪽 금색 말풍선).
// 말풍선은 글에 맞춰 크기를 정하고 줄 높이도 그에 맞춤
public class UIInGameChatItem : MonoBehaviour
{
    // 랭킹 구간의 끝 순위 (frameSprites 순서). 넘으면 마지막 스프라이트(기본 테두리), 순위 표시 없음
    static readonly int[] RankLasts = { 1, 2, 3, 5, 10, 30, 50, 100, 200, 300 };
    const float MaxTextWidth = 620f;
    const float BubblePadX = 40f;
    const float BubblePadY = 26f;
    const float NoticeHeight = 76f;
    // 다른 사람 줄 : 말풍선 위쪽 위치, 아바타 영역 높이
    const float BubbleTop = 54f;
    const float AvatarHeight = 132f;
    // 레이드 방 링크 카드 높이 (시안 Raid_ChatLink)
    const float RaidCardHeight = 120f;
    // 1~3위 순위 패는 밝은 금속색이라 어두운 글씨
    public static readonly Color TopRankTextColor = new(0.03f, 0.02f, 0.05f);

    [SerializeField] GameObject noticeObject = null;
    [SerializeField] Image noticeIconImage = null;
    [SerializeField] TMP_Text noticeText = null;
    [SerializeField] GameObject otherObject = null;
    [SerializeField] Button profileButton = null;
    [SerializeField] Image frameImage = null;
    [SerializeField] Sprite[] frameSprites = null;
    [SerializeField] Image avatarImage = null;
    // 전직 단계별
    [SerializeField] Sprite[] avatarSprites = null;
    [SerializeField] TMP_Text rankText = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] RectTransform bubbleRect = null;
    [SerializeField] TMP_Text bubbleText = null;
    [SerializeField] TMP_Text timeText = null;
    [SerializeField] RectTransform raidCardRect = null;
    [SerializeField] TMP_Text raidTitleText = null;
    [SerializeField] Button raidJoinButton = null;
    [SerializeField] GameObject mineObject = null;
    [SerializeField] RectTransform mineBubbleRect = null;
    [SerializeField] TMP_Text mineText = null;
    [SerializeField] TMP_Text mineTimeText = null;

    public Button ProfileButton => profileButton;

    void Awake()
    {
        raidJoinButton.onClick.AddListener(OnClickRaidJoin);
    }
    public ChatMessage Message { get; private set; }

    public void Setup(ChatMessage _message)
    {
        Message = _message;
        bool isNotice = _message.Kind == ChatKind.Notice || _message.Kind == ChatKind.Summon;
        noticeObject.SetActive(isNotice);
        otherObject.SetActive(!isNotice && !_message.IsMine);
        mineObject.SetActive(!isNotice && _message.IsMine);

        float height;
        if (isNotice)
        {
            noticeIconImage.gameObject.SetActive(_message.Kind == ChatKind.Summon);
            if (_message.Kind == ChatKind.Summon)
                noticeIconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, DataManager.Instance.EquipmentData.GetData(int.Parse(_message.Text)).Icon);
            noticeText.text = GetNoticeText(_message);
            height = NoticeHeight;
        }
        else if (_message.IsMine)
        {
            string text = _message.Kind == ChatKind.Whisper ? $"<color=#FF9EC8>[{_message.WhisperTo}]</color> {_message.Text}"
                : _message.Kind == ChatKind.RaidHelp ? GetRaidHelpTitle(_message) : _message.Text;
            Vector2 size = FitBubble(mineBubbleRect, mineText, text);
            mineTimeText.text = ToTime(_message.Time);
            ((RectTransform)mineTimeText.transform).anchoredPosition = new Vector2(-size.x - 10f, -size.y);
            height = size.y + 22f;
        }
        else
        {
            int tier = GetRankTier(_message.Rank);
            frameImage.sprite = frameSprites[tier < 0 ? RankLasts.Length : tier];
            rankText.gameObject.SetActive(tier >= 0);
            rankText.color = tier < 3 ? TopRankTextColor : Color.white;
            rankText.text = StringManager.Instance.GetStringText("Msg_ChatRank", _message.Rank);
            avatarImage.sprite = avatarSprites[Mathf.Min(_message.JobTier, avatarSprites.Length - 1)];
            StringManager stringManager = StringManager.Instance;
            string sub = _message.Kind == ChatKind.Whisper ? $"<color=#FF9EC8>{stringManager.GetStringText("Name_Whisper")}</color>"
                : stringManager.GetStringText(DataManager.Instance.JobData.GetData(_message.JobTier).TextCode_Name);
            nameText.text = $"Lv.{_message.Level} {_message.Nickname}  <size=78%><color=#C4BECE>{sub}</color></size>";
            bool isRaid = _message.Kind == ChatKind.RaidHelp;
            bubbleRect.gameObject.SetActive(!isRaid);
            raidCardRect.gameObject.SetActive(isRaid);
            Vector2 size;
            if (isRaid)
            {
                raidTitleText.text = GetRaidHelpTitle(_message);
                size = new Vector2(raidCardRect.sizeDelta.x, RaidCardHeight);
            }
            else
                size = FitBubble(bubbleRect, bubbleText, _message.Text);
            timeText.text = ToTime(_message.Time);
            ((RectTransform)timeText.transform).anchoredPosition = new Vector2(bubbleRect.anchoredPosition.x + size.x + 10f, -BubbleTop - size.y);
            height = Mathf.Max(AvatarHeight, BubbleTop + size.y + 14f);
        }

        RectTransform rt = (RectTransform)transform;
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
    }

    // 레이드 방 링크 "방 번호,단계" -> "디펜스 레이드  N단계" (빠른 메뉴 말풍선도 사용)
    public static string GetRaidHelpTitle(ChatMessage _message) => StringManager.Instance.GetStringText("Msg_RaidHelpTitle", _message.Text.Split(',')[1]);

    // 그 방으로 (월드 접속 → 방 목록 → 참여, 가득 찼거나 시작한 방은 서버 답으로 안내)
    void OnClickRaidJoin()
    {
        if (RaidManager.CanEnterStep(int.Parse(Message.Text.Split(',')[1])))
            RaidManager.Instance.JoinHelpRoom(ulong.Parse(Message.Text.Split(',')[0]));
    }

    // 랭킹 구간 (RankLasts 순서, 없거나 넘으면 -1 : 기본 테두리)
    public static int GetRankTier(int _rank) => Array.FindIndex(RankLasts, x => _rank > 0 && _rank <= x);

    // 공지는 그대로, 소환 알림은 "[소환] 닉네임님이 등급 장비 「이름」을 획득했습니다!" (빠른 메뉴 말풍선도 사용)
    public static string GetNoticeText(ChatMessage _message)
    {
        if (_message.Kind == ChatKind.Notice)
            return _message.Text;

        StringManager stringManager = StringManager.Instance;
        EquipmentData data = DataManager.Instance.EquipmentData.GetData(int.Parse(_message.Text));
        return stringManager.GetStringText("Msg_ChatSummon", _message.Nickname, stringManager.GetStringText($"Name_EquipGrade_{data.Grade}"), stringManager.GetStringText(data.TextCode_Name));
    }

    // 한 줄 최대 MaxTextWidth 에서 줄바꿈, 말풍선 크기 = 글 + 여백
    static Vector2 FitBubble(RectTransform _bubble, TMP_Text _text, string _s)
    {
        _text.text = _s;
        Vector2 size = _text.GetPreferredValues(_s, MaxTextWidth, 0f);
        size = new Vector2(Mathf.Min(size.x, MaxTextWidth) + BubblePadX, size.y + BubblePadY);
        _bubble.sizeDelta = size;
        return size;
    }

    static string ToTime(string _time) => DateTime.TryParse(_time, out DateTime time) ? time.ToLocalTime().ToString("HH:mm") : string.Empty;
}
