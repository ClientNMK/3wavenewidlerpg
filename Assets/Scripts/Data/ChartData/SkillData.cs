using System;
using LitJson;

public enum SkillType
{
    Active = 1,
    Passive,
}

// 스킬 (스킬 Id 별 레벨 구간). 전직하면 얻음 (Open_Job : 필요한 전직 단계). 프리팹 : Resources/Prefabs/Skill/Skill_{Skill_Id:000}
// 피해 배율·보유 효과 = 레벨의 값, 강화 = Upgrade_Goods_Id 를 Upgrade_Goods_Value 개
[Serializable]
public class SkillData : LevelRangeData
{
    public int Skill_Id;
    public SkillType Skill_Type;
    public string TextCode_Name;
    public string TextCode_Desc;
    // Icon 아틀라스 스프라이트 이름
    public string Icon;
    public int Open_Job;
    public float Cool_Time;
    // 타겟이 이 거리 안이어야 사용
    public float Skill_Range;
    // 1타 피해 = 사용 캐릭터 공격력 x 피해 배율
    public double Damage_Rate;
    public double Damage_Rate_Increase_Value;
    public StatType Have_Stat_Id;
    public double Have_Stat_Value;
    public double Have_Stat_Increase_Value;
    public int Upgrade_Goods_Id;
    public double Upgrade_Goods_Value;
    public int Max_Level;

    public override void SetData(JsonData _jsonData)
    {
        base.SetData(_jsonData);
        Skill_Id = GameUtils.GameUtils.TryParse<int>("Skill_Id", _jsonData);
        Data_Id = Skill_Id * 10000 + Level_Start;
        Skill_Type = GameUtils.GameUtils.TryParse<SkillType>("Skill_Type", _jsonData);
        TextCode_Name = GameUtils.GameUtils.TryParse<string>("TextCode_Name", _jsonData);
        TextCode_Desc = GameUtils.GameUtils.TryParse<string>("TextCode_Desc", _jsonData);
        Icon = GameUtils.GameUtils.TryParse<string>("Icon", _jsonData);
        Open_Job = GameUtils.GameUtils.TryParse<int>("Open_Job", _jsonData);
        Cool_Time = GameUtils.GameUtils.TryParse<float>("Cool_Time", _jsonData);
        Skill_Range = GameUtils.GameUtils.TryParse<float>("Skill_Range", _jsonData);
        Damage_Rate = GameUtils.GameUtils.TryParse<double>("Damage_Rate", _jsonData);
        Damage_Rate_Increase_Value = GameUtils.GameUtils.TryParse<double>("Damage_Rate_Increase_Value", _jsonData);
        Have_Stat_Id = (StatType)GameUtils.GameUtils.TryParse<int>("Have_Stat_Id", _jsonData);
        Have_Stat_Value = GameUtils.GameUtils.TryParse<double>("Have_Stat_Value", _jsonData);
        Have_Stat_Increase_Value = GameUtils.GameUtils.TryParse<double>("Have_Stat_Increase_Value", _jsonData);
        Upgrade_Goods_Id = GameUtils.GameUtils.TryParse<int>("Upgrade_Goods_Id", _jsonData);
        Upgrade_Goods_Value = GameUtils.GameUtils.TryParse<double>("Upgrade_Goods_Value", _jsonData);
        Max_Level = GameUtils.GameUtils.TryParse<int>("Max_Level", _jsonData);
    }
}
