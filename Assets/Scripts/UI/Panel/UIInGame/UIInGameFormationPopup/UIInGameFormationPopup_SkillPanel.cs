using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 스킬 (액티브, 패시브는 준비 중 토스트) : 스킬석, 선택한 스킬 정보·레벨·보유 효과, 강화 / 장착, 프리셋 1~5, 추천 장착, 장착 슬롯, 스킬 목록 (전부 현재 프리셋 기준)
// 장착 : 스킬 선택 → 장착 버튼 → 빛나는 슬롯 선택 (슬롯 밖을 누르면 취소). 장착된 스킬은 같은 버튼으로 해제
public class UIInGameFormationPopup_SkillPanel : UIPanel
{
    // 강화 재화 (스킬석)
    const int StoneId = 12;

    [SerializeField] Button passiveButton = null;
    [SerializeField] TMP_Text stoneText = null;

    [Header("Info")]
    [SerializeField] Image infoIconImage = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] TMP_Text levelText = null;
    [SerializeField] TMP_Text descText = null;
    [SerializeField] TMP_Text coolTimeText = null;
    [SerializeField] TMP_Text haveText = null;
    [SerializeField] Button enhanceButton = null;
    [SerializeField] TMP_Text enhanceCostText = null;
    [SerializeField] Button equipButton = null;
    [SerializeField] TMP_Text equipButtonText = null;
    // 미보유면 장착 버튼 대신 획득 조건
    [SerializeField] TMP_Text openJobText = null;

    [Header("Equip")]
    [SerializeField] Button[] presetButtons = null;
    [SerializeField] GameObject[] presetOnObjects = null;
    [SerializeField] Button recommendButton = null;
    [SerializeField] UIInGameEquipSkillItem[] equipSkillItems = null;
    [SerializeField] GameObject selectGuideText = null;
    // 장착할 슬롯을 고르는 중 : 슬롯 밖을 누르면 취소
    [SerializeField] Button selectLockPanel = null;

    [Header("List")]
    // 스킬 수만큼 복제해서 씀
    [SerializeField] UIInGameSkillItem itemOrigin = null;

    List<UIInGameSkillItem> items = new();
    SkillData selectSkillData = null;

    public override void Init()
    {
        base.Init();
        passiveButton.onClick.AddListener(() => GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_PassiveComingSoon")));
        enhanceButton.onClick.AddListener(OnClickEnhanceButton);
        equipButton.onClick.AddListener(OnClickEquipButton);
        recommendButton.onClick.AddListener(() =>
        {
            InGameSkillManager.Instance.RecommendSkills();
            Setup();
        });
        selectLockPanel.onClick.AddListener(() => SetSelectMode(false));
        for (int i = 0; i < presetButtons.Length; i++)
        {
            int presetNum = i;
            presetButtons[i].onClick.AddListener(() =>
            {
                InGameSkillManager.Instance.ChangePreset(presetNum);
                Setup();
            });
        }
        for (int i = 0; i < equipSkillItems.Length; i++)
        {
            UIInGameEquipSkillItem equipSkillItem = equipSkillItems[i];
            equipSkillItem.SlotNum = i;
            equipSkillItem.Button.onClick.AddListener(() => OnClickEquipSkillItem(equipSkillItem));
            equipSkillItem.ClearButton.onClick.AddListener(() =>
            {
                InGameSkillManager.Instance.UnequipSkill(equipSkillItem.SlotNum);
                Setup();
            });
        }

        foreach (SkillData skillData in InGameSkillManager.Instance.SkillDatas)
        {
            if (skillData.Skill_Type != SkillType.Active)
                continue;

            UIInGameSkillItem item = items.Count == 0 ? itemOrigin : Instantiate(itemOrigin, itemOrigin.transform.parent);
            item.Setup(skillData);
            item.Button.onClick.AddListener(() =>
            {
                selectSkillData = item.SkillData;
                Setup();
            });
            items.Add(item);
        }
        selectSkillData = items[0].SkillData;
    }

    public override void Setup()
    {
        base.Setup();
        SetSelectMode(false);

        InGameSkillManager skillManager = InGameSkillManager.Instance;
        int[] skillIds = skillManager.EquipSkillIds;
        int presetNum = UserManager.Instance.UserSkillData.PresetNum;
        for (int i = 0; i < presetOnObjects.Length; i++)
            presetOnObjects[i].SetActive(i == presetNum);
        for (int i = 0; i < equipSkillItems.Length; i++)
            equipSkillItems[i].Setup(skillIds[i] > 0 ? skillManager.GetSkillData(skillIds[i]) : null);
        foreach (UIInGameSkillItem item in items)
            item.Refresh(item.SkillData == selectSkillData, Array.IndexOf(skillIds, item.SkillData.Skill_Id) >= 0, !skillManager.IsOwnedSkill(item.SkillData), skillManager.GetSkillLevel(item.SkillData.Skill_Id));

        StringManager stringManager = StringManager.Instance;
        int skillId = selectSkillData.Skill_Id;
        int level = skillManager.GetSkillLevel(skillId);
        bool isOwned = skillManager.IsOwnedSkill(selectSkillData);
        SkillData levelData = skillManager.GetSkillData(skillId, level);
        stoneText.text = ItemManager.Instance.GetItemCount(StoneId).ToCurrencyString();
        infoIconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, selectSkillData.Icon);
        nameText.text = stringManager.GetStringText(selectSkillData.TextCode_Name);
        levelText.text = $"Lv.{level}";
        descText.text = stringManager.GetStringText(selectSkillData.TextCode_Desc);
        coolTimeText.text = string.Format(stringManager.GetStringText("Msg_SkillCoolTime"), selectSkillData.Cool_Time);
        StatData statData = DataManager.Instance.StatData.GetData((int)levelData.Have_Stat_Id);
        haveText.text = stringManager.GetStringText("Msg_SkillHave", stringManager.GetStringText(statData.TextCode_Name), statData.ToValueString(skillManager.GetSkillHaveStat(skillId, level)));
        enhanceButton.gameObject.SetActive(isOwned);
        enhanceCostText.text = skillManager.IsMaxSkillLevel(skillId) ? "MAX" : levelData.Upgrade_Goods_Value.ToCurrencyString();
        equipButton.gameObject.SetActive(isOwned);
        equipButtonText.text = stringManager.GetStringText(Array.IndexOf(skillIds, selectSkillData.Skill_Id) >= 0 ? "Name_Unequip" : "Name_Equip");
        openJobText.gameObject.SetActive(!isOwned);
        openJobText.text = string.Format(stringManager.GetStringText("Msg_SkillOpenJob"), selectSkillData.Open_Job);
    }

    // 최대 레벨 > 스킬석 부족 순으로 안내
    void OnClickEnhanceButton()
    {
        InGameSkillManager skillManager = InGameSkillManager.Instance;
        int skillId = selectSkillData.Skill_Id;
        if (!skillManager.CanEnhanceSkill(skillId))
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText(skillManager.IsMaxSkillLevel(skillId) ? "Msg_MaxLevel" : "Msg_NotEnoughSkillStone"));
            return;
        }

        skillManager.EnhanceSkill(skillId);
        Setup();
    }

    // 장착된 스킬이면 해제, 아니면 장착할 슬롯 고르기
    void OnClickEquipButton()
    {
        int slotNum = Array.IndexOf(InGameSkillManager.Instance.EquipSkillIds, selectSkillData.Skill_Id);
        if (slotNum < 0)
        {
            SetSelectMode(true);
            return;
        }

        InGameSkillManager.Instance.UnequipSkill(slotNum);
        Setup();
    }

    // 슬롯을 고르는 중이면 장착, 아니면 그 슬롯의 스킬을 선택
    void OnClickEquipSkillItem(UIInGameEquipSkillItem _equipSkillItem)
    {
        if (selectLockPanel.gameObject.activeSelf)
            InGameSkillManager.Instance.EquipSkill(_equipSkillItem.SlotNum, selectSkillData.Skill_Id);
        else if (_equipSkillItem.SkillData != null)
            selectSkillData = _equipSkillItem.SkillData;
        Setup();
    }

    void SetSelectMode(bool _active)
    {
        selectLockPanel.gameObject.SetActive(_active);
        selectGuideText.SetActive(_active);
        foreach (UIInGameEquipSkillItem equipSkillItem in equipSkillItems)
            equipSkillItem.SetActiveSelectObject(_active);
    }
}
