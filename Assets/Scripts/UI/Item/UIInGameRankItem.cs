using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 랭킹 1줄 : 순위(1~3위는 메달), 직업 아바타, 닉네임, 값. 내 줄은 강조
public class UIInGameRankItem : MonoBehaviour
{
    [SerializeField] TMP_Text rankText = null;
    [SerializeField] Image medalImage = null;
    // 1, 2, 3위
    [SerializeField] Sprite[] medalSprites = null;
    [SerializeField] Image avatarImage = null;
    // 전직 단계별
    [SerializeField] Sprite[] avatarSprites = null;
    [SerializeField] TMP_Text nicknameText = null;
    [SerializeField] TMP_Text valueText = null;
    [SerializeField] GameObject mineObject = null;

    public void Setup(RankEntry _entry, RankType _rankType)
    {
        bool isMedal = _entry.Rank <= medalSprites.Length;
        medalImage.gameObject.SetActive(isMedal);
        if (isMedal)
            medalImage.sprite = medalSprites[_entry.Rank - 1];
        rankText.text = isMedal ? string.Empty : _entry.Rank.ToString();
        avatarImage.sprite = avatarSprites[_entry.JobTier];
        nicknameText.text = _entry.Nickname;
        valueText.text = ToValueString(_rankType, _entry.Score);
        mineObject.SetActive(_entry.IsMine);
    }

    // 아직 순위에 없음 (내 줄)
    public void SetupNone()
    {
        medalImage.gameObject.SetActive(false);
        rankText.text = "-";
        avatarImage.sprite = avatarSprites[UserManager.Instance.UserProfileData.JobTier];
        nicknameText.text = UserManager.Instance.UserInfo.nickname;
        valueText.text = StringManager.Instance.GetStringText("Msg_RankNone");
    }

    // 스테이지 : 월드-스테이지, 전투력 : 로그 점수를 복원한 숫자, PVP : 점수
    public static string ToValueString(RankType _rankType, double _score)
    {
        if (_rankType == RankType.CombatPower)
            return GameUtils.GameUtils.RestoreBigDoubleRankScore(_score).ToCurrencyString();
        if (_rankType == RankType.Pvp)
            return StringManager.Instance.GetStringText("Msg_PvpScorePoint", _score.ToString("N0"));
        StageData stageData = DataManager.Instance.StageData.GetData((int)_score);
        return $"{stageData.World_Id}-{stageData.Stage_Number}";
    }
}
