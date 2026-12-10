using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 완료 보상 상자 1칸 (게이지 위 Goal 위치) : 보상 아이콘·개수, 필요 완료 수, 받을 수 있으면 빛, 받았으면 체크
public class UIInGameMissionBonusItem : MonoBehaviour
{
    [SerializeField] Button button = null;
    [SerializeField] Image iconImage = null;
    [SerializeField] TMP_Text countText = null;
    [SerializeField] TMP_Text goalText = null;
    [SerializeField] GameObject readyObject = null;
    [SerializeField] GameObject claimedObject = null;

    public Button Button => button;
    public MissionData MissionData { get; private set; }

    // _maxGoal : 게이지 끝의 완료 수
    public void Setup(MissionData _missionData, int _maxGoal)
    {
        MissionData = _missionData;
        RectTransform rect = (RectTransform)transform;
        rect.anchorMin = rect.anchorMax = new Vector2((float)_missionData.Goal / _maxGoal, 0.5f);
        iconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, ItemManager.Instance.GetItemData(_missionData.Reward_Id).Icon);
        countText.text = _missionData.Reward_Value.ToCurrencyString();
        goalText.text = StringManager.Instance.GetStringText("Msg_MissionCount", _missionData.Goal);
        readyObject.SetActive(InGameMissionManager.Instance.CanClaim(_missionData));
        claimedObject.SetActive(InGameMissionManager.Instance.IsClaimed(_missionData));
    }
}
