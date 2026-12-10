using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 대장간 제작 장비 칸 : 종류 이름, 장비(등급색 테두리·배경, 아이콘, 등급, 레벨) 또는 빈 칸, 잠겼으면 열리는 제작 레벨
public class UIInGameCraftSlot : MonoBehaviour
{
    static readonly Color EmptyColor = new(0.35f, 0.31f, 0.43f);

    [SerializeField] Image bgImage = null;
    [SerializeField] Image frameImage = null;
    [SerializeField] Image iconImage = null;
    [SerializeField] TMP_Text kindText = null;
    [SerializeField] TMP_Text gradeText = null;
    [SerializeField] TMP_Text levelText = null;
    [SerializeField] GameObject lockObject = null;
    [SerializeField] TMP_Text lockText = null;

    public void Setup(CraftItem _item, bool _isOpen)
    {
        CraftEquipData data = DataManager.Instance.CraftEquipData.GetData(_item.Kind);
        StringManager stringManager = StringManager.Instance;
        bool hasItem = _isOpen && _item.Grade > 0;
        Color color = hasItem ? UIInGameEquipmentItem.GradeColors[_item.Grade - 1] : EmptyColor;
        kindText.text = stringManager.GetStringText(data.TextCode_Name);
        bgImage.color = new Color(color.r, color.g, color.b, hasItem ? 1f : 0.4f);
        frameImage.color = color;
        lockObject.SetActive(!_isOpen);
        if (!_isOpen)
            lockText.text = stringManager.GetStringText("Msg_CraftOpenLevel", data.Open_Level);
        iconImage.gameObject.SetActive(hasItem);
        gradeText.gameObject.SetActive(hasItem);
        levelText.gameObject.SetActive(hasItem);
        if (!hasItem)
            return;

        iconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, data.Icon[_item.Grade - 1]);
        gradeText.text = stringManager.GetStringText($"Name_EquipGrade_{_item.Grade}");
        gradeText.color = color;
        levelText.text = $"Lv.{_item.Level}";
    }
}
