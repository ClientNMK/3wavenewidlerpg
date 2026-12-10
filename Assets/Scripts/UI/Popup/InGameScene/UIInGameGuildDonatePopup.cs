using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 기부 : 골드 / 보석. 종류마다 비용, 보상(길드 코인, 길드 경험치), 오늘 남은 횟수
public class UIInGameGuildDonatePopup : UIPopup
{
    [SerializeField] Button closeButton = null;
    // 골드, 보석 순
    [SerializeField] TMP_Text[] costTexts = null;
    [SerializeField] TMP_Text[] rewardTexts = null;
    [SerializeField] TMP_Text[] countTexts = null;
    [SerializeField] Button[] donateButtons = null;

    bool isSending = false;

    BackendGuild Guild => BackendManager.Instance.BackendGuild;

    public override void Init()
    {
        base.Init();
        closeButton.onClick.AddListener(OnClickBackButton);
        for (int i = 0; i < donateButtons.Length; i++)
        {
            int type = i;
            donateButtons[i].onClick.AddListener(() => Donate(type));
        }
    }

    public override void Setup()
    {
        base.Setup();
        Refresh();
    }

    void Refresh()
    {
        SystemData systemData = DataManager.Instance.SystemData;
        StringManager stringManager = StringManager.Instance;
        for (int i = 0; i < donateButtons.Length; i++)
        {
            costTexts[i].text = ((BigDouble)systemData.Guild_Donate_Cost[i].Count).ToCurrencyString();
            rewardTexts[i].text = stringManager.GetStringText("Msg_GuildDonateReward", systemData.Guild_Donate_Reward[i][0], systemData.Guild_Donate_Reward[i][1]);
            countTexts[i].text = stringManager.GetStringText("Msg_GuildDonateCount", systemData.Guild_Donate_Daily - Guild.GetDonateCount(i), systemData.Guild_Donate_Daily);
        }
    }

    void Donate(int _type)
    {
        SystemData systemData = DataManager.Instance.SystemData;
        RewardData cost = systemData.Guild_Donate_Cost[_type];
        string errorKey = Guild.GetDonateCount(_type) >= systemData.Guild_Donate_Daily ? "Msg_GuildDonateDone"
            : ItemManager.Instance.GetItemCount(cost.DataId) < cost.Count ? "Msg_NotEnoughCost" : null;
        if (isSending)
            return;
        if (errorKey != null)
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText(errorKey));
            return;
        }

        isSending = true;
        Guild.Donate(_type, _rewards =>
        {
            isSending = false;
            Refresh();
            PopupManager.Instance.ShowPopup<UIInGameRewardPopup>().ShowResult(_rewards);
        });
    }
}
