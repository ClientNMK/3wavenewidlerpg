using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 대전 탭 (시안 UI_PVP_Lobby) : 내 점수·순위·남은 도전과 편성(편성 변경 = 편성 팝업), 상대 3명(도전), 새로고침(하루 무료 횟수, 이후 비용).
// 열 때마다 BackendPvp.Enter (스냅샷 저장, 상대 목록, 순위). 도전하면 도전 1회·패배 보상을 저장한 뒤 암전 중 PVP 로.
// 팝업을 연 채 정산 시간(일 23:55 ~ 월 01:00)이 되면 다시 부르지 않고 도전·새로고침은 안내만
public class UIInGamePvpPopup_BattlePanel : UIPanel
{
    // 전직 단계(JobTier) 순서 (상단 프로필과 같은 그림, 상대 항목도 씀)
    [SerializeField] Sprite[] avatarSprites = null;
    [SerializeField] Sprite[] frameSprites = null;
    [SerializeField] Image avatarImage = null;
    [SerializeField] Image frameImage = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] TMP_Text powerText = null;
    [SerializeField] TMP_Text scoreText = null;
    [SerializeField] TMP_Text rankText = null;
    [SerializeField] TMP_Text triesText = null;
    [SerializeField] UIInGamePvpFormation myFormation = null;
    [SerializeField] Button formationButton = null;
    [SerializeField] Button refreshButton = null;
    [SerializeField] TMP_Text refreshText = null;
    // 유료 새로고침일 때 비용 아이콘
    [SerializeField] GameObject refreshCostObject = null;
    [SerializeField] UIInGamePvpOpponentItem[] opponentItems = null;

    BackendPvp Pvp => BackendManager.Instance.BackendPvp;

    public override void Init()
    {
        base.Init();
        formationButton.onClick.AddListener(() => PopupManager.Instance.ShowPopup<UIInGameFormationPopup>());
        refreshButton.onClick.AddListener(OnClickRefresh);
        for (int i = 0; i < opponentItems.Length; i++)
        {
            int idx = i;
            opponentItems[i].ChallengeButton.onClick.AddListener(() => OnClickChallenge(idx));
        }
        // 편성 팝업에서 바꾸면 내 편성 다시
        InGameCharacterManager.Instance.OnChangeSummon += RefreshMine;
        InGameSkillManager.Instance.OnChangePreset += RefreshMine;
        InGameSkillManager.Instance.OnEquipSkill += _ => RefreshMine();
        InGameSkillManager.Instance.OnUnequipSkill += _ => RefreshMine();
    }

    public override void Setup()
    {
        base.Setup();
        if (Pvp.IsSettling)
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_PvpSettling"));
            return;
        }

        GameManager.Instance.UISystemScene.ShowSmallLoadingPanel();
        Pvp.Enter(() =>
        {
            GameManager.Instance.UISystemScene.CloseSmallLoadingPanel();
            Refresh();
        });
    }

    void Refresh()
    {
        StringManager stringManager = StringManager.Instance;
        SystemData systemData = DataManager.Instance.SystemData;
        PvpData myData = Pvp.MyData;
        scoreText.text = myData.Score.ToString("N0");
        rankText.text = Pvp.Rank > 0 ? stringManager.GetStringText("Msg_RankOne", Pvp.Rank) : stringManager.GetStringText("Msg_RankNone");
        triesText.text = stringManager.GetStringText("Msg_PvpCount", Pvp.TriesLeft, systemData.Pvp_Daily);
        int freeLeft = Pvp.FreeRefreshesLeft;
        refreshCostObject.SetActive(freeLeft <= 0);
        refreshText.text = freeLeft > 0 ? stringManager.GetStringText("Msg_PvpRefreshFree", freeLeft) : systemData.Pvp_Refresh_Cost.Count.ToString("N0");
        for (int i = 0; i < opponentItems.Length; i++)
        {
            PvpData data = Pvp.Opponents[i];
            opponentItems[i].Setup(data, avatarSprites[data.JobTier], frameSprites[data.JobTier]);
        }
        RefreshMine();
    }

    // 내 정보·편성 (지금 스냅샷)
    void RefreshMine()
    {
        if (!gameObject.activeInHierarchy)
            return;

        PvpData myData = Pvp.MyData;
        myData.TakeSnapshot();
        avatarImage.sprite = avatarSprites[myData.JobTier];
        frameImage.sprite = frameSprites[myData.JobTier];
        nameText.text = myData.Nickname;
        powerText.text = StringManager.Instance.GetStringText("Msg_GuildPower", ((BigDouble)myData.Power).ToCurrencyString());
        myFormation.Setup(myData);
    }

    // 정산 시간·보스 도전·던전 중이거나 남은 도전이 없으면 안내
    void OnClickChallenge(int _idx)
    {
        string errorKey = Pvp.IsSettling ? "Msg_PvpSettling" : InGameManager.Instance.CurInGameType != InGameType.Stage_Normal ? "Msg_CannotMoveStage" : Pvp.TriesLeft <= 0 ? "Msg_PvpNoTries" : null;
        if (errorKey != null)
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText(errorKey));
            return;
        }

        GameManager.Instance.UISystemScene.ShowSmallLoadingPanel();
        Pvp.StartBattle(_idx, () =>
        {
            GameManager.Instance.UISystemScene.CloseSmallLoadingPanel();
            PopupManager.Instance.CloseAllPopup();
            InGameManager.Instance.UIInGameScene.FadeInOut(() => InGameMapManager.Instance.MoveInGameStage(InGameType.Pvp));
        });
    }

    // 정산 시간이거나 비용이 모자라면 안내
    void OnClickRefresh()
    {
        if (Pvp.IsSettling)
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_PvpSettling"));
            return;
        }

        GameManager.Instance.UISystemScene.ShowSmallLoadingPanel();
        bool isStarted = Pvp.Refresh(() =>
        {
            GameManager.Instance.UISystemScene.CloseSmallLoadingPanel();
            Refresh();
        });
        if (isStarted)
            return;

        GameManager.Instance.UISystemScene.CloseSmallLoadingPanel();
        GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_NotEnoughCost"));
    }
}
