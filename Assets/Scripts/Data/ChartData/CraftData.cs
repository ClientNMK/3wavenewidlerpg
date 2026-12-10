using System;
using LitJson;

// 대장간 제작 레벨 (Data_Id = Craft_Level). 누적 제작 횟수가 Exp_Start 이상이면 그 레벨.
// 그 레벨에서 만드는 장비의 레벨 범위, 등급 확률 (일반 ~ 초월, %)
[Serializable]
public class CraftData : ChartDataBase
{
    public int Craft_Level;
    public double Exp_Start;
    public double Exp_End;
    public int Item_Level_Min;
    public int Item_Level_Max;
    public double[] Grade_Rate;

    public override void SetData(JsonData _jsonData)
    {
        Craft_Level = GameUtils.GameUtils.TryParse<int>("Craft_Level", _jsonData);
        Data_Id = Craft_Level;
        Exp_Start = GameUtils.GameUtils.TryParse<double>("Exp_Start", _jsonData);
        Exp_End = GameUtils.GameUtils.TryParse<double>("Exp_End", _jsonData);
        Item_Level_Min = GameUtils.GameUtils.TryParse<int>("Item_Level_Min", _jsonData);
        Item_Level_Max = GameUtils.GameUtils.TryParse<int>("Item_Level_Max", _jsonData);
        Grade_Rate = TryParseArray<double>("Grade_Rate", _jsonData);
    }
}
