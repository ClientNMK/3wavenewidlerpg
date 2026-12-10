using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 던전 결과 : 클리어(보상, 최초 클리어 보상 표시) / 실패, 입장권 수, 나가기 · 다음 단계(클리어) · 재도전(실패).
// AutoTime 뒤 자동 도전 중이면 이어서 도전, 아니면 다음 단계를 할 수 있으면 다음 단계, 아니면 나가기. 화면을 눌러도 닫히지 않음
public class UIInGameDungeonResultPopup : UIPopup
{
    const float AutoTime = 3f;

    [SerializeField] TMP_Text labelText = null;
    [SerializeField] TMP_Text titleText = null;
    [SerializeField] TMP_Text descText = null;
    [SerializeField] GameObject rewardPanel = null;
    [SerializeField] UIInGameRewardItem rewardOrigin = null;
    // 실패 시 입장권 안내
    [SerializeField] GameObject ticketKeptText = null;
    [SerializeField] GameObject ticketPanel = null;
    [SerializeField] Image ticketIconImage = null;
    [SerializeField] TMP_Text ticketText = null;
    [SerializeField] Button leaveButton = null;
    [SerializeField] Button nextButton = null;
    [SerializeField] Button retryButton = null;
    [SerializeField] TMP_Text hintText = null;

    List<UIInGameRewardItem> rewardItems = new();
    // 다음 단계(클리어) 또는 재도전(실패)할 던전
    DungeonData challengeData = null;
    bool isClear = false;
    float autoTime = 0f;

    public override void Init()
    {
        base.Init();
        rewardItems.Add(rewardOrigin);
        leaveButton.onClick.AddListener(OnClickBackButton);
        nextButton.onClick.AddListener(OnClickChallengeButton);
        retryButton.onClick.AddListener(OnClickChallengeButton);
    }

    public void ShowResult(bool _isClear, DungeonData _dungeonData, List<RewardData> _rewards, List<RewardData> _firstClearRewards)
    {
        isClear = _isClear;
        StringManager stringManager = StringManager.Instance;
        WorldData worldData = InGameMapManager.Instance.WorldData;
        labelText.text = stringManager.GetStringText(_isClear ? "Name_RewardLabel" : "Name_DungeonFailLabel");
        titleText.text = stringManager.GetStringText(_isClear ? "Msg_RewardGet" : "Msg_DungeonFail");
        descText.text = $"{stringManager.GetStringText(worldData.TextCode_Name)}  {stringManager.GetStringText("Msg_DungeonStep", _dungeonData.Step)}";

        rewardPanel.SetActive(_isClear);
        int count = _rewards.Count + _firstClearRewards.Count;
        while (rewardItems.Count < count)
            rewardItems.Add(Instantiate(rewardOrigin, rewardOrigin.transform.parent));
        for (int i = 0; i < rewardItems.Count; i++)
        {
            rewardItems[i].gameObject.SetActive(i < count);
            if (i < count)
            {
                rewardItems[i].Setup(i < _rewards.Count ? _rewards[i] : _firstClearRewards[i - _rewards.Count]);
                rewardItems[i].SetActiveFirstClear(i >= _rewards.Count);
            }
        }

        // 입장권은 클리어할 때만 소모 (시련 던전은 입장권 없음)
        bool useTicket = worldData.Goods_Id > 0;
        double ticketCount = useTicket ? ItemManager.Instance.GetItemCount(worldData.Goods_Id) : 0;
        ticketPanel.SetActive(useTicket);
        ticketKeptText.SetActive(!_isClear && useTicket);
        if (useTicket)
        {
            ticketIconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, ItemManager.Instance.GetItemData(worldData.Goods_Id).Icon);
            ticketText.text = stringManager.GetStringText("Msg_DungeonTicket", ticketCount);
        }

        bool canChallenge = !useTicket || ticketCount >= 1;
        challengeData = _isClear ? DataManager.Instance.DungeonData.GetData(DungeonData.GetId(_dungeonData.Dungeon_Type, _dungeonData.Step + 1)) : _dungeonData;
        nextButton.gameObject.SetActive(_isClear && challengeData != null && canChallenge);
        retryButton.gameObject.SetActive(!_isClear && canChallenge);
        autoTime = AutoTime;
    }

    void Update()
    {
        autoTime -= Time.deltaTime;
        bool isAuto = UIInGameContentsSettingPopup.IsAutoChallenge;
        bool isNext = nextButton.gameObject.activeSelf;
        hintText.text = StringManager.Instance.GetStringText(isAuto ? "Msg_AutoChallengeContinue" : isNext ? "Msg_DungeonAutoNext" : "Msg_DungeonAutoLeave", Mathf.CeilToInt(autoTime));
        if (autoTime > 0f)
            return;

        if (isAuto)
        {
            if (!UIInGameContentsSettingPopup.ContinueAutoChallenge(isClear))
                OnClickBackButton();
        }
        else if (isNext)
            OnClickChallengeButton();
        else
            OnClickBackButton();
    }

    // 나가기 (뒤로 가기 포함) : 자동 도전을 멈추고 일반 스테이지로
    public override void OnClickBackButton()
    {
        UIInGameContentsSettingPopup.StopAutoChallenge();
        base.OnClickBackButton();
        InGameManager.Instance.UIInGameScene.FadeInOut(() => InGameMapManager.Instance.MoveInGameStage(InGameType.Stage_Normal));
    }

    void OnClickChallengeButton()
    {
        base.OnClickBackButton();
        InGameManager.Instance.UIInGameScene.FadeInOut(() => InGameMapManager.Instance.MoveInGameStage(InGameType.Dungeon, challengeData));
    }
}
