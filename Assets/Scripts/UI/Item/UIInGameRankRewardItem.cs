using UnityEngine;
using TMPro;

// 순위 구간 1줄 : "1위" / "2~3위", 보상 (첫 칸을 복제)
public class UIInGameRankRewardItem : MonoBehaviour
{
    [SerializeField] TMP_Text rangeText = null;
    [SerializeField] UIInGameRewardItem rewardOrigin = null;

    public void Setup(RankRewardData _data)
    {
        rangeText.text = _data.StartRank == _data.EndRank
            ? StringManager.Instance.GetStringText("Msg_RankOne", _data.StartRank)
            : StringManager.Instance.GetStringText("Msg_RankRange", _data.StartRank, _data.EndRank);

        Transform parent = rewardOrigin.transform.parent;
        for (int i = 0; i < Mathf.Max(_data.Rewards.Count, parent.childCount); i++)
        {
            if (i >= parent.childCount)
                Instantiate(rewardOrigin, parent);
            GameObject slot = parent.GetChild(i).gameObject;
            slot.SetActive(i < _data.Rewards.Count);
            if (i < _data.Rewards.Count)
                slot.GetComponent<UIInGameRewardItem>().Setup(_data.Rewards[i]);
        }
    }
}
