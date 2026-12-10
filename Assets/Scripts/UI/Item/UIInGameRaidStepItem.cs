using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 레이드 탭 단계 1줄 (시안 Raid_Tab) : 단계·추천 스테이지, 상태(클리어 체크+글자 / 선택 금테+표 / 잠김 자물쇠+이유), 클리어 보상
public class UIInGameRaidStepItem : MonoBehaviour
{
    [SerializeField] Button button = null;
    [SerializeField] TMP_Text stepText = null;
    [SerializeField] TMP_Text stageText = null;
    [SerializeField] GameObject clearObject = null;
    [SerializeField] GameObject pickObject = null;
    [SerializeField] GameObject lockObject = null;
    [SerializeField] TMP_Text lockText = null;
    [SerializeField] UIInGameRewardItem[] rewardItems = null;

    public Button Button => button;
    public DungeonData DungeonData { get; private set; }
    // 잠긴 이유 (열려 있으면 null)
    public string LockText { get; private set; }

    public void Setup(DungeonData _dungeonData)
    {
        DungeonData = _dungeonData;
        StringManager stringManager = StringManager.Instance;
        int stage = _dungeonData.Recommended_Stage;
        stepText.text = stringManager.GetStringText("Msg_DungeonStep", _dungeonData.Step);
        stageText.text = stringManager.GetStringText("Msg_RaidRecommend", $"{(stage - 1) / 25 + 1}-{(stage - 1) % 25 + 1}");
        var rewards = _dungeonData.GetRewards();
        for (int i = 0; i < rewardItems.Length; i++)
        {
            rewardItems[i].gameObject.SetActive(i < rewards.Count);
            if (i < rewards.Count)
                rewardItems[i].Setup(rewards[i]);
        }
    }

    public void Refresh(bool _isPicked)
    {
        LockText = RaidManager.GetStepLockText(DungeonData.Step);
        bool isClear = DungeonData.Step <= UserManager.Instance.UserDungeonData.GetStep(DungeonType.Raid);
        lockObject.SetActive(LockText != null);
        if (LockText != null)
            lockText.text = LockText;
        clearObject.SetActive(LockText == null && isClear && !_isPicked);
        pickObject.SetActive(_isPicked);
    }
}
