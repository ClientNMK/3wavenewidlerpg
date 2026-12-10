using System;
using LitJson;

// 뽑기 소환 레벨별 확률 (Rate : %, 같은 Summon_Type/Level 끼리 합 100)
[Serializable]
public class SummonRateData : ChartDataBase
{
    public SummonType Summon_Type;
    public int Level;
    // 나오는 것 (유물 Id)
    public int Item_Id;
    public float Rate;

    public override void SetData(JsonData _jsonData)
    {
        Summon_Type = (SummonType)GameUtils.GameUtils.TryParse<int>("Summon_Type", _jsonData);
        Level = GameUtils.GameUtils.TryParse<int>("Level", _jsonData);
        Item_Id = GameUtils.GameUtils.TryParse<int>("Data_Id", _jsonData);
        Data_Id = ((int)Summon_Type * 1000 + Level) * 10000 + Item_Id;
        Rate = GameUtils.GameUtils.TryParse<float>("Rate", _jsonData);
    }
}
