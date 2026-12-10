using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Spine.Unity;

// 전직 : 시련의 전당 배너(다음 전직 기사·오라, 현재 → 다음 아바타), 전직하면 얻는 것(칭호, 테두리, 소환수, 스킬 줄과 능력치),
// 조건(시련 던전 단계, 전직 단계 표시가 있는 게이지), 전직 버튼. 최종 전직이면 다음 쪽 대신 완료 표시
public class UIInGameGrowthPopup_JobPanel : UIPanel
{
    [SerializeField] Image curImage = null;
    [SerializeField] Image curFrameImage = null;
    [SerializeField] TMP_Text curNameText = null;

    [Header("Next")]
    [SerializeField] GameObject nextObject = null;
    [SerializeField] SkeletonGraphic nextSpine = null;
    [SerializeField] UICharacterAura nextAura = null;
    [SerializeField] Image nextImage = null;
    [SerializeField] Image nextFrameImage = null;
    [SerializeField] TMP_Text nextNameText = null;
    [SerializeField] TMP_Text nextTierText = null;
    [SerializeField] TMP_Text conditionText = null;
    [SerializeField] TMP_Text conditionProgressText = null;
    [SerializeField] GameObject conditionOnObject = null;
    [SerializeField] TMP_Text rewardStatText = null;
    // 게이지 = 시련 던전 단계 / 최종 전직 단계, 표시는 1차부터 전직 단계 순서
    [SerializeField] Image stepGaugeImage = null;
    [SerializeField] RectTransform[] stepMarkTransforms = null;
    [SerializeField] GameObject[] stepMarkOnObjects = null;

    // 전직하면 얻는 것 (소환수·스킬이 없으면 그 줄은 끔)
    [Header("Reward")]
    [SerializeField] TMP_Text titleText = null;
    [SerializeField] Image frameAvatarImage = null;
    [SerializeField] Image frameImage = null;
    [SerializeField] TMP_Text frameNameText = null;
    [SerializeField] GameObject summonObject = null;
    [SerializeField] Image summonImage = null;
    [SerializeField] TMP_Text summonNameText = null;
    [SerializeField] GameObject skillObject = null;
    [SerializeField] Image skillImage = null;
    [SerializeField] TMP_Text skillNameText = null;
    // 전직 단계(JobTier) 순서
    [SerializeField] Sprite[] avatarSprites = null;
    [SerializeField] Sprite[] frameSprites = null;
    [SerializeField] SkeletonDataAsset[] jobSkeletonDatas = null;
    [SerializeField] Button advanceButton = null;
    [SerializeField] UIRedDot advanceRedDot = null;

    [SerializeField] GameObject maxObject = null;

    public override void Init()
    {
        base.Init();
        advanceButton.onClick.AddListener(OnClickAdvanceButton);
        InGameGrowthManager.Instance.OnChangeGrowth += Refresh;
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

        InGameGrowthManager growthManager = InGameGrowthManager.Instance;
        StringManager stringManager = StringManager.Instance;
        JobData curJobData = growthManager.CurJobData;
        JobData nextJobData = growthManager.NextJobData;
        curImage.sprite = avatarSprites[curJobData.Data_Id];
        curFrameImage.sprite = frameSprites[curJobData.Data_Id];
        curNameText.text = stringManager.GetStringText(curJobData.TextCode_Name);
        nextObject.SetActive(nextJobData != null);
        maxObject.SetActive(nextJobData == null);
        advanceRedDot.SetActiveRedDot(growthManager.CanJobAdvance);
        if (nextJobData == null)
            return;

        // 다음 전직 기사 (프리팹은 SkeletonData 없이 저장, 스킨은 메인 캐릭터와 같은 기본 조합)
        if (nextSpine.skeletonDataAsset != jobSkeletonDatas[nextJobData.Data_Id])
        {
            nextSpine.skeletonDataAsset = jobSkeletonDatas[nextJobData.Data_Id];
            nextSpine.Initialize(true);
            MainCharacter.SetDefaultSkin(nextSpine.Skeleton);
        }
        nextAura.Setup(nextJobData.Data_Id);
        nextImage.sprite = avatarSprites[nextJobData.Data_Id];
        nextFrameImage.sprite = frameSprites[nextJobData.Data_Id];
        nextNameText.text = stringManager.GetStringText(nextJobData.TextCode_Name);
        nextTierText.text = stringManager.GetStringText("Msg_JobTier", nextJobData.Data_Id);

        int step = UserManager.Instance.UserDungeonData.GetStep(DungeonType.Job);
        conditionText.text = stringManager.GetStringText("Msg_JobDungeonStep", nextJobData.Open_Dungeon_Step);
        conditionProgressText.text = $"{Mathf.Min(step, nextJobData.Open_Dungeon_Step)} / {nextJobData.Open_Dungeon_Step}";
        conditionOnObject.SetActive(growthManager.CanJobAdvance);
        float maxStep = DataManager.Instance.JobData.GetData(stepMarkTransforms.Length).Open_Dungeon_Step;
        stepGaugeImage.fillAmount = Mathf.Min(step / maxStep, 1f);
        for (int i = 0; i < stepMarkTransforms.Length; i++)
        {
            int markStep = DataManager.Instance.JobData.GetData(i + 1).Open_Dungeon_Step;
            stepMarkTransforms[i].anchorMin = stepMarkTransforms[i].anchorMax = new Vector2(markStep / maxStep, 0.5f);
            stepMarkOnObjects[i].SetActive(step >= markStep);
        }

        ResourceManager resourceManager = ResourceManager.Instance;
        titleText.text = stringManager.GetStringText(nextJobData.TextCode_Title);
        frameAvatarImage.sprite = avatarSprites[nextJobData.Data_Id];
        frameImage.sprite = frameSprites[nextJobData.Data_Id];
        frameNameText.text = stringManager.GetStringText("Msg_JobFrame", nextJobData.Data_Id);
        summonObject.SetActive(nextJobData.Summon_Id > 0);
        if (nextJobData.Summon_Id > 0)
        {
            summonImage.sprite = resourceManager.GetSprite(AtlasType.Icon, $"icon_summon_{nextJobData.Summon_Id:000}");
            summonNameText.text = stringManager.GetStringText($"Summon_Name_{nextJobData.Summon_Id}");
        }
        SkillData skillData = InGameSkillManager.Instance.SkillDatas.FirstOrDefault(x => x.Open_Job == nextJobData.Data_Id);
        skillObject.SetActive(skillData != null);
        if (skillData != null)
        {
            skillImage.sprite = resourceManager.GetSprite(AtlasType.Icon, skillData.Icon);
            skillNameText.text = stringManager.GetStringText(skillData.TextCode_Name);
        }

        List<string> stats = new();
        for (int i = 0; i < nextJobData.Reward_Stat_Id.Length; i++)
        {
            StatData statData = DataManager.Instance.StatData.GetData((int)nextJobData.Reward_Stat_Id[i]);
            stats.Add($"{stringManager.GetStringText(statData.TextCode_Name)} +{statData.ToValueString(nextJobData.Reward_Stat_Value[i])}");
        }
        rewardStatText.text = string.Join("   ", stats);
    }

    void OnClickAdvanceButton()
    {
        InGameGrowthManager growthManager = InGameGrowthManager.Instance;
        if (!growthManager.CanJobAdvance)
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_JobAdvanceCondition", growthManager.NextJobData.Open_Dungeon_Step));
            return;
        }

        growthManager.JobAdvance();
        PopupManager.Instance.ShowPopup<UIInGameJobAdvancePopup>().Show(growthManager.CurJobData.Data_Id);
    }
}
