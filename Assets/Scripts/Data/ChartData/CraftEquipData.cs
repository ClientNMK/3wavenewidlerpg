using System;
using LitJson;

// 대장간 제작 장비 종류 (Data_Id = 종류 = 칸 순서). Open_Level 제작 레벨에 칸이 열림.
// 장착 효과 = (Stat_Value + (레벨 - 1) x Stat_Increase_Value) x Grade_Multiple[등급 - 1], 아이콘은 등급 순
[Serializable]
public class CraftEquipData : ChartDataBase
{
    public string TextCode_Name;
    public int Open_Level;
    public StatType Stat_Id;
    public double Stat_Value;
    public double Stat_Increase_Value;
    public double[] Grade_Multiple;
    public string[] Icon;

    public override void SetData(JsonData _jsonData)
    {
        base.SetData(_jsonData);
        TextCode_Name = GameUtils.GameUtils.TryParse<string>("TextCode_Name", _jsonData);
        Open_Level = GameUtils.GameUtils.TryParse<int>("Open_Level", _jsonData);
        Stat_Id = (StatType)GameUtils.GameUtils.TryParse<int>("Stat_Id", _jsonData);
        Stat_Value = GameUtils.GameUtils.TryParse<double>("Stat_Value", _jsonData);
        Stat_Increase_Value = GameUtils.GameUtils.TryParse<double>("Stat_Increase_Value", _jsonData);
        Grade_Multiple = TryParseArray<double>("Grade_Multiple", _jsonData);
        Icon = TryParseArray<string>("Icon", _jsonData);
    }

    public double GetStat(CraftItem _item) => (Stat_Value + (_item.Level - 1) * Stat_Increase_Value) * Grade_Multiple[_item.Grade - 1];
}
