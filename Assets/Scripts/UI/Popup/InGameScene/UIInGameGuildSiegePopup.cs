using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 길드 공성전 (시안 A) : 우리 길드(공격) vs 전투력이 비슷한 길드(방어), 목표, 오늘 남은 공격, 보상(승리·패배), 상대 변경·공격 시작
public class UIInGameGuildSiegePopup : UIPopup
{
    const int MyTeam = 0;
    const int EnemyTeam = 1;

    [SerializeField] Button closeButton = null;
    [SerializeField] TMP_Text triesText = null;
    // 우리, 상대
    [SerializeField] UIInGameGuildEmblem[] emblems = null;
    [SerializeField] TMP_Text[] nameTexts = null;
    [SerializeField] TMP_Text[] infoTexts = null;
    [SerializeField] TMP_Text goalText = null;
    // 승리, 패배
    [SerializeField] Image[] rewardIconImages = null;
    [SerializeField] TMP_Text[] rewardTexts = null;
    [SerializeField] TMP_Text pointText = null;
    [SerializeField] Button rematchButton = null;
    [SerializeField] Button attackButton = null;

    bool isLoading = false;

    BackendGuild Guild => BackendManager.Instance.BackendGuild;
    static StringManager Strings => StringManager.Instance;

    public override void Init()
    {
        base.Init();
        closeButton.onClick.AddListener(OnClickBackButton);
        rematchButton.onClick.AddListener(FindEnemy);
        attackButton.onClick.AddListener(OnClickAttackButton);
    }

    public override void Setup()
    {
        base.Setup();
        SystemData systemData = DataManager.Instance.SystemData;
        triesText.text = Strings.GetStringText("Msg_GuildSiegeTries", Guild.SiegeTriesLeft, systemData.Guild_Siege_Daily);
        goalText.text = Strings.GetStringText("Msg_GuildSiegeGoal", systemData.Guild_Siege_Time);
        for (int i = 0; i < rewardTexts.Length; i++)
        {
            RewardData reward = systemData.Guild_Siege_Reward[i];
            rewardIconImages[i].sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, ItemManager.Instance.GetItemData(reward.DataId).Icon);
            rewardTexts[i].text = ((BigDouble)reward.Count).ToCurrencyString();
        }
        pointText.text = Strings.GetStringText("Msg_GuildSiegePointDesc", systemData.Guild_Siege_Point);
        SetTeam(MyTeam, Guild.MyGuild, Guild.SiegeMembers);
        FindEnemy();
    }

    // 전투력 합 · 기사 수 · 소환수 수
    void SetTeam(int _team, GuildInfo _guild, List<GuildMemberData> _members)
    {
        double power = 0;
        int summonCount = 0;
        foreach (GuildMemberData data in _members)
        {
            power += data.Power;
            foreach (int summonId in data.Summons)
            {
                if (summonId > 0)
                    summonCount++;
            }
        }
        emblems[_team].gameObject.SetActive(true);
        emblems[_team].Setup(_guild.Flag, _guild.Symbol, _guild.Color);
        nameTexts[_team].text = _guild.Name;
        infoTexts[_team].text = Strings.GetStringText("Msg_GuildSiegeTeam", ((BigDouble)power).ToCurrencyString(), _members.Count, summonCount);
    }

    void FindEnemy()
    {
        if (isLoading)
            return;

        isLoading = true;
        emblems[EnemyTeam].gameObject.SetActive(false);
        nameTexts[EnemyTeam].text = "-";
        infoTexts[EnemyTeam].text = Strings.GetStringText("Msg_GuildSiegeFinding");
        Guild.FindSiegeEnemy(() =>
        {
            isLoading = false;
            if (!gameObject.activeInHierarchy)
                return;

            if (Guild.SiegeEnemy == null)
                infoTexts[EnemyTeam].text = Strings.GetStringText("Msg_GuildSiegeNoEnemy");
            else
                SetTeam(EnemyTeam, Guild.SiegeEnemy, Guild.SiegeEnemyMembers);
        });
    }

    // 지금 전투를 멈추고 암전 중 공성전으로
    void OnClickAttackButton()
    {
        if (isLoading)
            return;

        string errorKey = InGameManager.Instance.CurInGameType != InGameType.Stage_Normal ? "Msg_CannotMoveStage" : Guild.SiegeTriesLeft <= 0 ? "Msg_GuildSiegeNoTries" : Guild.SiegeEnemy == null || Guild.SiegeEnemyMembers.Count == 0 ? "Msg_GuildSiegeNoEnemy" : null;
        if (errorKey != null)
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(Strings.GetStringText(errorKey));
            return;
        }
        PopupManager.Instance.CloseAllPopup();
        InGameManager.Instance.CurController.StopBattle();
        InGameCharacterManager.Instance.ReleaseAllMonsters();
        InGameManager.Instance.UIInGameScene.FadeInOut(() => InGameMapManager.Instance.MoveInGameStage(InGameType.GuildSiege));
    }
}
