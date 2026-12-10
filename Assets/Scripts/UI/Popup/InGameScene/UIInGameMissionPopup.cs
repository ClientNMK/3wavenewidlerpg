using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 미션 : 일일 / 주간 / 반복 탭. 일일·주간은 위에 완료 보상 게이지 (보상 받은 미션 수, 상자는 Goal 위치), 아래 미션 줄, 모두 받기
public class UIInGameMissionPopup : UIPopup
{
    [SerializeField] Button closeButton = null;
    [SerializeField] Button[] tabButtons = null;
    [SerializeField] GameObject[] tabOnObjects = null;
    [SerializeField] TMP_Text resetText = null;
    [SerializeField] GameObject bonusObject = null;
    [SerializeField] Image bonusGaugeImage = null;
    [SerializeField] TMP_Text bonusCountText = null;
    [SerializeField] UIInGameMissionBonusItem bonusOrigin = null;
    [SerializeField] ScrollRect scrollRect = null;
    [SerializeField] UIInGameMissionItem itemOrigin = null;
    [SerializeField] Button claimAllButton = null;

    List<UIInGameMissionBonusItem> bonusItems = new();
    List<UIInGameMissionItem> items = new();
    MissionType missionType = MissionType.Daily;

    public override void Init()
    {
        base.Init();
        closeButton.onClick.AddListener(OnClickBackButton);
        for (int i = 0; i < tabButtons.Length; i++)
        {
            MissionType type = (MissionType)(i + 1);
            tabButtons[i].onClick.AddListener(() =>
            {
                missionType = type;
                scrollRect.verticalNormalizedPosition = 1f;
                Refresh();
            });
        }
        AddBonusItem(bonusOrigin);
        AddItem(itemOrigin);
        claimAllButton.onClick.AddListener(() =>
        {
            if (!GetMissions().Exists(InGameMissionManager.Instance.CanClaim))
            {
                GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_NothingToClaim"));
                return;
            }
            PopupManager.Instance.ShowPopup<UIInGameRewardPopup>().ShowResult(InGameMissionManager.Instance.ClaimAll(missionType));
        });
        InGameMissionManager.Instance.OnChangeMission += Refresh;
    }

    public override void Setup()
    {
        base.Setup();
        Refresh();
        InvokeRepeating(nameof(RefreshResetText), 0f, 1f);
    }

    public override void ClosePopup()
    {
        CancelInvoke(nameof(RefreshResetText));
        base.ClosePopup();
    }

    void AddBonusItem(UIInGameMissionBonusItem _item)
    {
        _item.Button.onClick.AddListener(() => Claim(_item.MissionData));
        bonusItems.Add(_item);
    }

    void AddItem(UIInGameMissionItem _item)
    {
        _item.ClaimButton.onClick.AddListener(() => Claim(_item.MissionData));
        items.Add(_item);
    }

    List<MissionData> GetMissions() => InGameMissionManager.Instance.GetMissions(missionType);

    void Refresh()
    {
        if (!gameObject.activeInHierarchy)
            return;

        for (int i = 0; i < tabOnObjects.Length; i++)
            tabOnObjects[i].SetActive(i == (int)missionType - 1);
        List<MissionData> missions = GetMissions();
        List<MissionData> bonuses = missions.FindAll(x => x.Condition_Type == MissionCondition.ClearMission);
        missions.RemoveAll(x => x.Condition_Type == MissionCondition.ClearMission);

        bonusObject.SetActive(bonuses.Count > 0);
        if (bonuses.Count > 0)
        {
            int maxGoal = bonuses[bonuses.Count - 1].Goal;
            int clearCount = Mathf.Min(InGameMissionManager.Instance.GetCount(bonuses[0]), maxGoal);
            bonusGaugeImage.fillAmount = (float)clearCount / maxGoal;
            bonusCountText.text = $"{clearCount}/{maxGoal}";
            while (bonusItems.Count < bonuses.Count)
                AddBonusItem(Instantiate(bonusOrigin, bonusOrigin.transform.parent));
            for (int i = 0; i < bonusItems.Count; i++)
            {
                bonusItems[i].gameObject.SetActive(i < bonuses.Count);
                if (i < bonuses.Count)
                    bonusItems[i].Setup(bonuses[i], maxGoal);
            }
        }
        while (items.Count < missions.Count)
            AddItem(Instantiate(itemOrigin, itemOrigin.transform.parent));
        for (int i = 0; i < items.Count; i++)
        {
            items[i].gameObject.SetActive(i < missions.Count);
            if (i < missions.Count)
                items[i].Setup(missions[i]);
        }
        resetText.gameObject.SetActive(missionType != MissionType.Repeat);
        RefreshResetText();
    }

    void RefreshResetText()
    {
        UserMissionData userMissionData = UserManager.Instance.UserMissionData;
        long remain = (missionType == MissionType.Weekly ? userMissionData.WeeklyResetTimestamp : userMissionData.DailyResetTimestamp) - TimeManager.Instance.GetCurrentTimeStamp();
        long day = remain / 86400;
        string time = $"{remain % 86400 / 3600:00}:{remain / 60 % 60:00}:{remain % 60:00}";
        resetText.text = StringManager.Instance.GetStringText("Msg_ResetRemain", day > 0 ? StringManager.Instance.GetStringText("Msg_DayTime", day, time) : time);
    }

    // 받을 수 있을 때만 (받기 버튼은 그때만 보이고, 상자는 안내)
    void Claim(MissionData _missionData)
    {
        if (!InGameMissionManager.Instance.CanClaim(_missionData))
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_NotYetClaim"));
            return;
        }
        PopupManager.Instance.ShowPopup<UIInGameRewardPopup>().ShowResult(InGameMissionManager.Instance.Claim(_missionData));
    }

    void OnDestroy()
    {
        InGameMissionManager.Instance.OnChangeMission -= Refresh;
    }
}
