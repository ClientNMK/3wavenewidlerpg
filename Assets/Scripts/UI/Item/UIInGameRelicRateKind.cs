using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 유물 확률 정보의 유물 종류 한 줄 : 머리(종류 이름·요약·화살표)를 누르면 그 종류 유물을 펼침 (유물 줄은 첫 줄을 복제).
// 최대 레벨이 아닌 유물이 같은 확률 (ItemManager.SummonItems)
public class UIInGameRelicRateKind : MonoBehaviour
{
    [SerializeField] Button button = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] TMP_Text summaryText = null;
    // 오른쪽(접힘) / 아래(펼침)
    [SerializeField] RectTransform arrowTransform = null;
    [SerializeField] GameObject itemsObject = null;
    [SerializeField] UIInGameRelicRateItem itemOrigin = null;

    readonly List<UIInGameRelicRateItem> items = new();

    public Button Button => button;

    public void Setup(SummonType _type, bool _isOpen)
    {
        ItemManager itemManager = ItemManager.Instance;
        StringManager stringManager = StringManager.Instance;
        List<int> relicIds = itemManager.GetRelicIds(_type).ToList();
        int restCount = relicIds.Count(x => !itemManager.IsMaxRelic(x));
        string rate = restCount > 0 ? (100f / restCount).ToString("0.##") : "-";
        nameText.text = stringManager.GetStringText($"Name_Summon_{(int)_type}");
        summaryText.text = !itemManager.IsOpenRelic(_type) ? stringManager.GetStringText("Msg_RelicRateLocked", stringManager.GetStringText($"Name_Summon_{(int)_type - 1}"))
            : restCount > 0 ? stringManager.GetStringText("Msg_RelicSummonRate", restCount, rate) : stringManager.GetStringText("Msg_RelicAllMaxLevel");
        arrowTransform.localRotation = Quaternion.Euler(0f, 0f, _isOpen ? 0f : 90f);
        itemsObject.SetActive(_isOpen);
        if (!_isOpen)
            return;

        if (items.Count == 0)
            items.Add(itemOrigin);
        while (items.Count < relicIds.Count)
            items.Add(Instantiate(itemOrigin, itemOrigin.transform.parent));
        for (int i = 0; i < items.Count; i++)
        {
            items[i].gameObject.SetActive(i < relicIds.Count);
            if (i < relicIds.Count)
                items[i].Setup(relicIds[i], itemManager.IsMaxRelic(relicIds[i]) ? stringManager.GetStringText("Name_MaxLevel") : $"{rate}%");
        }
    }
}
