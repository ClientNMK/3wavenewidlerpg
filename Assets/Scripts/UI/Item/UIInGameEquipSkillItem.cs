using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 스킬 장착 슬롯 : 아이콘, 이름, 해제 버튼, 장착할 슬롯을 고르는 중이면 빛남
public class UIInGameEquipSkillItem : MonoBehaviour
{
    [SerializeField] Button button = null;
    [SerializeField] Button clearButton = null;
    [SerializeField] Image iconImage = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] GameObject selectObject = null;

    public Button Button => button;
    public Button ClearButton => clearButton;
    public int SlotNum { get; set; } = 0;
    // 빈 슬롯은 null
    public SkillData SkillData { get; private set; } = null;

    public void Setup(SkillData _skillData)
    {
        SkillData = _skillData;
        iconImage.gameObject.SetActive(_skillData != null);
        clearButton.gameObject.SetActive(_skillData != null);
        nameText.text = StringManager.Instance.GetStringText(_skillData != null ? _skillData.TextCode_Name : "Name_EmptySlot");
        if (_skillData != null)
            iconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, _skillData.Icon);
    }

    public void SetActiveSelectObject(bool _active)
    {
        selectObject.SetActive(_active);
    }
}
