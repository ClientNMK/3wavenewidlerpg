using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// PVP·레이드 전투 카드 (시안 D2). 소환수 = 그 기사가 주인인 것 : 전직 아바타·테두리, 이름, 전투력, 기사 체력, 남은 소환수. 상대 카드는 상대 기사의 스킬 쿨타임도 (누르지 않음)
public class UIInGamePvpCard : MonoBehaviour
{
    [SerializeField] Image avatarImage = null;
    [SerializeField] Image frameImage = null;
    // 전직 단계(JobTier) 순서 (상단 프로필과 같은 그림)
    [SerializeField] Sprite[] avatarSprites = null;
    [SerializeField] Sprite[] frameSprites = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] TMP_Text powerText = null;
    [SerializeField] Image hpGaugeImage = null;
    [SerializeField] TMP_Text hpText = null;
    [SerializeField] TMP_Text summonText = null;
    // 내 카드는 비움
    [SerializeField] UIInGameSkillButton[] skillButtons = null;

    CharacterBase knight = null;
    int summonCount = 0;

    public void Setup(PvpData _data, CharacterBase _knight)
    {
        knight = _knight;
        StringManager stringManager = StringManager.Instance;
        avatarImage.sprite = avatarSprites[_data.JobTier];
        frameImage.sprite = frameSprites[_data.JobTier];
        nameText.text = _data.IsBot && _knight.Team == Team.Enemy ? stringManager.GetStringText("Name_PvpBot") : _data.Nickname;
        powerText.text = stringManager.GetStringText("Msg_GuildPower", ((BigDouble)_data.Power).ToCurrencyString());
        summonCount = InGameCharacterManager.Instance.Summons.Count(x => ((Character_Summon)x).Owner == _knight);
        foreach (UIInGameSkillButton skillButton in skillButtons)
            skillButton.Setup(null);
        foreach (InGameSkillData skillData in InGameSkillManager.Instance.EquipSkills)
        {
            if (skillData.EventInstigator == _knight && skillData.SlotNum < skillButtons.Length)
                skillButtons[skillData.SlotNum].Setup(skillData);
        }
    }

    void LateUpdate()
    {
        // 큰 수 대비 : 가수/지수로 비율 계산 (상단 프로필과 같음)
        BigDouble hp = knight.Hp, maxHp = knight.MaxHp;
        float rate = maxHp.Mantissa == 0 ? 0f : (float)(hp.Mantissa / maxHp.Mantissa * System.Math.Pow(10, hp.Exponent - maxHp.Exponent));
        hpGaugeImage.fillAmount = rate;
        hpText.SetText(StringManager.Instance.GetStringText("Msg_PvpKnightHp", Mathf.CeilToInt(rate * 100)));
        int alive = InGameCharacterManager.Instance.Summons.Count(x => ((Character_Summon)x).Owner == knight && x.State != State.Dead);
        summonText.SetText(StringManager.Instance.GetStringText("Msg_PvpSummons", alive, summonCount));
    }
}
