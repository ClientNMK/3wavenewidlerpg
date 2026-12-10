using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 길드원 1줄 : 스테이지 랭킹 테두리 아바타(채팅과 같은 구간), 닉네임·레벨, 직위, 전투력, 주간 기여, 마지막 접속, 관리 버튼(관리자만, 나와 길드장 제외)
public class UIInGameGuildMemberItem : MonoBehaviour
{
    [SerializeField] Image frameImage = null;
    [SerializeField] Sprite[] frameSprites = null;
    [SerializeField] Image avatarImage = null;
    // 전직 단계별
    [SerializeField] Sprite[] avatarSprites = null;
    [SerializeField] TMP_Text rankText = null;
    [SerializeField] TMP_Text nameText = null;
    // 길드장, 부길드장
    [SerializeField] GameObject[] roleObjects = null;
    [SerializeField] TMP_Text powerText = null;
    [SerializeField] TMP_Text contributionText = null;
    [SerializeField] TMP_Text seenText = null;
    [SerializeField] Button manageButton = null;

    public Button ManageButton => manageButton;
    public GuildMember Member { get; private set; }

    public void Setup(GuildMember _member, bool _canManage)
    {
        Member = _member;
        GuildMemberData data = _member.Data ?? new GuildMemberData();
        StringManager stringManager = StringManager.Instance;
        int tier = UIInGameChatItem.GetRankTier(data.Rank);
        frameImage.sprite = frameSprites[tier < 0 ? frameSprites.Length - 1 : tier];
        rankText.gameObject.SetActive(tier >= 0);
        rankText.color = tier < 3 ? UIInGameChatItem.TopRankTextColor : Color.white;
        rankText.text = stringManager.GetStringText("Msg_ChatRank", data.Rank);
        avatarImage.sprite = avatarSprites[Mathf.Min(data.JobTier, avatarSprites.Length - 1)];
        nameText.text = $"{_member.Nickname}  <size=72%><color=#BAA0FF>Lv.{data.Level}</color></size>";
        for (int i = 0; i < roleObjects.Length; i++)
            roleObjects[i].SetActive((int)_member.Position == i + 1);
        powerText.text = stringManager.GetStringText("Msg_GuildPower", ((BigDouble)data.Power).ToCurrencyString());
        contributionText.text = stringManager.GetStringText("Msg_GuildWeekly", BackendManager.Instance.BackendGuild.WeeklyExp(data).ToString("N0"));
        seenText.text = ToSeen(_member.LastLogin);
        manageButton.gameObject.SetActive(_canManage && _member.Position != GuildPosition.Master && _member.GamerInDate != UserManager.Instance.UserInfo.inDate);
    }

    // 마지막 접속 : N분 / N시간 / N일 전
    static string ToSeen(string _lastLogin)
    {
        if (!DateTime.TryParse(_lastLogin, out DateTime time))
            return string.Empty;
        TimeSpan span = DateTime.UtcNow - time.ToUniversalTime();
        StringManager stringManager = StringManager.Instance;
        return span.TotalHours < 1 ? stringManager.GetStringText("Msg_MinutesAgo", Math.Max(1, (int)span.TotalMinutes))
            : span.TotalDays < 1 ? stringManager.GetStringText("Msg_HoursAgo", (int)span.TotalHours) : stringManager.GetStringText("Msg_DaysAgo", (int)span.TotalDays);
    }
}
