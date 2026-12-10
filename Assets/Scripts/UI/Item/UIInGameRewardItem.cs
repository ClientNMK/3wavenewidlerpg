using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 보상 1개 : 재화 아이콘(Icon 아틀라스), 개수
public class UIInGameRewardItem : MonoBehaviour
{
    [SerializeField] Image iconImage = null;
    [SerializeField] TMP_Text countText = null;
    // 최초 클리어 표시 (던전 결과에만 있음)
    [SerializeField] GameObject firstClearObject = null;
    // 이름 (상점 패키지 구성품에만 있음)
    [SerializeField] TMP_Text nameText = null;

    public void Setup(RewardData _rewardData)
    {
        ItemData itemData = ItemManager.Instance.GetItemData(_rewardData.DataId);
        iconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, itemData.Icon);
        countText.text = _rewardData.Count.ToCurrencyString();
        if (nameText != null)
            nameText.text = StringManager.Instance.GetStringText(itemData.TextCode_Name);
    }

    public void SetActiveFirstClear(bool _active) => firstClearObject.SetActive(_active);
}
