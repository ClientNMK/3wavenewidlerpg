using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 레이드 파티원 1줄 : 전투 화면(시안 Raid_Battle — 아바타·이름·방장 왕관·나 표·피해 비율, 전투 불능은 해골 + 글자)과 결과(Raid_Result — 순위·MVP·피해 비율)
public class UIInGameRaidMemberItem : MonoBehaviour
{
    [SerializeField] Image avatarImage = null;
    // 전직 단계(JobTier) 순서
    [SerializeField] Sprite[] avatarSprites = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] GameObject leaderObject = null;
    [SerializeField] GameObject mineObject = null;
    [SerializeField] Image shareGaugeImage = null;
    [SerializeField] TMP_Text shareText = null;
    // 전투 화면에만 : 전투 불능 (해골, 글자, 아래 기여)
    [SerializeField] GameObject deadObject = null;
    [SerializeField] TMP_Text deadShareText = null;
    // 결과에만 : 순위, MVP
    [SerializeField] TMP_Text rankText = null;
    [SerializeField] GameObject mvpObject = null;

    // _share : 파티 피해 중 비율, _topShare : 1위 비율 (막대 기준)
    public void Setup(RaidMemberSnapshot _member, bool _isMine, bool _isAlive, float _share, float _topShare, int _rank)
    {
        avatarImage.gameObject.SetActive(_isAlive);
        avatarImage.sprite = avatarSprites[_member.profile.jobTier];
        nameText.text = _member.profile.nickname;
        leaderObject.SetActive(_member.isLeader);
        mineObject.SetActive(_isMine);
        shareGaugeImage.fillAmount = _topShare > 0f ? _share / _topShare : 0f;
        shareText.text = $"{Mathf.RoundToInt(_share * 100)}%";
        if (deadObject != null)
        {
            deadObject.SetActive(!_isAlive);
            shareGaugeImage.transform.parent.gameObject.SetActive(_isAlive);
            shareText.gameObject.SetActive(_isAlive);
            deadShareText.text = StringManager.Instance.GetStringText("Msg_RaidShare", Mathf.RoundToInt(_share * 100));
        }
        if (rankText != null)
        {
            rankText.text = _rank.ToString();
            mvpObject.SetActive(_rank == 1);
        }
    }
}
