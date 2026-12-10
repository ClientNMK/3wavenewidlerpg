using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 능력치 1줄 : 아이콘, 이름, 최종 값. % 스탯(Status.PerStats)이 붙는 스탯은 눌러서 기본 값과 % 들을 펼침
public class UIInGameUserInfoStatItem : MonoBehaviour
{
    [SerializeField] Button button = null;
    [SerializeField] Image iconImage = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] TMP_Text valueText = null;
    [SerializeField] RectTransform arrowTransform = null;
    [SerializeField] GameObject detailObject = null;
    [SerializeField] TMP_Text detailNameText = null;
    [SerializeField] TMP_Text detailValueText = null;

    public Button Button => button;
    StatData statData = null;
    StatType[] perStats = null;

    public void Setup(StatData _statData)
    {
        statData = _statData;
        Status.PerStats.TryGetValue(_statData.Stat_Type, out perStats);
        iconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, _statData.Icon);
        nameText.text = StringManager.Instance.GetStringText(_statData.TextCode_Name);
        arrowTransform.gameObject.SetActive(perStats != null);
        SetExpand(false);
    }

    public void Refresh()
    {
        Status status = InGameBuffManager.Instance.BuffStatus.TotalStatus;
        valueText.text = statData.ToValueString(status.GetValue(statData.Stat_Type));
        if (perStats == null)
            return;

        List<string> names = new() { StringManager.Instance.GetStringText("Msg_BaseStat", nameText.text) };
        List<string> values = new() { statData.ToValueString(status.GetStatusValue(statData.Stat_Type)) };
        foreach (StatType per in perStats)
        {
            StatData perData = DataManager.Instance.StatData.GetData((int)per);
            names.Add(StringManager.Instance.GetStringText(perData.TextCode_Name));
            values.Add(perData.ToValueString(status.GetValue(per)));
        }
        detailNameText.text = string.Join("\n", names);
        detailValueText.text = string.Join("\n", values);
    }

    public void ToggleExpand() => SetExpand(perStats != null && !detailObject.activeSelf);

    // 화살표 : 접힘 아래, 펼침 위
    void SetExpand(bool _expand)
    {
        detailObject.SetActive(_expand);
        arrowTransform.localEulerAngles = new Vector3(0f, 0f, _expand ? 90f : -90f);
    }
}
