using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 스킬 카드 : 아이콘, 이름, 레벨, 장착 표시, 미보유(전직 전)면 어둡게 + 획득 조건, 선택 테두리
public class UIInGameSkillItem : MonoBehaviour
{
    [SerializeField] Button button = null;
    [SerializeField] Image iconImage = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] TMP_Text levelText = null;
    [SerializeField] GameObject equippedObject = null;
    [SerializeField] GameObject lockObject = null;
    [SerializeField] TMP_Text lockText = null;
    [SerializeField] GameObject selectObject = null;

    public Button Button => button;
    public SkillData SkillData { get; private set; } = null;

    public void Setup(SkillData _skillData)
    {
        SkillData = _skillData;
        iconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, _skillData.Icon);
        nameText.text = StringManager.Instance.GetStringText(_skillData.TextCode_Name);
        lockText.text = string.Format(StringManager.Instance.GetStringText("Msg_SkillOpenJob"), _skillData.Open_Job);
    }

    public void Refresh(bool _isSelect, bool _isEquipped, bool _isLock, int _level)
    {
        levelText.text = $"Lv.{_level}";
        selectObject.SetActive(_isSelect);
        equippedObject.SetActive(_isEquipped);
        lockObject.SetActive(_isLock);
    }
}
