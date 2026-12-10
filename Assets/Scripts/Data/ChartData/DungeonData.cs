using System;
using System.Collections.Generic;
using LitJson;

// 던전 종류 (기존 번호). WorldChart 의 World_Id 와 같음
public enum DungeonType
{
    Gold = 1001,
    EquipStone,
    SkillStone,
    Accessory,
    Job = 2001,
    Raid = 3001,
}

// 던전 단계. 클리어(소탕 1회)마다 Drop_Rate 확률로 장신구 드랍, 등급 비율 Drop_Grade_Rate (일반 ~ 초월)
[Serializable]
public class DungeonData : ChartDataBase
{
    public DungeonType Dungeon_Type;
    public int Step;
    public int[] Monster_Id;
    public BigDouble[] Monster_Hp;
    public BigDouble[] Monster_Attack;
    public int[] Respawn;
    public float Limit_Time;
    public int[] Reward_Item_Id;
    public double[] Reward_Item_Value;
    public int[] FirstClear_Reward_Id;
    public double[] FirstClear_Reward_Value;
    public double Drop_Rate;
    public double[] Drop_Grade_Rate;
    public int Recommended_Stage;

    public override void SetData(JsonData _jsonData)
    {
        Dungeon_Type = (DungeonType)GameUtils.GameUtils.TryParse<int>("Dungeon_Type", _jsonData);
        Step = GameUtils.GameUtils.TryParse<int>("Step", _jsonData);
        Data_Id = GetId(Dungeon_Type, Step);
        Monster_Id = TryParseArray<int>("Monster_Id", _jsonData);
        Monster_Hp = TryParseArray<BigDouble>("Monster_Hp", _jsonData);
        Monster_Attack = TryParseArray<BigDouble>("Monster_Attack", _jsonData);
        Respawn = TryParseArray<int>("Respawn", _jsonData);
        Limit_Time = GameUtils.GameUtils.TryParse<float>("Limit_Time", _jsonData);
        Reward_Item_Id = TryParseArray<int>("Reward_Item_Id", _jsonData);
        Reward_Item_Value = TryParseArray<double>("Reward_Item_Value", _jsonData);
        FirstClear_Reward_Id = TryParseArray<int>("FirstClear_Reward_Id", _jsonData);
        FirstClear_Reward_Value = TryParseArray<double>("FirstClear_Reward_Value", _jsonData);
        Drop_Rate = GameUtils.GameUtils.TryParse<double>("Drop_Rate", _jsonData);
        Drop_Grade_Rate = TryParseArray<double>("Drop_Grade_Rate", _jsonData);
        Recommended_Stage = GameUtils.GameUtils.TryParse<int>("Recommended_Stage", _jsonData);
    }

    public static int GetId(DungeonType _dungeonType, int _step) => (int)_dungeonType * 10000 + _step;

    // 클리어 보상
    public List<RewardData> GetRewards()
    {
        List<RewardData> rewards = new();
        for (int i = 0; i < Reward_Item_Id.Length; i++)
            rewards.Add(new RewardData(Reward_Item_Id[i], Reward_Item_Value[i]));
        return rewards;
    }

    // 첫 클리어 보상
    public List<RewardData> GetFirstClearRewards()
    {
        List<RewardData> rewards = new();
        for (int i = 0; i < FirstClear_Reward_Id.Length; i++)
            rewards.Add(new RewardData(FirstClear_Reward_Id[i], FirstClear_Reward_Value[i]));
        return rewards;
    }
}
