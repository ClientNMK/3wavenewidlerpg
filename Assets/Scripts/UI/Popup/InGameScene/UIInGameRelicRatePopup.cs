using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 유물 소환 확률 정보 : 유물 소환 종류마다 접고 펴는 줄 (종류가 늘면 줄도 늘어남, 첫 줄을 복제). 연 종류부터 펼침, 한 번에 한 종류
public class UIInGameRelicRatePopup : UIPopup
{
    [SerializeField] Button closeButton = null;
    [SerializeField] UIInGameRelicRateKind kindOrigin = null;

    readonly List<UIInGameRelicRateKind> kinds = new();
    readonly List<SummonType> types = new();
    // default : 모두 접힘
    SummonType openType = default;

    public override void Init()
    {
        base.Init();
        closeButton.onClick.AddListener(OnClickBackButton);
        foreach (SummonType type in ItemManager.Instance.GetRelicSummonTypes())
        {
            UIInGameRelicRateKind kind = kinds.Count == 0 ? kindOrigin : Instantiate(kindOrigin, kindOrigin.transform.parent);
            kind.Button.onClick.AddListener(() =>
            {
                openType = openType == type ? default : type;
                Refresh();
            });
            kinds.Add(kind);
            types.Add(type);
        }
    }

    public void Show(SummonType _type)
    {
        openType = _type;
        Refresh();
    }

    void Refresh()
    {
        for (int i = 0; i < kinds.Count; i++)
            kinds[i].Setup(types[i], types[i] == openType);
    }
}
