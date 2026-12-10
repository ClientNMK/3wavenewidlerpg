using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 장비 카드 : 등급색 테두리, 아이콘, 등급, 레벨, 장착 표시, 합성 게이지(여분 / Merge_Count), 미획득 가림, 선택 표시. 장착 슬롯은 장비가 없으면 비움
public class UIInGameEquipmentItem : MonoBehaviour
{
    // 1 일반 ~ 6 초월
    public static readonly Color[] GradeColors = { new(0.63f, 0.63f, 0.67f), new(0.45f, 0.8f, 0.45f), new(0.33f, 0.61f, 1f), new(0.73f, 0.45f, 1f), new(1f, 0.37f, 0.31f), new(1f, 0.84f, 0.36f) };

    [SerializeField] Button button = null;
    [SerializeField] Image frameImage = null;
    [SerializeField] GameObject contentObject = null;
    [SerializeField] Image iconImage = null;
    [SerializeField] TMP_Text gradeText = null;
    [SerializeField] TMP_Text levelText = null;
    [SerializeField] GameObject equipObject = null;
    [SerializeField] Image gaugeImage = null;
    [SerializeField] TMP_Text gaugeText = null;
    [SerializeField] GameObject lockObject = null;
    [SerializeField] GameObject selectObject = null;

    public Button Button => button;
    public EquipmentData EquipmentData { get; private set; }

    public void Setup(EquipmentData _data)
    {
        EquipmentData = _data;
        contentObject.SetActive(_data != null);
        if (_data == null)
            return;

        ItemManager itemManager = ItemManager.Instance;
        int level = itemManager.GetEquipmentLevel(_data.Data_Id);
        int count = itemManager.GetEquipmentCount(_data.Data_Id);
        frameImage.color = gradeText.color = GradeColors[_data.Grade - 1];
        gradeText.text = StringManager.Instance.GetStringText($"Name_EquipGrade_{_data.Grade}");
        iconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, _data.Icon);
        levelText.text = $"Lv.{level}";
        equipObject.SetActive(itemManager.GetEquipId(_data.Equip_Type) == _data.Data_Id);
        lockObject.SetActive(level == 0);
        gaugeImage.fillAmount = Mathf.Min(1f, (float)count / _data.Merge_Count);
        gaugeText.text = $"{count}/{_data.Merge_Count}";
    }

    public void SetSelected(bool _selected) => selectObject.SetActive(_selected);
}
