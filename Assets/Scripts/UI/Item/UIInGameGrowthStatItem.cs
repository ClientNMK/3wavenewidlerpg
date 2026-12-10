using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 성장 스탯 한 줄 (골드 강화, 스탯 강화) : 아이콘, 이름, 레벨, 현재 → 다음 값, 강화 버튼(비용), 잠금
public class UIInGameGrowthStatItem : MonoBehaviour
{
    [SerializeField] Image iconImage = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] TMP_Text levelText = null;
    [SerializeField] TMP_Text curValueText = null;
    [SerializeField] TMP_Text nextValueText = null;
    [SerializeField] UIButtonCtrl buttonCtrl = null;
    [SerializeField] TMP_Text costText = null;
    [SerializeField] GameObject lockObject = null;
    [SerializeField] TMP_Text lockText = null;
    [SerializeField] UIInGameGrowthEffect effect = null;

    public UIButtonCtrl UIButtonCtrl => buttonCtrl;
    public UIInGameGrowthEffect Effect => effect;
    // 골드 강화 Gold_Id / 스탯 강화 StatPoint_Id
    public int Id { get; set; } = 0;
    public StatData StatData { get; private set; } = null;
    // 못 올리는 이유 (잠금 > 최대 레벨 > 재화 부족). 올릴 수 있으면 null
    string blockText = null;

    public void SetStat(StatType _statType)
    {
        StatData = DataManager.Instance.StatData.GetData((int)_statType);
        iconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, StatData.Icon);
        nameText.text = StringManager.Instance.GetStringText(StatData.TextCode_Name);
    }

    // _count 레벨을 _cost 로 올릴 수 있음 (0 이면 _lackKey 재화 부족, _cost 는 1레벨 비용). _lockText 가 있으면 잠금
    public void Refresh(int _level, double _curValue, double _nextValue, int _count, double _cost, bool _isMax, string _lockText, string _lackKey)
    {
        levelText.text = $"Lv.{_level}";
        curValueText.text = StatData.ToValueString(_curValue);
        nextValueText.text = _isMax ? string.Empty : StatData.ToValueString(_nextValue);
        costText.text = _isMax ? "MAX" : _cost.ToCurrencyString();
        lockObject.SetActive(_lockText != null);
        lockText.text = _lockText;
        blockText = _lockText ?? (_isMax ? StringManager.Instance.GetStringText("Msg_MaxLevel") : _count > 0 ? null : StringManager.Instance.GetStringText(_lackKey));
    }

    // 못 올리면 이유를 토스트로
    public bool CheckUpgrade()
    {
        if (blockText != null)
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(blockText);
        return blockText == null;
    }
}
