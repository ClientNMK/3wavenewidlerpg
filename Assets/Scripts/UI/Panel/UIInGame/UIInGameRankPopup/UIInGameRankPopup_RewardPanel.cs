using System.Collections.Generic;
using UnityEngine;
using TMPro;

// 보상 탭 : 마지막으로 본 랭킹의 순위 구간별 보상 (콘솔 설정, 정산 후 우편으로 지급). 첫 줄을 복제
public class UIInGameRankPopup_RewardPanel : UIPanel
{
    [SerializeField] TMP_Text titleText = null;
    [SerializeField] UIInGameRankRewardItem itemOrigin = null;
    [SerializeField] GameObject emptyObject = null;

    List<UIInGameRankRewardItem> items = new();

    public override void Init()
    {
        base.Init();
        items.Add(itemOrigin);
    }

    public override void Setup()
    {
        base.Setup();
        RankType rankType = UIInGameRankPopup.CurRankType;
        titleText.text = StringManager.Instance.GetStringText("Msg_RankRewardTitle", StringManager.Instance.GetStringText($"Name_Rank_{rankType}"));
        GameManager.Instance.UISystemScene.ShowSmallLoadingPanel();
        BackendManager.Instance.BackendRank.GetRewards(rankType, rewards =>
        {
            GameManager.Instance.UISystemScene.CloseSmallLoadingPanel();
            for (int i = 0; i < Mathf.Max(rewards.Count, items.Count); i++)
            {
                if (i >= items.Count)
                    items.Add(Instantiate(itemOrigin, itemOrigin.transform.parent));
                items[i].gameObject.SetActive(i < rewards.Count);
                if (i < rewards.Count)
                    items[i].Setup(rewards[i]);
            }
            emptyObject.SetActive(rewards.Count == 0);
        });
    }
}
