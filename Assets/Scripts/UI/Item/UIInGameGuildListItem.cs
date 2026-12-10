using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 가입 전 길드 1줄 : 문장, 이름·레벨, 인원·가입 방식, 공지, 가입(자유)/신청(승인) 버튼. 이미 신청했으면 신청 완료
public class UIInGameGuildListItem : MonoBehaviour
{
    [SerializeField] UIInGameGuildEmblem emblem = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] TMP_Text infoText = null;
    [SerializeField] TMP_Text noticeText = null;
    [SerializeField] Button joinButton = null;
    [SerializeField] TMP_Text joinText = null;
    [SerializeField] GameObject appliedObject = null;

    public Button JoinButton => joinButton;
    public GuildInfo Guild { get; private set; }

    public void Setup(GuildInfo _guild, bool _isApplied)
    {
        Guild = _guild;
        StringManager stringManager = StringManager.Instance;
        emblem.Setup(_guild.Flag, _guild.Symbol, _guild.Color);
        nameText.text = $"{_guild.Name}  <size=72%><color=#BAA0FF>Lv.{_guild.Level}</color></size>";
        infoText.text = stringManager.GetStringText("Msg_GuildListInfo", _guild.MemberCount, DataManager.Instance.SystemData.Guild_Max_Member,
            stringManager.GetStringText(_guild.IsAutoJoin ? "Name_GuildAutoJoin" : "Name_GuildApproveJoin"));
        noticeText.text = _guild.Notice;
        joinText.text = stringManager.GetStringText(_guild.IsAutoJoin ? "Name_GuildJoin" : "Name_GuildApply");
        joinButton.gameObject.SetActive(!_isApplied);
        appliedObject.SetActive(_isApplied);
    }
}
