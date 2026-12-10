using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 길드 보스 (시안 A) : 보스와 길드 주간 단계·체력, 단계 보상(도달한 단계는 눌러서 받음), 남은 도전·내 최고 피해, 길드원 기여 순위, 소탕(최고 기록 즉시)·도전
public class UIInGameGuildBossPopup : UIPopup
{
    [SerializeField] Button closeButton = null;
    [SerializeField] TMP_Text stageText = null;
    [SerializeField] Image gaugeImage = null;
    [SerializeField] TMP_Text gaugeText = null;
    // 단계 순서
    [SerializeField] Button[] stageButtons = null;
    [SerializeField] Image[] stageIconImages = null;
    [SerializeField] GameObject[] stageReadyObjects = null;
    [SerializeField] GameObject[] stageClaimedObjects = null;
    [SerializeField] TMP_Text triesText = null;
    [SerializeField] TMP_Text bestText = null;
    [SerializeField] UIInGameGuildBossRankItem rankOrigin = null;
    [SerializeField] Button sweepButton = null;
    [SerializeField] Button challengeButton = null;

    List<UIInGameGuildBossRankItem> rankItems = new();
    bool isSending = false;

    BackendGuild Guild => BackendManager.Instance.BackendGuild;

    public override void Init()
    {
        base.Init();
        closeButton.onClick.AddListener(OnClickBackButton);
        rankItems.Add(rankOrigin);
        for (int i = 0; i < stageButtons.Length; i++)
        {
            int stage = i;
            stageButtons[i].onClick.AddListener(() => Claim(stage));
        }
        sweepButton.onClick.AddListener(OnClickSweepButton);
        challengeButton.onClick.AddListener(OnClickChallengeButton);
        Guild.OnChangeGuild += Refresh;
    }

    public override void Setup()
    {
        base.Setup();
        Refresh();
    }

    void Refresh()
    {
        if (!gameObject.activeInHierarchy || Guild.MyGuild == null)
            return;

        StringManager stringManager = StringManager.Instance;
        double total = Guild.GuildBossDamage;
        int stage = BackendGuild.GetBossStage(total, out double remain, out double hp);
        stageText.text = stringManager.GetStringText("Msg_GuildBossStage", stage + 1);
        gaugeImage.fillAmount = (float)(remain / hp);
        gaugeText.text = $"{((BigDouble)remain).ToCurrencyString()} / {((BigDouble)hp).ToCurrencyString()}";
        RewardData[] rewards = DataManager.Instance.SystemData.Guild_Boss_Reward;
        for (int i = 0; i < stageButtons.Length; i++)
        {
            bool isReached = IsReached(i, total);
            stageIconImages[i].sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, ItemManager.Instance.GetItemData(rewards[i].DataId).Icon);
            stageReadyObjects[i].SetActive(isReached && !Guild.IsBossClaimed(i));
            stageClaimedObjects[i].SetActive(Guild.IsBossClaimed(i));
        }
        triesText.text = $"{Guild.BossTriesLeft} / {DataManager.Instance.SystemData.Guild_Boss_Daily}";
        bestText.text = ((BigDouble)Guild.BossBest).ToCurrencyString();

        List<GuildMember> members = Guild.Members.FindAll(x => x.Data != null && Guild.BossDamage(x.Data) > 0);
        members.Sort((a, b) => Guild.BossDamage(b.Data).CompareTo(Guild.BossDamage(a.Data)));
        while (rankItems.Count < members.Count)
            rankItems.Add(Instantiate(rankOrigin, rankOrigin.transform.parent));
        for (int i = 0; i < rankItems.Count; i++)
        {
            rankItems[i].gameObject.SetActive(i < members.Count);
            if (i < members.Count)
                rankItems[i].Setup(i + 1, members[i].Nickname, Guild.BossDamage(members[i].Data), Guild.BossDamage(members[0].Data), members[i].GamerInDate == UserManager.Instance.UserInfo.inDate);
        }
    }

    // 단계 _stage 의 체력까지 다 깎았는지
    static bool IsReached(int _stage, double _total)
    {
        double[] hps = DataManager.Instance.SystemData.Guild_Boss_Hp;
        double sum = 0;
        for (int i = 0; i <= _stage; i++)
            sum += hps[i];
        return _total >= sum;
    }

    void Claim(int _stage)
    {
        string errorKey = Guild.IsBossClaimed(_stage) ? "Msg_AlreadyClaimed" : !IsReached(_stage, Guild.GuildBossDamage) ? "Msg_GuildBossNotReached" : null;
        if (isSending)
            return;
        if (errorKey != null)
        {
            Toast(errorKey);
            return;
        }
        isSending = true;
        Guild.ClaimBossStage(_stage, _rewards =>
        {
            isSending = false;
            Refresh();
            PopupManager.Instance.ShowPopup<UIInGameRewardPopup>().ShowResult(_rewards);
        });
    }

    void OnClickSweepButton()
    {
        string errorKey = InGameManager.Instance.CurInGameType != InGameType.Stage_Normal ? "Msg_CannotInContent" : Guild.BossTriesLeft <= 0 ? "Msg_GuildBossNoTries" : Guild.BossBest <= 0 ? "Msg_GuildBossNoRecord" : null;
        if (isSending)
            return;
        if (errorKey != null)
        {
            Toast(errorKey);
            return;
        }
        isSending = true;
        double best = Guild.BossBest;
        Guild.UseBossTry();
        Guild.AddBossDamage(best, () =>
        {
            isSending = false;
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_GuildBossDamage", ((BigDouble)best).ToCurrencyString()));
        });
    }

    // 지금 전투를 멈추고 암전 중 보스 전투로
    void OnClickChallengeButton()
    {
        string errorKey = InGameManager.Instance.CurInGameType != InGameType.Stage_Normal ? "Msg_CannotMoveStage" : Guild.BossTriesLeft <= 0 ? "Msg_GuildBossNoTries" : null;
        if (errorKey != null)
        {
            Toast(errorKey);
            return;
        }
        PopupManager.Instance.CloseAllPopup();
        InGameManager.Instance.CurController.StopBattle();
        InGameCharacterManager.Instance.ReleaseAllMonsters();
        InGameManager.Instance.UIInGameScene.FadeInOut(() => InGameMapManager.Instance.MoveInGameStage(InGameType.GuildBoss));
    }

    static void Toast(string _key) => GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText(_key));

    void OnDestroy()
    {
        if (!BackendManager.IsDestroyed)
            Guild.OnChangeGuild -= Refresh;
    }
}
