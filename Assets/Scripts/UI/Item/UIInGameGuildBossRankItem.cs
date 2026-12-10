using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 길드 보스 기여·길드 랭킹(공성 점수) 1줄 : 순위, 이름, 1위 대비 게이지, 값. 내 줄은 강조
public class UIInGameGuildBossRankItem : MonoBehaviour
{
    [SerializeField] TMP_Text rankText = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] Image gaugeImage = null;
    [SerializeField] TMP_Text damageText = null;
    [SerializeField] GameObject mineObject = null;

    public void Setup(int _rank, string _nickname, double _damage, double _top, bool _isMine)
    {
        rankText.text = _rank.ToString();
        nameText.text = _nickname;
        gaugeImage.fillAmount = _top > 0 ? (float)(_damage / _top) : 0f;
        damageText.text = ((BigDouble)_damage).ToCurrencyString();
        mineObject.SetActive(_isMine);
    }
}
