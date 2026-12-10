using System;
using System.Collections.Generic;
using UnityEngine;

public enum StatType
{
    None = 0,

    Attack = 1,
    Attack_Per,
    Awaken_Attack_Per,
    Equip_Attack_Per,
    Relic_Attack_Per,
    Level_Attack_Per,

    Hp = 201,
    Hp_Per,
    Awaken_Hp_Per,
    Equip_Hp_Per,
    Relic_Hp_Per,
    Level_Hp_Per,

    MoveSpeed = 501,
    MoveSpeed_Per,
    AttackSpeed,
    AttackSpeed_Per,

    // 치명타 1 이 터지면 x (1 + 치명타 피해 1), 치명타 1 확률이 100% 이상이면 치명타 2 도 판정해 x (1 + 치명타 피해 2) (CharacterBase.TakeDamage)
    Cri_Per = 601,
    Cri_Per_2,
    Cri_Dmg_Per = 651,
    Cri_Dmg_Per_2,

    Normal_Dmg_Per = 701,
    Boss_Dmg_Per,
    Skill_Dmg_Per,

    // 스테이지 처치 보상 증가 (ItemManager.DropStageItems)
    Gold_Per = 801,
    Exp_Per,

    // 소환수 공격력/체력 = 주인 값 x 비율, 속도 = 주인 기본 속도(% 제외) x (1 + %)
    Summon_Attack_Per = 901,
    Summon_Hp_Per,
    Summon_AttackSpeed_Per,
    Summon_MoveSpeed_Per,
    // 슬롯별 최대 마리 수 (쿨타임마다 모자란 만큼 소환). 슬롯 순서로 이어져 있어야 함
    Summon_Count_1,
    Summon_Count_2,
    Summon_Count_3,
    // 쿨타임 = 기본(초) x (1 - 감소%)
    Summon_CoolTime,
    Summon_CoolTime_Reduce_Per,
}

// 스탯 값 (기존 프로젝트 방식 : 스탯마다 필드라 인스펙터에서 바로 보고 고칠 수 있음). % 스탯은 0.1 = 10%
[Serializable]
public class Status
{
    // 최종 값 = 값 x (1 + %1) x (1 + %2) ... (출처별 % 를 따로 곱함)
    public static readonly Dictionary<StatType, StatType[]> PerStats = new()
    {
        { StatType.Attack, new[] { StatType.Attack_Per, StatType.Awaken_Attack_Per, StatType.Equip_Attack_Per, StatType.Relic_Attack_Per, StatType.Level_Attack_Per } },
        { StatType.Hp, new[] { StatType.Hp_Per, StatType.Awaken_Hp_Per, StatType.Equip_Hp_Per, StatType.Relic_Hp_Per, StatType.Level_Hp_Per } },
        { StatType.MoveSpeed, new[] { StatType.MoveSpeed_Per } },
        { StatType.AttackSpeed, new[] { StatType.AttackSpeed_Per } },
    };

    [Header("------ Attack ------")]
    public double Attack;
    public double Attack_Per;
    public double Awaken_Attack_Per;
    public double Equip_Attack_Per;
    public double Relic_Attack_Per;
    public double Level_Attack_Per;

    [Header("------ Hp ------")]
    public double Hp;
    public double Hp_Per;
    public double Awaken_Hp_Per;
    public double Equip_Hp_Per;
    public double Relic_Hp_Per;
    public double Level_Hp_Per;

    [Header("------ Speed ------")]
    public double MoveSpeed;
    public double MoveSpeed_Per;
    public double AttackSpeed;
    public double AttackSpeed_Per;

    [Header("------ Critical ------")]
    public double Cri_Per;
    public double Cri_Per_2;
    public double Cri_Dmg_Per;
    public double Cri_Dmg_Per_2;

    [Header("------ Damage ------")]
    public double Normal_Dmg_Per;
    public double Boss_Dmg_Per;
    public double Skill_Dmg_Per;

    [Header("------ Reward ------")]
    public double Gold_Per;
    public double Exp_Per;

    [Header("------ Summon ------")]
    public double Summon_Attack_Per;
    public double Summon_Hp_Per;
    public double Summon_AttackSpeed_Per;
    public double Summon_MoveSpeed_Per;
    public double Summon_Count_1;
    public double Summon_Count_2;
    public double Summon_Count_3;
    public double Summon_CoolTime;
    public double Summon_CoolTime_Reduce_Per;
    public void SetupStatusValue(StatType _statType, double _value) => GetField(_statType) = _value;

