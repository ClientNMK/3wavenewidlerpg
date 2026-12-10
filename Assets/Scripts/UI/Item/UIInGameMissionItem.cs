using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 미션 1줄 : 아이콘, 내용, 진행 게이지, 보상, 받기 / 진행 중 / 완료
public class UIInGameMissionItem : MonoBehaviour
{
    [SerializeField] Image iconImage = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] Image gaugeImage = null;
    [SerializeField] TMP_Text gaugeText = null;
    [SerializeField] Image rewardIconImage = null;
    [SerializeField] TMP_Text rewardText = null;
    [SerializeField] Button claimButton = null;
    // 받을 수 있으면 금테
    [SerializeField] GameObject readyObject = null;
    [SerializeField] GameObject progressObject = null;
    [SerializeField] GameObject doneObject = null;

    public Button ClaimButton => claimButton;
    public MissionData MissionData { get; private set; }

    public void Setup(MissionData _missionData)
    {
        MissionData = _missionData;
        InGameMissionManager missionManager = InGameMissionManager.Instance;
        int count = Mathf.Min(missionManager.GetCount(_missionData), _missionData.Goal);
        bool isClaimed = missionManager.IsClaimed(_missionData);
        bool canClaim = missionManager.CanClaim(_missionData);
        iconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, _missionData.Icon);
        nameText.text = StringManager.Instance.GetStringText(_missionData.TextCode_Name, _missionData.Goal.ToString("N0"));
        gaugeImage.fillAmount = (float)count / _missionData.Goal;
        gaugeText.text = $"{count:N0} / {_missionData.Goal:N0}";
        rewardIconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, ItemManager.Instance.GetItemData(_missionData.Reward_Id).Icon);
        rewardText.text = _missionData.Reward_Value.ToCurrencyString();
        readyObject.SetActive(canClaim);
        claimButton.gameObject.SetActive(canClaim);
        progressObject.SetActive(!canClaim && !isClaimed);
        doneObject.SetActive(isClaimed);
    }
}
