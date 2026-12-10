using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 하단 슬롯 : 소환수 3 + 스킬 4, 양옆에 각각 자동 on/off 토글과 프리셋 버튼
public class UIInGameMainSkillPanel : UIPanel
{
    [SerializeField] UIInGameSummonButton[] summonButtons = null;
    [SerializeField] UIInGameSkillButton[] skillButtons = null;
    [SerializeField] Button autoButton = null;
    [SerializeField] TMP_Text autoText = null;
    [SerializeField] Button presetButton = null;
    [SerializeField] TMP_Text presetText = null;
    [SerializeField] Button summonAutoButton = null;
    [SerializeField] TMP_Text summonAutoText = null;
    [SerializeField] Button summonPresetButton = null;
    [SerializeField] TMP_Text summonPresetText = null;

    public override void Init()
    {
        base.Init();
        autoButton.onClick.AddListener(() =>
        {
            InGameSkillManager.Instance.IsAutoSkill = !InGameSkillManager.Instance.IsAutoSkill;
            RefreshAuto();
        });
        presetButton.onClick.AddListener(() => InGameSkillManager.Instance.ChangePreset((UserManager.Instance.UserSkillData.PresetNum + 1) % UserSkillData.PresetCount));
        InGameSkillManager.Instance.OnEquipSkill += _ => RefreshSkillButtons();
        InGameSkillManager.Instance.OnUnequipSkill += _ => RefreshSkillButtons();
        InGameSkillManager.Instance.OnChangePreset += RefreshSkillButtons;
        summonAutoButton.onClick.AddListener(() =>
        {
            InGameCharacterManager.Instance.IsAutoSummon = !InGameCharacterManager.Instance.IsAutoSummon;
            RefreshAuto();
        });
        summonPresetButton.onClick.AddListener(() => InGameCharacterManager.Instance.ChangeSummonPreset((UserManager.Instance.UserSummonData.PresetNum + 1) % UserSummonData.PresetCount));
        InGameCharacterManager.Instance.OnChangeSummon += RefreshSummonButtons;
        foreach (UIInGameSkillButton skillButton in skillButtons)
            skillButton.Button.onClick.AddListener(() => OnClickSkillButton(skillButton));
    }

    public override void Setup()
    {
        base.Setup();
        RefreshSummonButtons();
        RefreshSkillButtons();
        RefreshAuto();
    }

    // 소환수 슬롯과 자동·프리셋 버튼 (시련 던전은 숨김)
    public void SetActiveSummon(bool _active)
    {
        summonButtons[0].transform.parent.gameObject.SetActive(_active);
        summonAutoButton.transform.parent.gameObject.SetActive(_active);
    }

    // 현재 프리셋의 장착 소환수, 프리셋 번호
    void RefreshSummonButtons()
    {
        int[] summonIds = InGameCharacterManager.Instance.EquipSummons;
        for (int i = 0; i < summonButtons.Length; i++)
            summonButtons[i].Setup(i, summonIds[i]);
        summonPresetText.text = (UserManager.Instance.UserSummonData.PresetNum + 1).ToString();
    }

    // 메인 캐릭터의 장착 스킬, 프리셋 번호 (장착/해제/프리셋 변경 시)
    void RefreshSkillButtons()
    {
        foreach (UIInGameSkillButton skillButton in skillButtons)
            skillButton.Setup(null);
        foreach (InGameSkillData skillData in InGameSkillManager.Instance.EquipSkills)
        {
            if (skillData.EventInstigator == InGameCharacterManager.Instance.MainCharacter)
                skillButtons[skillData.SlotNum].Setup(skillData);
        }
        presetText.text = (UserManager.Instance.UserSkillData.PresetNum + 1).ToString();
    }

    // 수동 사용 (쿨타임/대상 조건은 InGameSkillManager 에서 판단)
    void OnClickSkillButton(UIInGameSkillButton _skillButton)
    {
        if (_skillButton.SkillData != null)
            InGameSkillManager.Instance.UseSkill(_skillButton.SkillData);
    }

    void RefreshAuto()
    {
        autoText.color = InGameSkillManager.Instance.IsAutoSkill ? Color.white : new Color(0.5f, 0.5f, 0.5f);
        summonAutoText.color = InGameCharacterManager.Instance.IsAutoSummon ? Color.white : new Color(0.5f, 0.5f, 0.5f);
    }
}
