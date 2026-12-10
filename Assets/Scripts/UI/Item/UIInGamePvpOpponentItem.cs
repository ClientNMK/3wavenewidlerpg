using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 상대 1명 (시안 UI_PVP_Lobby) : 아바타·테두리(전직), 이름, 나와 비교(전투력), 전투력·점수, 승리 시 점수, 도전, 편성·스킬
public class UIInGamePvpOpponentItem : MonoBehaviour
{
    // 상대 전투력 / 내 전투력이 1 ± SimilarRate 밖이면 강함·약함
    const double SimilarRate = 0.1;
    static readonly Color StrongerColor = new(1f, 0.67f, 0.59f), WeakerColor = new(0.67f, 0.9f, 0.71f), SimilarColor = new(0.96f, 0.95f, 0.91f);

    [SerializeField] Image avatarImage = null;
    [SerializeField] Image frameImage = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] TMP_Text compareText = null;
    [SerializeField] TMP_Text infoText = null;
    [SerializeField] TMP_Text winScoreText = null;
    [SerializeField] Button challengeButton = null;
    [SerializeField] UIInGamePvpFormation formation = null;

    public Button ChallengeButton => challengeButton;

    public void Setup(PvpData _data, Sprite _avatar, Sprite _frame)
    {
        StringManager stringManager = StringManager.Instance;
        BackendPvp pvp = BackendManager.Instance.BackendPvp;
        avatarImage.sprite = _avatar;
        frameImage.sprite = _frame;
        nameText.text = _data.IsBot ? stringManager.GetStringText("Name_PvpBot") : _data.Nickname;
        double rate = _data.Power / pvp.MyData.Power;
        bool isStronger = rate > 1 + SimilarRate, isWeaker = rate < 1 - SimilarRate;
        compareText.text = stringManager.GetStringText(isStronger ? "Msg_PvpStronger" : isWeaker ? "Msg_PvpWeaker" : "Msg_PvpSimilar");
        compareText.color = isStronger ? StrongerColor : isWeaker ? WeakerColor : SimilarColor;
        infoText.text = $"{stringManager.GetStringText("Msg_GuildPower", ((BigDouble)_data.Power).ToCurrencyString())}  ·  {stringManager.GetStringText("Msg_PvpScorePoint", _data.DisplayScore.ToString("N0"))}";
        winScoreText.text = stringManager.GetStringText("Msg_PvpWinScore", pvp.GetWinScore(_data));
        formation.Setup(_data);
    }
}
