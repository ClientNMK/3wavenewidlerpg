using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 유물 확률 정보의 유물 한 줄 : 아이콘, 이름, 레벨, 확률 (최대 레벨이면 그 표시)
public class UIInGameRelicRateItem : MonoBehaviour
{
    [SerializeField] Image iconImage = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] TMP_Text levelText = null;
    [SerializeField] TMP_Text rateText = null;

    public void Setup(int _relicId, string _rate)
    {
        ItemManager itemManager = ItemManager.Instance;
        int level = itemManager.GetRelicLevel(_relicId);
        RelicData data = itemManager.GetRelicData(_relicId, level);
        iconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, data.Icon);
        nameText.text = StringManager.Instance.GetStringText(data.TextCode_Name);
        levelText.text = $"Lv.{level}";
        rateText.text = _rate;
    }
}