    // % 미적용 값
    public double GetStatusValue(StatType _statType) => GetField(_statType);

    // 최종 값 (PerStats 의 % 적용)
    public double GetValue(StatType _statType)
    {
        double value = GetStatusValue(_statType);
        if (PerStats.TryGetValue(_statType, out StatType[] pers))
        {
            foreach (StatType per in pers)
                value *= 1 + GetStatusValue(per);
        }
        return value;
    }

    ref double GetField(StatType _statType)
    {
        switch (_statType)
        {
            case StatType.Attack: return ref Attack;
            case StatType.Attack_Per: return ref Attack_Per;
            case StatType.Awaken_Attack_Per: return ref Awaken_Attack_Per;
            case StatType.Equip_Attack_Per: return ref Equip_Attack_Per;
            case StatType.Relic_Attack_Per: return ref Relic_Attack_Per;
            case StatType.Level_Attack_Per: return ref Level_Attack_Per;
            case StatType.Hp: return ref Hp;
            case StatType.Hp_Per: return ref Hp_Per;
            case StatType.Awaken_Hp_Per: return ref Awaken_Hp_Per;
            case StatType.Equip_Hp_Per: return ref Equip_Hp_Per;
            case StatType.Relic_Hp_Per: return ref Relic_Hp_Per;
            case StatType.Level_Hp_Per: return ref Level_Hp_Per;
            case StatType.MoveSpeed: return ref MoveSpeed;
            case StatType.MoveSpeed_Per: return ref MoveSpeed_Per;
            case StatType.AttackSpeed: return ref AttackSpeed;
            case StatType.AttackSpeed_Per: return ref AttackSpeed_Per;
            case StatType.Cri_Per: return ref Cri_Per;
            case StatType.Cri_Per_2: return ref Cri_Per_2;
            case StatType.Cri_Dmg_Per: return ref Cri_Dmg_Per;
            case StatType.Cri_Dmg_Per_2: return ref Cri_Dmg_Per_2;
            case StatType.Normal_Dmg_Per: return ref Normal_Dmg_Per;
            case StatType.Boss_Dmg_Per: return ref Boss_Dmg_Per;
            case StatType.Skill_Dmg_Per: return ref Skill_Dmg_Per;
            case StatType.Gold_Per: return ref Gold_Per;
            case StatType.Exp_Per: return ref Exp_Per;
            case StatType.Summon_Attack_Per: return ref Summon_Attack_Per;
            case StatType.Summon_Hp_Per: return ref Summon_Hp_Per;
            case StatType.Summon_AttackSpeed_Per: return ref Summon_AttackSpeed_Per;
            case StatType.Summon_MoveSpeed_Per: return ref Summon_MoveSpeed_Per;
            case StatType.Summon_Count_1: return ref Summon_Count_1;
            case StatType.Summon_Count_2: return ref Summon_Count_2;
            case StatType.Summon_Count_3: return ref Summon_Count_3;
            case StatType.Summon_CoolTime: return ref Summon_CoolTime;
            case StatType.Summon_CoolTime_Reduce_Per: return ref Summon_CoolTime_Reduce_Per;
            default: throw new ArgumentOutOfRangeException(nameof(_statType));
        }
    }
}

// 콘텐츠 하나의 스탯 : 스탯별 출처(key) 값과 그 합(Status, 인스펙터 표시)
[Serializable]
public class StatManagedData
{
    public Status Status = new();
    Dictionary<StatType, Dictionary<string, double>> dicStatListDatas = new();

    public void SetStatDetailData(StatType _statType, string _key, double _value)
    {
        if (!dicStatListDatas.TryGetValue(_statType, out Dictionary<string, double> values))
            dicStatListDatas[_statType] = values = new Dictionary<string, double>();
        values[_key] = _value;
        Refresh(_statType, values);
    }

    public void RemoveStatDetailData(StatType _statType, string _key)
    {
        if (dicStatListDatas.TryGetValue(_statType, out Dictionary<string, double> values) && values.Remove(_key))
            Refresh(_statType, values);
    }

    public bool TryGetStatDetailData(StatType _statType, string _key, out double _value)
    {
        _value = 0;
        return dicStatListDatas.TryGetValue(_statType, out Dictionary<string, double> values) && values.TryGetValue(_key, out _value);
    }

    public double GetValue(StatType _statType) => Status.GetStatusValue(_statType);

    void Refresh(StatType _statType, Dictionary<string, double> _values)
    {
        double total = 0;
        foreach (double value in _values.Values)
            total += value;
        Status.SetupStatusValue(_statType, total);
    }
}
