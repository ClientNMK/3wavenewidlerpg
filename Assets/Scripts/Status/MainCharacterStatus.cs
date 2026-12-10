using System;
using UnityEngine;

// 메인 캐릭터 스탯 (기존 프로젝트 방식) : 콘텐츠별 스탯(StatManagedData)의 합 = TotalStatus
[Serializable]
public class MainCharacterStatus
{
    [Header("------ Stats ------")]
    public Status TotalStatus = new();

    [Header("------ Default Stats ------")]
    public StatManagedData DefaultStatData = new();

    [Header("------ Char Stats ------")]
    public StatManagedData GoldUpgradeStatData = new();
    public StatManagedData StatPointStatData = new();
    public StatManagedData JobStatData = new();

    [Header("------ EquipItem Stats ------")]
    public StatManagedData EquipItemStatData = new();

    [Header("------ Relic Stats ------")]
    public StatManagedData RelicStatData = new();

    [Header("------ Skill Stats ------")]
    public StatManagedData SkillStatData = new();

    public void ConvertStatDataToStatValue(StatType _statType)
    {
        double totalValue =
            DefaultStatData.GetValue(_statType) +
            GoldUpgradeStatData.GetValue(_statType) +
            StatPointStatData.GetValue(_statType) +
            JobStatData.GetValue(_statType) +
            EquipItemStatData.GetValue(_statType) +
            RelicStatData.GetValue(_statType) +
            SkillStatData.GetValue(_statType);
        TotalStatus.SetupStatusValue(_statType, totalValue);
    }
}
