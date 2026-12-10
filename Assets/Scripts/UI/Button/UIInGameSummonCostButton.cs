using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 뽑기 버튼 : 횟수, 소환권(충분하면) 또는 재화 아이콘·비용. 모자라면 누를 때 안내
public class UIInGameSummonCostButton : MonoBehaviour
{
    [SerializeField] Button button = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] Image iconImage = null;
    [SerializeField] TMP_Text costText = null;

    public Button Button => button;
    RewardData cost = null;

    public void Setup(SummonType _summonType, int _idx, int _multiple)
    {
        SystemData systemData = DataManager.Instance.SystemData;
        cost = systemData.GetSummonCost(_summonType, _idx, _multiple);
        nameText.text = StringManager.Instance.GetStringText("Name_SummonCount", systemData.GetSummonCount(_summonType, _idx, _multiple));
        iconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, ItemManager.Instance.GetItemData(cost.DataId).Icon);
        costText.text = cost.Count.ToCurrencyString();
    }

    // 모자라면 토스트
    public bool CheckCost()
    {
        bool isEnough = ItemManager.Instance.GetItemCount(cost.DataId) >= cost.Count;
        if (!isEnough)
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_NotEnoughSummonCost"));
        return isEnough;
    }
}
