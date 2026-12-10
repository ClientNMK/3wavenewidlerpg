using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 정보 탭 : 직업 전신, 닉네임(변경), 레벨·직업, 장착 칭호, 전투력, 장착 장비, 능력치 목록 (StatChart Sort 순)
public class UIInGameUserInfoPopup_InfoPanel : UIPanel
{
    [SerializeField] Image jobImage = null;
    [SerializeField] TMP_Text nicknameText = null;
    [SerializeField] Button nicknameButton = null;
    [SerializeField] TMP_Text levelText = null;
    [SerializeField] TMP_Text titleText = null;
    [SerializeField] TMP_Text combatPowerText = null;
    // EquipType 순 (무기 ~ 신발)
    [SerializeField] UIInGameEquipmentItem[] equipSlots = null;
    [SerializeField] RectTransform statContent = null;
    [SerializeField] UIInGameUserInfoStatItem statOrigin = null;

    List<UIInGameUserInfoStatItem> statItems = new();

    public override void Init()
    {
        base.Init();
        nicknameButton.onClick.AddListener(() => PopupManager.Instance.ShowPopup<UIInGameNicknameChangePopup>());

        HashSet<StatType> perStats = new();
        foreach (StatType[] pers in Status.PerStats.Values)
            perStats.UnionWith(pers);
        List<StatData> statDatas = new(DataManager.Instance.StatData.Datas.Values);
        statDatas.Sort((a, b) => a.Sort.CompareTo(b.Sort));
        foreach (StatData statData in statDatas)
        {
            // 아이콘 없는 스탯(소환 수·쿨타임)은 빼고, % 스탯은 기본 스탯 줄에서 펼침
            if (string.IsNullOrEmpty(statData.Icon) || perStats.Contains(statData.Stat_Type))
                continue;

            UIInGameUserInfoStatItem item = statItems.Count == 0 ? statOrigin : Instantiate(statOrigin, statOrigin.transform.parent);
            item.Setup(statData);
            item.Button.onClick.AddListener(() =>
            {
                item.ToggleExpand();
                LayoutRebuilder.ForceRebuildLayoutImmediate(statContent);
            });
            statItems.Add(item);
        }
        UserManager.Instance.UserInfo.OnChangeNickname += Refresh;
        InGameBuffManager.Instance.OnChangeCombatPower += Refresh;
    }

    public override void Setup()
    {
        base.Setup();
        Refresh();
    }

    void Refresh()
    {
        if (!gameObject.activeInHierarchy)
            return;

        UserProfileData profileData = UserManager.Instance.UserProfileData;
        StringManager stringManager = StringManager.Instance;
        JobData jobData = InGameGrowthManager.Instance.CurJobData;
        jobImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, jobData.Icon);
        nicknameText.text = UserManager.Instance.UserInfo.nickname;
        levelText.text = $"Lv.{profileData.Level}  ·  {stringManager.GetStringText(jobData.TextCode_Name)}";
        titleText.text = stringManager.GetStringText(DataManager.Instance.JobData.GetData(profileData.TitleTier).TextCode_Title);
        combatPowerText.text = $"{stringManager.GetStringText("Name_CombatPower")}  {((BigDouble)InGameBuffManager.Instance.CombatPower).ToCurrencyString()}";
        for (int i = 0; i < equipSlots.Length; i++)
        {
            int equipId = ItemManager.Instance.GetEquipId((EquipType)(i + 1));
            equipSlots[i].Setup(equipId != 0 ? DataManager.Instance.EquipmentData.GetData(equipId) : null);
        }
        foreach (UIInGameUserInfoStatItem item in statItems)
            item.Refresh();
    }

    void OnDestroy()
    {
        if (!UserManager.IsDestroyed)
            UserManager.Instance.UserInfo.OnChangeNickname -= Refresh;
        InGameBuffManager.Instance.OnChangeCombatPower -= Refresh;
    }
}
