using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 하단 소환수 슬롯 : 살아 있는 수/최대 수. 하나도 없으면 초상화를 어둡게 하고 다음 소환까지 남은 초 표시
public class UIInGameSummonButton : MonoBehaviour
{
    static readonly Color DimColor = new Color(0.38f, 0.38f, 0.38f);

    [SerializeField] Image iconImage = null;
    [SerializeField] Image coolTimeImage = null;
    [SerializeField] TMP_Text coolTimeText = null;
    [SerializeField] TMP_Text countText = null;

    // 빈 슬롯은 null
    string summonKey = null;
    // 이 슬롯의 최대 수 스탯
    StatType countStat = StatType.None;

    // TODO : 소환수 차트 연동 시 소환수별 초상화 (지금은 슬롯에 둔 초상화를 켜고 끄기만)
    public void Setup(int _slot, int _summonId)
    {
        summonKey = _summonId > 0 ? InGameCharacterManager.GetSummonKey(_summonId) : null;
        countStat = StatType.Summon_Count_1 + _slot;
        iconImage.gameObject.SetActive(summonKey != null);
        coolTimeImage.enabled = false;
        coolTimeText.enabled = false;
        countText.enabled = false;
    }

    void LateUpdate()
    {
        if (summonKey == null)
            return;

        InGameCharacterManager characterManager = InGameCharacterManager.Instance;
        Status status = characterManager.MainCharacter.Status;
        int count = characterManager.GetSummonCount(summonKey);
        // 자동 소환이 꺼져 있으면 기다릴 소환이 없음
        bool isWait = count == 0 && characterManager.IsAutoSummon;
        iconImage.color = isWait ? DimColor : Color.white;
        coolTimeImage.enabled = isWait;
        coolTimeText.enabled = isWait;
        countText.enabled = !isWait;
        if (!isWait)
        {
            countText.SetText("{0}/{1}", count, (float)status.GetValue(countStat));
            return;
        }

        coolTimeImage.fillAmount = characterManager.SummonCoolTime / characterManager.SummonCoolTimeLength;
        coolTimeText.SetText("{0}", Mathf.CeilToInt(characterManager.SummonCoolTime));
    }
}
