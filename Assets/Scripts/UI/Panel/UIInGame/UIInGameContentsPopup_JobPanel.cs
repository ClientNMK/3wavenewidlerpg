using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 컨텐츠 › 시련 던전 탭 : 시련의 문 안에 다음 전직(아바타·테두리, 이름, 얻는 것), 진행(깬 단계 / 전직 단계), 다음 시련(수호자, 체력·공격, 권장 스테이지·제한 시간, 보상), 도전.
// 최종 전직이면 현재 전직과 마지막 단계까지의 진행, 다 깼으면 마지막 단계를 보여 주고 도전은 안내만
public class UIInGameContentsPopup_JobPanel : UIPanel
{
    [SerializeField] Image avatarImage = null;
    [SerializeField] Image frameImage = null;
    [SerializeField] TMP_Text tierText = null;
    // NEXT TIER 와 얻는 것 (최종 전직이면 끔)
    [SerializeField] GameObject nextObject = null;
    [SerializeField] TMP_Text progressText = null;
    [SerializeField] TMP_Text remainText = null;
    [SerializeField] Image progressImage = null;
    // 전직 단계(JobTier) 순서
    [SerializeField] Sprite[] avatarSprites = null;
    [SerializeField] Sprite[] frameSprites = null;

    [Header("Trial")]
    [SerializeField] Image monsterImage = null;
    [SerializeField] TMP_Text stepText = null;
    [SerializeField] TMP_Text monsterNameText = null;
    [SerializeField] TMP_Text monsterStatText = null;
    [SerializeField] TMP_Text infoText = null;
    [SerializeField] UIInGameRewardItem rewardItem = null;
    [SerializeField] UIInGameRewardItem firstClearItem = null;
    [SerializeField] Button challengeButton = null;

    DungeonData dungeonData = null;
    bool isAllClear = false;

    public override void Init()
    {
        base.Init();
        challengeButton.onClick.AddListener(OnClickChallengeButton);
    }

    public override void Setup()
    {
        base.Setup();
        InGameGrowthManager growthManager = InGameGrowthManager.Instance;
        StringManager stringManager = StringManager.Instance;
        SerializableChartData<DungeonData> dungeonDatas = DataManager.Instance.DungeonData;
        JobData nextJobData = growthManager.NextJobData;
        JobData jobData = nextJobData ?? growthManager.CurJobData;
        int step = UserManager.Instance.UserDungeonData.GetStep(DungeonType.Job);
        int lastStep = dungeonDatas.Datas.Values.Count(x => x.Dungeon_Type == DungeonType.Job);
        isAllClear = step >= lastStep;
        dungeonData = dungeonDatas.GetData(DungeonData.GetId(DungeonType.Job, Mathf.Min(step + 1, lastStep)));

        avatarImage.sprite = avatarSprites[jobData.Data_Id];
        frameImage.sprite = frameSprites[jobData.Data_Id];
        tierText.text = $"{stringManager.GetStringText("Msg_JobTier", jobData.Data_Id)}  {stringManager.GetStringText(jobData.TextCode_Name)}";
        nextObject.SetActive(nextJobData != null);
        // 다음 전직 단계까지, 최종 전직이면 마지막 단계까지
        int goal = nextJobData != null ? nextJobData.Open_Dungeon_Step : lastStep;
        progressText.text = stringManager.GetStringText("Msg_TrialProgress", Mathf.Min(step, goal), goal);
        remainText.text = step < goal ? stringManager.GetStringText("Msg_TrialRemain", goal - step) : string.Empty;
        progressImage.fillAmount = Mathf.Min(1f, (float)step / goal);

        MonsterData monsterData = DataManager.Instance.MonsterData.GetData(dungeonData.Monster_Id[0]);
        int stage = dungeonData.Recommended_Stage;
        monsterImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, monsterData.Resource);
        stepText.text = stringManager.GetStringText("Msg_TrialGuardian", dungeonData.Step);
        monsterNameText.text = stringManager.GetStringText(monsterData.TextCode_Name);
        monsterStatText.text = stringManager.GetStringText("Msg_MonsterStat", dungeonData.Monster_Hp[0].ToCurrencyString(), dungeonData.Monster_Attack[0].ToCurrencyString());
        infoText.text = stringManager.GetStringText("Msg_TrialInfo", $"{(stage - 1) / 25 + 1}-{(stage - 1) % 25 + 1}", dungeonData.Limit_Time);
        rewardItem.Setup(dungeonData.GetRewards()[0]);
        firstClearItem.Setup(dungeonData.GetFirstClearRewards()[0]);
        firstClearItem.gameObject.SetActive(!isAllClear);
    }

    // 보스 도전·던전 중이거나 다 깼으면 안내
    void OnClickChallengeButton()
    {
        string errorKey = InGameManager.Instance.CurInGameType != InGameType.Stage_Normal ? "Msg_CannotMoveStage" : isAllClear ? "Msg_AllTrialsCleared" : null;
        if (errorKey != null)
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText(errorKey));
            return;
        }

        PopupManager.Instance.CloseAllPopup();
        InGameManager.Instance.UIInGameScene.FadeInOut(() => InGameMapManager.Instance.MoveInGameStage(InGameType.Dungeon, dungeonData));
    }
}
