using System;
using UnityEngine;

// 메인 캐릭터 스탯 합산 (기존 프로젝트 방식). 콘텐츠별 StatManagedData 에 출처 key 로 SetBuff/ReleaseBuff, 합은 BuffStatus.TotalStatus
// 전투력은 스탯이 바뀐 프레임 끝에 한 번 계산. 첫 계산(로딩 직후)은 기준값이라 알림 없음
public class InGameBuffManager : MonoBehaviour
{
    public static InGameBuffManager Instance { get; private set; }

    public MainCharacterStatus BuffStatus = new();
    public Action OnChangeStatus = null;

    public double CombatPower { get; private set; } = -1;
    public Action OnChangeCombatPower = null;
    bool isDirtyCombatPower = false;

    void Awake()
    {
        Instance = this;
    }

    public void Setup()
    {
        // 기본 스탯 = StatChart 의 Stat_Default_Value
        foreach (StatData statData in DataManager.Instance.StatData.Datas.Values)
        {
            BuffStatus.DefaultStatData.SetStatDetailData(statData.Stat_Type, "Default", statData.Stat_Default_Value);
            BuffStatus.ConvertStatDataToStatValue(statData.Stat_Type);
        }
    }

    public void SetBuff(StatManagedData _statData, StatType _statType, string _key, double _value)
    {
        _statData.SetStatDetailData(_statType, _key, _value);
        BuffStatus.ConvertStatDataToStatValue(_statType);
        isDirtyCombatPower = true;
        OnChangeStatus?.Invoke();
    }

    public void ReleaseBuff(StatManagedData _statData, StatType _statType, string _key)
    {
        _statData.RemoveStatDetailData(_statType, _key);
        BuffStatus.ConvertStatDataToStatValue(_statType);
        isDirtyCombatPower = true;
        OnChangeStatus?.Invoke();
    }

    // 인스펙터에서 TotalStatus 를 바꾸면 전투력 다시 계산
    void OnValidate() => isDirtyCombatPower = true;

    void LateUpdate()
    {
        if (!isDirtyCombatPower)
            return;

        isDirtyCombatPower = false;
        double combatPower = GetCombatPower();
        if (CombatPower >= 0 && combatPower != CombatPower)
            GameManager.Instance.UISystemScene.ShowCombatPowerMsgPanel(combatPower, combatPower - CombatPower);
        CombatPower = combatPower;
        OnChangeCombatPower?.Invoke();
    }

    // _statData 의 _key 값만 _value 로 바꿨을 때의 전투력 (계산 뒤 바로 되돌림)
    public double GetCombatPower(StatManagedData _statData, StatType _statType, string _key, double _value)
    {
        bool hasValue = _statData.TryGetStatDetailData(_statType, _key, out double prevValue);
        _statData.SetStatDetailData(_statType, _key, _value);
        BuffStatus.ConvertStatDataToStatValue(_statType);
        double combatPower = GetCombatPower();
        if (hasValue)
            _statData.SetStatDetailData(_statType, _key, prevValue);
        else
            _statData.RemoveStatDetailData(_statType, _key);
        BuffStatus.ConvertStatDataToStatValue(_statType);
        return combatPower;
    }

    // (공격력 + 체력) x 평균 속도 x 피해 증가 x 치명타 (기존 프로젝트 방식, 치명타 피해는 기본값을 뺀 만큼)
    public double GetCombatPower()
    {
        Status status = BuffStatus.TotalStatus;
        Status defaultStatus = BuffStatus.DefaultStatData.Status;
        double basePower = status.GetValue(StatType.Attack) + status.GetValue(StatType.Hp);
        return basePower * (status.GetValue(StatType.AttackSpeed) + status.GetValue(StatType.MoveSpeed)) * 0.5
            * (1 + status.Normal_Dmg_Per) * (1 + status.Boss_Dmg_Per) * (1 + status.Skill_Dmg_Per)
            * (1 + status.Cri_Per) * (1 + status.Cri_Per_2)
            * (1 + status.Cri_Dmg_Per - defaultStatus.Cri_Dmg_Per) * (1 + status.Cri_Dmg_Per_2 - defaultStatus.Cri_Dmg_Per_2);
    }
}
