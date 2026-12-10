using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 스테이지 이동 : 1 ~ 최고 스테이지(MaxStage) 중 골라 처치 보상·몬스터를 보고 이동. 이동은 일반 스테이지에서만 (암전 중 해당 스테이지로)
public class UIInGameStageMovePopup : UIPopup
{
    // stepButtons 순서
    static readonly int[] StepValues = { -10, -1, 1, 10 };

    [SerializeField] Button closeButton = null;
    // 월드 맵 그림 (Bg 아틀라스의 WorldData.World_Resource)
    [SerializeField] Image bannerImage = null;
    [SerializeField] TMP_Text worldText = null;
    [SerializeField] TMP_Text worldNameText = null;
    [SerializeField] TMP_Text stageText = null;
    [SerializeField] TMP_Text curStageText = null;
    [SerializeField] TMP_Text maxStageText = null;
    [SerializeField] Button[] stepButtons = null;
    [SerializeField] TMP_Text stepText = null;

    [Header("Reward")]
    [SerializeField] TMP_Text goldText = null;
    [SerializeField] TMP_Text expText = null;
    [SerializeField] Image firstClearIconImage = null;
    [SerializeField] TMP_Text firstClearText = null;
    // 최고 스테이지 아래(이미 받음)에서만 표시
    [SerializeField] GameObject firstClearReceivedObject = null;

    [Header("Monster")]
    [SerializeField] UIInGameStageMonsterItem normalMonsterItem = null;
    [SerializeField] UIInGameStageMonsterItem bossMonsterItem = null;

    [SerializeField] Button maxStageButton = null;
    [SerializeField] Button moveButton = null;

    StageData stageData = null;

    public override void Init()
    {
        base.Init();
        closeButton.onClick.AddListener(OnClickBackButton);
        for (int i = 0; i < stepButtons.Length; i++)
        {
            int step = StepValues[i];
            stepButtons[i].onClick.AddListener(() => OnClickStepButton(step));
        }
        maxStageButton.onClick.AddListener(() => MoveStage(UserManager.Instance.UserProfileData.MaxStage));
        moveButton.onClick.AddListener(() => MoveStage(stageData.Data_Id));
    }

    public override void Setup()
    {
        base.Setup();
        UserProfileData profileData = UserManager.Instance.UserProfileData;
        StringManager stringManager = StringManager.Instance;
        curStageText.text = stringManager.GetStringText("Msg_StageCurrent", ToStageText(profileData.CurStage));
        maxStageText.text = stringManager.GetStringText("Msg_StageBest", ToStageText(profileData.MaxStage));
        SelectStage(profileData.CurStage);
    }

    // 1 ~ 최고 스테이지 안으로 (이미 끝이면 안내)
    void OnClickStepButton(int _step)
    {
        int stageId = Mathf.Clamp(stageData.Data_Id + _step, 1, UserManager.Instance.UserProfileData.MaxStage);
        if (stageId == stageData.Data_Id)
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText(_step < 0 ? "Msg_FirstStage" : "Msg_StageMoveLimit"));
            return;
        }

        SelectStage(stageId);
    }

    void SelectStage(int _stageId)
    {
        UserProfileData profileData = UserManager.Instance.UserProfileData;
        stageData = DataManager.Instance.StageData.GetData(_stageId);
        WorldData worldData = DataManager.Instance.WorldData.GetData(stageData.World_Id);
        StringManager stringManager = StringManager.Instance;
        bannerImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Bg, worldData.World_Resource);
        worldText.text = stringManager.GetStringText("Msg_WorldLabel", worldData.Data_Id);
        worldNameText.text = stringManager.GetStringText(worldData.TextCode_Name);
        stageText.text = ToStageText(stageData.Data_Id);
        stepText.text = $"{stageData.Stage_Number} / {DataManager.Instance.StageData.Datas.Values.Count(x => x.World_Id == stageData.World_Id)}";

        goldText.text = stageData.Gold_Value.ToCurrencyString();
        expText.text = stageData.Exp_Value.ToCurrencyString();
        firstClearIconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, ItemManager.Instance.GetItemData(stageData.First_Clear_Goods_Id[0]).Icon);
        firstClearText.text = stringManager.GetStringText("Msg_FirstClearReward", stageData.First_Clear_Value[0].ToCurrencyString());
        firstClearReceivedObject.SetActive(stageData.Data_Id < profileData.MaxStage);

        normalMonsterItem.Setup(stageData.Monster_Id[0], stageData.Monster_Hp[0], stageData.Monster_Attack[0]);
        bossMonsterItem.Setup(stageData.Boss_Monster_Id[0], stageData.Boss_Monster_Hp[0], stageData.Boss_Monster_Attack[0]);
    }

    // 보스 도전·던전 중, 사망 연출 중, 지금 스테이지면 안내만
    void MoveStage(int _stageId)
    {
        UserProfileData profileData = UserManager.Instance.UserProfileData;
        string errorKey = InGameManager.Instance.CurInGameType != InGameType.Stage_Normal || InGameCharacterManager.Instance.MainCharacter.State == State.Dead ? "Msg_CannotMoveStage"
            : _stageId == profileData.CurStage ? "Msg_AlreadyCurStage" : null;
        if (errorKey != null)
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText(errorKey));
            return;
        }

        profileData.CurStage = _stageId;
        UserManager.Instance.AddSaveUserData(profileData);
        PopupManager.Instance.CloseAllPopup();
        InGameManager.Instance.UIInGameScene.FadeInOut(() => InGameMapManager.Instance.MoveInGameStage(InGameType.Stage_Normal));
    }

    static string ToStageText(int _stageId)
    {
        StageData stageData = DataManager.Instance.StageData.GetData(_stageId);
        return $"{stageData.World_Id}-{stageData.Stage_Number}";
    }
}
