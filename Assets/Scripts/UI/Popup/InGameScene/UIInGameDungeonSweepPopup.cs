using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 소탕 : 최고 클리어 단계를 1 ~ 보유 입장권 수만큼. 보상 = 1회 보상 x 횟수 (첫 항목을 복제), 소탕하면 입장권 횟수만큼 소모하고 결과 팝업
public class UIInGameDungeonSweepPopup : UIPopup
{
    [SerializeField] TMP_Text titleText = null;
    [SerializeField] TMP_Text stepText = null;
    [SerializeField] UIInGameRewardItem rewardOrigin = null;
    [SerializeField] TMP_Text perText = null;

    [Header("Count")]
    [SerializeField] Button minButton = null;
    [SerializeField] Button minusButton = null;
    [SerializeField] TMP_Text countText = null;
    [SerializeField] Button plusButton = null;
    [SerializeField] Button maxButton = null;

    [Header("Ticket")]
    [SerializeField] Image ticketIconImage = null;
    [SerializeField] TMP_Text ticketNameText = null;
    [SerializeField] TMP_Text ticketCountText = null;

    [SerializeField] Button cancelButton = null;
    [SerializeField] Button sweepButton = null;

    List<UIInGameRewardItem> rewardItems = new();
    WorldData worldData = null;
    DungeonData dungeonData = null;
    int count = 1;
    int maxCount = 1;

    public override void Init()
    {
        base.Init();
        rewardItems.Add(rewardOrigin);
        minButton.onClick.AddListener(() => SetCount(1));
        minusButton.onClick.AddListener(() => SetCount(count - 1));
        plusButton.onClick.AddListener(() => SetCount(count + 1));
        maxButton.onClick.AddListener(() => SetCount(maxCount));
        cancelButton.onClick.AddListener(OnClickBackButton);
        sweepButton.onClick.AddListener(OnClickSweepButton);
    }

    // _dungeonData : 최고 클리어 단계
    public void ShowSweep(WorldData _worldData, DungeonData _dungeonData)
    {
        worldData = _worldData;
        dungeonData = _dungeonData;
        StringManager stringManager = StringManager.Instance;
        titleText.text = stringManager.GetStringText("Msg_DungeonSweep", stringManager.GetStringText(worldData.TextCode_Name));
        stepText.text = stringManager.GetStringText("Msg_DungeonSweepStep", dungeonData.Step);
        ItemData ticketData = ItemManager.Instance.GetItemData(worldData.Goods_Id);
        ticketIconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, ticketData.Icon);
        ticketNameText.text = stringManager.GetStringText(ticketData.TextCode_Name);
        maxCount = (int)ItemManager.Instance.GetItemCount(worldData.Goods_Id);
        SetCount(1);
    }

    void SetCount(int _count)
    {
        count = Mathf.Clamp(_count, 1, maxCount);
        List<RewardData> rewards = GetRewards();
        while (rewardItems.Count < rewards.Count)
            rewardItems.Add(Instantiate(rewardOrigin, rewardOrigin.transform.parent));
        for (int i = 0; i < rewardItems.Count; i++)
        {
            rewardItems[i].gameObject.SetActive(i < rewards.Count);
            if (i < rewards.Count)
                rewardItems[i].Setup(rewards[i]);
        }
        StringManager stringManager = StringManager.Instance;
        perText.text = stringManager.GetStringText("Msg_DungeonSweepPer", dungeonData.Reward_Item_Value[0].ToCurrencyString(), count);
        countText.text = stringManager.GetStringText("Msg_SweepCount", count);
        ticketCountText.text = $"{count} / {maxCount}";
    }

    List<RewardData> GetRewards()
    {
        List<RewardData> rewards = dungeonData.GetRewards();
        foreach (RewardData reward in rewards)
            reward.Count *= count;
        return rewards;
    }

    void OnClickSweepButton()
    {
        List<RewardData> results = new();
        ItemManager.Instance.AddItems(GetRewards(), results);
        ItemManager.Instance.DropDungeonItems(dungeonData, count, results);
        ItemManager.Instance.UseItem(worldData.Goods_Id, count);
        PopupManager.Instance.ClosePopup(this);
        PopupManager.Instance.ShowPopup<UIInGameRewardPopup>().ShowResult(results);
    }
}
