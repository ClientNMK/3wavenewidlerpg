using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 소환 확률 정보의 등급 한 줄 : 머리(등급 이름·확률·화살표)를 누르면 그 등급 장비 4종(아이콘·이름·확률)을 펼침
public class UIInGameSummonRateGrade : MonoBehaviour
{
    [SerializeField] Button button = null;
    [SerializeField] TMP_Text rateText = null;
    // 오른쪽(접힘) / 아래(펼침)
    [SerializeField] RectTransform arrowTransform = null;
    [SerializeField] GameObject itemsObject = null;
    [SerializeField] Image[] itemIconImages = null;
    [SerializeField] TMP_Text[] itemNameTexts = null;
    [SerializeField] TMP_Text[] itemRateTexts = null;

    public Button Button => button;

    // _itemRates : _datas 순 확률 (%)
    public void Setup(float _rate, List<EquipmentData> _datas, List<float> _itemRates, bool _isOpen)
    {
        rateText.text = _rate > 0f ? $"{_rate:0.###}%" : "-";
        arrowTransform.localRotation = Quaternion.Euler(0f, 0f, _isOpen ? 0f : 90f);
        itemsObject.SetActive(_isOpen);
        if (!_isOpen)
            return;

        for (int i = 0; i < itemIconImages.Length; i++)
        {
            itemIconImages[i].sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, _datas[i].Icon);
            itemNameTexts[i].text = StringManager.Instance.GetStringText(_datas[i].TextCode_Name);
            itemRateTexts[i].text = _itemRates[i] > 0f ? $"{_itemRates[i]:0.###}%" : "-";
        }
    }
}
