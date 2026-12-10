using UnityEngine;
using UnityEngine.UI;

// 유물 만렙 목표 칸 : 아이콘, 만렙이면 금테·체크, 아니면 흐린 아이콘과 레벨 게이지, 미획득이면 자물쇠
public class UIInGameRelicSlotItem : MonoBehaviour
{
    static readonly Color DimColor = new(0.45f, 0.45f, 0.5f);

    [SerializeField] Image iconImage = null;
    [SerializeField] Image gaugeImage = null;
    [SerializeField] GameObject maxObject = null;
    [SerializeField] GameObject lockObject = null;

    int relicId = 0;
    int maxLevel = 0;

    public void Setup(int _relicId)
    {
        relicId = _relicId;
        RelicData relicData = ItemManager.Instance.GetRelicData(_relicId, 0);
        maxLevel = relicData.Max_Level;
        iconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, relicData.Icon);
    }

    public void Refresh()
    {
        ItemManager itemManager = ItemManager.Instance;
        bool isMax = itemManager.IsMaxRelic(relicId);
        iconImage.color = isMax ? Color.white : DimColor;
        gaugeImage.fillAmount = (float)itemManager.GetRelicLevel(relicId) / maxLevel;
        maxObject.SetActive(isMax);
        lockObject.SetActive(!itemManager.IsOwnedRelic(relicId));
    }
}
