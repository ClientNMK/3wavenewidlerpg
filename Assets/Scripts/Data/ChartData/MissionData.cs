using System;
using LitJson;

public enum MissionType
{
    // KST 0시 초기화
    Daily = 1,
    // 월요일 0시 초기화
    Weekly,
    // 받을 때마다 Goal 만큼 빠짐
    Repeat,
}

public enum MissionCondition
{
    Login = 1,
    KillMonster,
    BossClear,
    SummonEquipment,
    DungeonEnter,
    GoldUpgrade,
    // 같은 Mission_Type 에서 보상 받은 미션 수 (완료 보상 상자)
    ClearMission,
}

// 미션 : Condition_Type 이 Goal 만큼 쌓이면 보상. TextCode_Name 의 {0} 은 Goal
[Serializable]
public class MissionData : ChartDataBase
{
    public MissionType Mission_Type;
    public MissionCondition Condition_Type;
    public int Goal;
    public string TextCode_Name;
    // Icon 아틀라스
    public string Icon;
    public int Reward_Id;
    public double Reward_Value;
    public int Sort;

    public override void SetData(JsonData _jsonData)
    {
        base.SetData(_jsonData);
        Mission_Type = (MissionType)GameUtils.GameUtils.TryParse<int>("Mission_Type", _jsonData);
        Condition_Type = (MissionCondition)GameUtils.GameUtils.TryParse<int>("Condition_Type", _jsonData);
        Goal = GameUtils.GameUtils.TryParse<int>("Goal", _jsonData);
        TextCode_Name = GameUtils.GameUtils.TryParse<string>("TextCode_Name", _jsonData);
        Icon = GameUtils.GameUtils.TryParse<string>("Icon", _jsonData);
        Reward_Id = GameUtils.GameUtils.TryParse<int>("Reward_Id", _jsonData);
        Reward_Value = GameUtils.GameUtils.TryParse<double>("Reward_Value", _jsonData);
        Sort = GameUtils.GameUtils.TryParse<int>("Sort", _jsonData);
    }
}
