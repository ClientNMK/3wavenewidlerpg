using System;
using LitJson;

// 캐릭터 레벨업 (레벨 구간). 레벨 L → L+1 비용 = 경험치, 레벨업마다 스탯 포인트
[Serializable]
public class CharLevelData : LevelRangeData
{
    public int LevelUp_Goods_Id;
    public double LevelUp_Goods_Value;
    public double LevelUp_Goods_Increase_Value;
    public int LevelUp_Reward_Stat_Point;
    public int Max_Level;

    public override void SetData(JsonData _jsonData)
    {
        base.SetData(_jsonData);
        Data_Id = GameUtils.GameUtils.TryParse<int>("Level_Id", _jsonData);
        LevelUp_Goods_Id = GameUtils.GameUtils.TryParse<int>("LevelUp_Goods_Id", _jsonData);
        LevelUp_Goods_Value = GameUtils.GameUtils.TryParse<double>("LevelUp_Goods_Value", _jsonData);
        LevelUp_Goods_Increase_Value = GameUtils.GameUtils.TryParse<double>("LevelUp_Goods_Increase_Value", _jsonData);
        LevelUp_Reward_Stat_Point = GameUtils.GameUtils.TryParse<int>("LevelUp_Reward_Stat_Point", _jsonData);
        Max_Level = GameUtils.GameUtils.TryParse<int>("Max_Level", _jsonData);
    }
}
