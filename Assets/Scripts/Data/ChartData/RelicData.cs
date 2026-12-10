using System;
using LitJson;

// 유물 (유물 Id 별 레벨 구간). 보유 효과 = 레벨의 Have_Stat 값, 강화 = 같은 유물 조각 Upgrade_Goods_Value 개, 종류마다 따로 소환
[Serializable]
public class RelicData : LevelRangeData
{
    public int Relic_Id;
    // 1 일반 유물, 2 고급 유물
    public int Relic_Type;
    public StatType Have_Stat_Id;
    public double Have_Stat_Value;
    public double Have_Stat_Increase_Value;
    public int Upgrade_Goods_Value;
    // Icon 아틀라스 스프라이트 이름
    public string Icon;
    public string TextCode_Name;
    // 1 일반, 2 고급
    public int Grade;
    public int Max_Level;

    public override void SetData(JsonData _jsonData)
    {
        base.SetData(_jsonData);
        Relic_Id = GameUtils.GameUtils.TryParse<int>("Data_Id", _jsonData);
        Data_Id = Relic_Id * 10000 + Level_Start;
        Relic_Type = GameUtils.GameUtils.TryParse<int>("Relic_Type", _jsonData);
        Have_Stat_Id = (StatType)GameUtils.GameUtils.TryParse<int>("Have_Stat_Id", _jsonData);
        Have_Stat_Value = GameUtils.GameUtils.TryParse<double>("Have_Stat_Value", _jsonData);
        Have_Stat_Increase_Value = GameUtils.GameUtils.TryParse<double>("Have_Stat_Increase_Value", _jsonData);
        Upgrade_Goods_Value = GameUtils.GameUtils.TryParse<int>("Upgrade_Goods_Value", _jsonData);
        Icon = GameUtils.GameUtils.TryParse<string>("Icon", _jsonData);
        TextCode_Name = GameUtils.GameUtils.TryParse<string>("TextCode_Name", _jsonData);
        Grade = GameUtils.GameUtils.TryParse<int>("Grade", _jsonData);
        Max_Level = GameUtils.GameUtils.TryParse<int>("Max_Level", _jsonData);
    }
}
