using System;
using LitJson;
using GameUtils;

public enum StatValueType
{
    Value,
    Percent,
}

// 키 컬럼 : Stat_Id (= StatType)
[Serializable]
public class StatData : ChartDataBase
{
    public StatType Stat_Type;
    public string TextCode_Name;
    public double Stat_Default_Value;
    public StatValueType Value_Type;
    public int Sort;
    public string Key;
    public string Icon;

    public override void SetData(JsonData _jsonData)
    {
        Data_Id = GameUtils.GameUtils.TryParse<int>("Stat_Id", _jsonData);
        Stat_Type = (StatType)Data_Id;
        TextCode_Name = GameUtils.GameUtils.TryParse<string>("TextCode_Name", _jsonData);
        Stat_Default_Value = GameUtils.GameUtils.TryParse<double>("Stat_Default_Value", _jsonData);
        Value_Type = GameUtils.GameUtils.TryParse<string>("Value_Type", _jsonData) == "Value" ? StatValueType.Value : StatValueType.Percent;
        Sort = GameUtils.GameUtils.TryParse<int>("Sort", _jsonData);
        Key = GameUtils.GameUtils.TryParse<string>("Key", _jsonData);
        Icon = GameUtils.GameUtils.TryParse<string>("Icon", _jsonData);
    }

    // UI 표시 (Percent : x100 + %)
    public string ToValueString(double _value)
    {
        return Value_Type == StatValueType.Percent ? (_value * 100).ToCurrencyString(true) : _value.ToCurrencyString();
    }
}
