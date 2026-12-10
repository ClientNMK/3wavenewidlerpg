using System;
using LitJson;

// 스탯 포인트 강화 (StatPoint_Id 별 레벨 구간). 비용 = 레벨당 Upgrade_Goods_Value 포인트
[Serializable]
public class StatPointData : LevelRangeData
{
    public int StatPoint_Id;
    public int Step;
    public StatType Upgrade_Stat_Id;
    public double Upgrade_Stat_Value;
    public double Upgrade_Stat_Increase_Value;
    public int Upgrade_Goods_Value;
    public int Open_CharLevel;
    public int Max_Level;

    public override void SetData(JsonData _jsonData)
    {
        base.SetData(_jsonData);
        StatPoint_Id = GameUtils.GameUtils.TryParse<int>("StatPoint_Id", _jsonData);
        Step = GameUtils.GameUtils.TryParse<int>("Step", _jsonData);
        Data_Id = StatPoint_Id * 10000 + Step;
        Upgrade_Stat_Id = (StatType)GameUtils.GameUtils.TryParse<int>("Upgrade_Stat_Id", _jsonData);
        Upgrade_Stat_Value = GameUtils.GameUtils.TryParse<double>("Upgrade_Stat_Value", _jsonData);
        Upgrade_Stat_Increase_Value = GameUtils.GameUtils.TryParse<double>("Upgrade_Stat_Increase_Value", _jsonData);
        Upgrade_Goods_Value = GameUtils.GameUtils.TryParse<int>("Upgrade_Goods_Value", _jsonData);
        Open_CharLevel = GameUtils.GameUtils.TryParse<int>("Open_CharLevel", _jsonData);
        Max_Level = GameUtils.GameUtils.TryParse<int>("Max_Level", _jsonData);
    }
}
