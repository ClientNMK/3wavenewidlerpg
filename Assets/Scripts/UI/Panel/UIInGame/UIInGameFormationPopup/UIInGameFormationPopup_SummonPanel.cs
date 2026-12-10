using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 소환수 : 선택한 소환수 정보, 배치 / 해제, 프리셋 1~5, 추천 배치, 1열 / 2열 / 3열 슬롯, 소환수 목록 (전부 현재 프리셋 기준)
// 배치 : 소환수 선택 → 배치 버튼 → 빛나는 슬롯 선택 (슬롯 밖을 누르면 취소). 다른 열에 있던 소환수면 두 열을 맞바꿈
public class UIInGameFormationPopup_SummonPanel : UIPanel
{
    [Header("Info")]
    [SerializeField] Image infoIconImage = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] TMP_Text roleText = null;
    [SerializeField] TMP_Text descText = null;
    // 사거리
    [SerializeField] TMP_Text statText = null;
    // 기사 대비 공격력, 체력, 공격 속도
    [SerializeField] Image[] statGaugeImages = null;
    [SerializeField] TMP_Text[] statValueTexts = null;
    [SerializeField] Button equipButton = null;
    [SerializeField] TMP_Text equipButtonText = null;
    // 잠겨 있으면 배치 버튼 대신 해금 조건
    [SerializeField] TMP_Text openJobText = null;

    [Header("Equip")]
    [SerializeField] Button[] presetButtons = null;
    [SerializeField] GameObject[] presetOnObjects = null;
    [SerializeField] Button recommendButton = null;
    [SerializeField] UIInGameEquipSummonItem[] equipSummonItems = null;
    [SerializeField] GameObject selectGuideText = null;
    [SerializeField] Button selectLockPanel = null;

    [Header("List")]
    // 소환수 수만큼 복제해서 씀
    [SerializeField] UIInGameSummonItem itemOrigin = null;

    List<UIInGameSummonItem> items = new();
    SummonCharacterData selectData = null;

    public override void Init()
    {
        base.Init();
        InGameCharacterManager characterManager = InGameCharacterManager.Instance;
        equipButton.onClick.AddListener(OnClickEquipButton);
        selectLockPanel.onClick.AddListener(() => SetSelectMode(false));
        recommendButton.onClick.AddListener(() =>
        {
            characterManager.RecommendSummons();
            Setup();
        });
        for (int i = 0; i < presetButtons.Length; i++)
        {
            int presetNum = i;
            presetButtons[i].onClick.AddListener(() =>
            {
                characterManager.ChangeSummonPreset(presetNum);
                Setup();
            });
        }
        for (int i = 0; i < equipSummonItems.Length; i++)
        {
            UIInGameEquipSummonItem equipItem = equipSummonItems[i];
            equipItem.SlotNum = i;
            equipItem.Button.onClick.AddListener(() => OnClickEquipSummonItem(equipItem));
            equipItem.ClearButton.onClick.AddListener(() =>
            {
                characterManager.UnequipSummon(equipItem.SlotNum);
                Setup();
            });
        }

        foreach (SummonCharacterData summonData in DataManager.Instance.SummonCharacterData.Datas.Values)
        {
            UIInGameSummonItem item = items.Count == 0 ? itemOrigin : Instantiate(itemOrigin, itemOrigin.transform.parent);
            item.Setup(summonData);
            item.Button.onClick.AddListener(() =>
            {
                selectData = item.SummonData;
                Setup();
            });
            items.Add(item);
        }
        selectData = items[0].SummonData;
    }

    public override void Setup()
    {
        base.Setup();
        SetSelectMode(false);

        InGameCharacterManager characterManager = InGameCharacterManager.Instance;
        int[] summonIds = characterManager.EquipSummons;
        int presetNum = UserManager.Instance.UserSummonData.PresetNum;
        Status status = characterManager.MainCharacter.Status;
        for (int i = 0; i < presetOnObjects.Length; i++)
            presetOnObjects[i].SetActive(i == presetNum);
        for (int i = 0; i < equipSummonItems.Length; i++)
            equipSummonItems[i].Setup(summonIds[i] > 0 ? DataManager.Instance.SummonCharacterData.GetData(summonIds[i]) : null, (int)status.GetValue(StatType.Summon_Count_1 + i));
        foreach (UIInGameSummonItem item in items)
            item.Refresh(item.SummonData == selectData, Array.IndexOf(summonIds, item.SummonData.Data_Id), !characterManager.IsOpenSummon(item.SummonData.Data_Id));

        StringManager stringManager = StringManager.Instance;
        bool isOpen = characterManager.IsOpenSummon(selectData.Data_Id);
        infoIconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, selectData.Icon);
        nameText.text = stringManager.GetStringText(selectData.TextCode_Name);
        roleText.text = stringManager.GetStringText($"Name_SummonRole_{(int)selectData.Role}");
        roleText.color = UIInGameSummonItem.RoleColors[(int)selectData.Role - 1];
        descText.text = stringManager.GetStringText(selectData.TextCode_Desc);
        statText.text = stringManager.GetStringText("Msg_SummonRange", selectData.Attack_Range);
        double[] rates = { status.GetValue(StatType.Summon_Attack_Per) * selectData.Attack_Rate, status.GetValue(StatType.Summon_Hp_Per) * selectData.Hp_Rate,
            (1 + status.GetValue(StatType.Summon_AttackSpeed_Per)) * selectData.AttackSpeed_Rate };
        for (int i = 0; i < statGaugeImages.Length; i++)
        {
            statGaugeImages[i].fillAmount = Mathf.Min(1f, (float)rates[i]);
            statValueTexts[i].text = $"{rates[i] * 100:0.#}%";
        }
        equipButton.gameObject.SetActive(isOpen);
        equipButtonText.text = stringManager.GetStringText(Array.IndexOf(summonIds, selectData.Data_Id) >= 0 ? "Name_Unequip" : "Name_Place");
        openJobText.gameObject.SetActive(!isOpen);
        openJobText.text = stringManager.GetStringText("Msg_SummonOpenJob", characterManager.GetSummonOpenJob(selectData.Data_Id));
    }

    // 배치된 소환수면 해제, 아니면 배치할 열 고르기
    void OnClickEquipButton()
    {
        int slotNum = Array.IndexOf(InGameCharacterManager.Instance.EquipSummons, selectData.Data_Id);
        if (slotNum < 0)
        {
            SetSelectMode(true);
            return;
        }

        InGameCharacterManager.Instance.UnequipSummon(slotNum);
        Setup();
    }

    // 열을 고르는 중이면 배치, 아니면 그 열의 소환수를 선택
    void OnClickEquipSummonItem(UIInGameEquipSummonItem _equipItem)
    {
        if (selectLockPanel.gameObject.activeSelf)
            InGameCharacterManager.Instance.EquipSummon(_equipItem.SlotNum, selectData.Data_Id);
        else if (_equipItem.SummonData != null)
            selectData = _equipItem.SummonData;
        Setup();
    }

    void SetSelectMode(bool _active)
    {
        selectLockPanel.gameObject.SetActive(_active);
        selectGuideText.SetActive(_active);
        foreach (UIInGameEquipSummonItem equipItem in equipSummonItems)
            equipItem.SetActiveSelectObject(_active);
    }
}
