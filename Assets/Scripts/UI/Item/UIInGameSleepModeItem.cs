using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 절전 중 얻은 아이템 1줄 : 아이콘, 이름, 누적 개수
public class UIInGameSleepModeItem : MonoBehaviour
{
    [SerializeField] Image iconImage = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] TMP_Text countText = null;

    double count = 0;

    public void Setup(ItemData _itemData)
    {
        iconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, _itemData.Icon);
        nameText.text = StringManager.Instance.GetStringText(_itemData.TextCode_Name);
        count = 0;
        gameObject.SetActive(true);
    }

    public void AddCount(double _addValue)
    {
        count += _addValue;
        countText.text = $"+{count.ToCurrencyString()}";
    }
}
