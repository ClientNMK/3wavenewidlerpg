using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 소환수 배치 슬롯 (1열 / 2열 / 3열) : 열 표시, 소환수 그림, 소환 수, 이름, 해제 버튼, 배치할 열을 고르는 중이면 빛남
public class UIInGameEquipSummonItem : MonoBehaviour
{
    [SerializeField] Button button = null;
    [SerializeField] Button clearButton = null;
    [SerializeField] TMP_Text rankText = null;
    [SerializeField] Image iconImage = null;
    [SerializeField] TMP_Text countText = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] GameObject selectObject = null;

    public Button Button => button;
    public Button ClearButton => clearButton;
    public int SlotNum { get; set; } = 0;
    // 빈 슬롯은 null
    public SummonCharacterData SummonData { get; private set; } = null;

    public void Setup(SummonCharacterData _summonData, int _count)
    {
        SummonData = _summonData;
        rankText.text = StringManager.Instance.GetStringText("Msg_Rank", SlotNum + 1);
        iconImage.gameObject.SetActive(_summonData != null);
        clearButton.gameObject.SetActive(_summonData != null);
        countText.gameObject.SetActive(_summonData != null);
        nameText.text = StringManager.Instance.GetStringText(_summonData != null ? _summonData.TextCode_Name : "Name_EmptySlot");
        if (_summonData == null)
            return;

        iconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, _summonData.Icon);
        countText.text = $"x{_count}";
    }

    public void SetActiveSelectObject(bool _active)
    {
        selectObject.SetActive(_active);
    }
}
