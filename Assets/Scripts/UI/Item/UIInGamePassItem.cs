using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 패스 단계 1줄 : 목표, 무료·프리미엄 보상 (받았으면 체크, 프리미엄 미구매면 자물쇠), 받기 / 진행 중 / 완료
public class UIInGamePassItem : MonoBehaviour
{
    [SerializeField] TMP_Text goalText = null;
    [SerializeField] Image freeIconImage = null;
    [SerializeField] TMP_Text freeCountText = null;
    [SerializeField] GameObject freeClaimedObject = null;
    [SerializeField] Image premiumIconImage = null;
    [SerializeField] TMP_Text premiumCountText = null;
    [SerializeField] GameObject premiumClaimedObject = null;
    [SerializeField] GameObject premiumLockObject = null;
    [SerializeField] Button claimButton = null;
    [SerializeField] GameObject readyObject = null;
    [SerializeField] GameObject progressObject = null;
    [SerializeField] GameObject doneObject = null;

    public Button ClaimButton => claimButton;
    public PassData PassData { get; private set; }

    public void Setup(PassData _passData)
    {
        PassData = _passData;
        InGameMissionManager missionManager = InGameMissionManager.Instance;
        ItemManager itemManager = ItemManager.Instance;
        int claims = missionManager.GetPassClaims(_passData);
        bool isPremium = missionManager.IsPremium(_passData.Pass_Type);
        bool canClaim = missionManager.CanClaimPass(_passData);
        bool isReached = missionManager.GetPassProgress(_passData.Pass_Type) >= _passData.Goal;
        goalText.text = GetGoalText(_passData);
        freeIconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, itemManager.GetItemData(_passData.Free_Reward_Id).Icon);
        freeCountText.text = _passData.Free_Reward_Value.ToCurrencyString();
        freeClaimedObject.SetActive((claims & UserPassData.FreeClaimed) != 0);
        premiumIconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, itemManager.GetItemData(_passData.Premium_Reward_Id).Icon);
        premiumCountText.text = _passData.Premium_Reward_Value.ToCurrencyString();
        premiumClaimedObject.SetActive((claims & UserPassData.PremiumClaimed) != 0);
        premiumLockObject.SetActive(!isPremium);
        readyObject.SetActive(canClaim);
        claimButton.gameObject.SetActive(canClaim);
        progressObject.SetActive(!isReached);
        doneObject.SetActive(isReached && !canClaim);
    }

    // 스테이지 "2-15", 레벨 "Lv.20", 접속 "12일"
    public static string GetGoalText(PassData _passData)
    {
        if (_passData.Pass_Type == PassType.Stage)
        {
            StageData stageData = DataManager.Instance.StageData.GetData(_passData.Goal);
            return $"{stageData.World_Id}-{stageData.Stage_Number}";
        }
        return _passData.Pass_Type == PassType.Level ? $"Lv.{_passData.Goal}" : StringManager.Instance.GetStringText("Msg_LoginDay", _passData.Goal);
    }
}
