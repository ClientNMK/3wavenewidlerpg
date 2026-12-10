using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 소환수 카드 : 그림, 이름, 역할, 배치된 열, 잠겨 있으면 어둡게 + 해금 조건, 선택 테두리
public class UIInGameSummonItem : MonoBehaviour
{
    // 1 근접, 2 방어, 3 원거리
    public static readonly Color[] RoleColors = { new(0.93f, 0.47f, 0.41f), new(0.44f, 0.64f, 1f), new(0.52f, 0.84f, 0.56f) };

    [SerializeField] Button button = null;
    [SerializeField] Image iconImage = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] TMP_Text roleText = null;
    [SerializeField] GameObject slotObject = null;
    [SerializeField] TMP_Text slotText = null;
    [SerializeField] GameObject lockObject = null;
    [SerializeField] TMP_Text lockText = null;
    [SerializeField] GameObject selectObject = null;

    public Button Button => button;
    public SummonCharacterData SummonData { get; private set; } = null;

    public void Setup(SummonCharacterData _summonData)
    {
        SummonData = _summonData;
        StringManager stringManager = StringManager.Instance;
        iconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, _summonData.Icon);
        nameText.text = stringManager.GetStringText(_summonData.TextCode_Name);
        roleText.text = stringManager.GetStringText($"Name_SummonRole_{(int)_summonData.Role}");
        roleText.color = RoleColors[(int)_summonData.Role - 1];
        lockText.text = stringManager.GetStringText("Msg_SummonOpenJob", InGameCharacterManager.Instance.GetSummonOpenJob(_summonData.Data_Id));
    }

    // _slot : 배치된 슬롯 (없으면 -1)
    public void Refresh(bool _isSelect, int _slot, bool _isLock)
    {
        selectObject.SetActive(_isSelect);
        slotObject.SetActive(_slot >= 0);
        slotText.text = StringManager.Instance.GetStringText("Msg_Rank", _slot + 1);
        lockObject.SetActive(_isLock);
    }
}
