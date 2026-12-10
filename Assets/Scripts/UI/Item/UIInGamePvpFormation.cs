using UnityEngine;
using UnityEngine.UI;
using TMPro;

// PVP 편성 미리보기 : 1·2·3열 소환수(전신 아이콘, 열 표시) + 스킬 4칸. 빈 칸은 그림을 숨김
public class UIInGamePvpFormation : MonoBehaviour
{
    [SerializeField] Image[] summonImages = null;
    [SerializeField] TMP_Text[] rowTexts = null;
    [SerializeField] Image[] skillImages = null;

    public void Setup(PvpData _data)
    {
        for (int i = 0; i < summonImages.Length; i++)
        {
            rowTexts[i].text = StringManager.Instance.GetStringText("Msg_Rank", i + 1);
            int summonId = _data.Summons[i];
            summonImages[i].enabled = summonId > 0;
            if (summonId > 0)
                summonImages[i].sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, DataManager.Instance.SummonCharacterData.GetData(summonId).Icon);
        }
        for (int i = 0; i < skillImages.Length; i++)
        {
            int skillId = _data.Skills[i];
            skillImages[i].enabled = skillId > 0;
            if (skillId > 0)
                skillImages[i].sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, InGameSkillManager.Instance.GetSkillData(skillId).Icon);
        }
    }
}
