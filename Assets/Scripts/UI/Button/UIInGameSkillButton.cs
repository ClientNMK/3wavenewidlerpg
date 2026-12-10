using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 하단 스킬 슬롯 : 쿨타임 동안 남은 비율만큼 어둡게 덮고 남은 초 표시 (누르면 수동 사용 : UIInGameMainSkillPanel)
public class UIInGameSkillButton : MonoBehaviour
{
    [SerializeField] Button button = null;
    [SerializeField] Image iconImage = null;
    [SerializeField] Image coolTimeImage = null;
    [SerializeField] TMP_Text coolTimeText = null;

    public Button Button => button;
    // 빈 슬롯은 null
    public InGameSkillData SkillData { get; private set; } = null;

    public void Setup(InGameSkillData _skillData)
    {
        SkillData = _skillData;
        iconImage.gameObject.SetActive(_skillData != null);
        if (_skillData != null)
            iconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, _skillData.SkillData.Icon);
    }

    void LateUpdate()
    {
        bool isCoolTime = SkillData != null && SkillData.CoolTime > 0f;
        coolTimeImage.enabled = isCoolTime;
        coolTimeText.enabled = isCoolTime;
        if (!isCoolTime)
            return;

        coolTimeImage.fillAmount = SkillData.CoolTime / SkillData.CoolTimeLength;
        coolTimeText.SetText("{0}", Mathf.CeilToInt(SkillData.CoolTime));
    }
}
