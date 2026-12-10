using System;
using LitJson;

// 뽑기 종류 (기존 프로젝트 번호)
public enum SummonType
{
    Weapon = 1,
    Armor,
    Helmet,
    Gloves,
    Shoes,
    Relic = 11,
    AdvancedRelic,
}

// 뽑기 소환 레벨. 누적 소환 횟수가 Exp_Start 이상이면 그 레벨, 레벨이 오를 때 보상
[Serializable]
public class SummonData : ChartDataBase
{
    public SummonType Summon_Type;
    public int Summon_Level;
    public double Exp_Start;
    public double Exp_End;
    public int Reward_Id;
    public double Reward_Value;

    public override void SetData(JsonData _jsonData)
    {
        Summon_Type = (SummonType)GameUtils.GameUtils.TryParse<int>("Summon_Type", _jsonData);
        Summon_Level = GameUtils.GameUtils.TryParse<int>("Summon_Level", _jsonData);
        Data_Id = (int)Summon_Type * 1000 + Summon_Level;
        Exp_Start = GameUtils.GameUtils.TryParse<double>("Exp_Start", _jsonData);
        Exp_End = GameUtils.GameUtils.TryParse<double>("Exp_End", _jsonData);
        Reward_Id = GameUtils.GameUtils.TryParse<int>("Reward_Id", _jsonData);
        Reward_Value = GameUtils.GameUtils.TryParse<double>("Reward_Value", _jsonData);
    }
}
