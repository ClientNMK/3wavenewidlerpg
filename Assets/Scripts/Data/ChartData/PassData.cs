using System;
using LitJson;

public enum PassType
{
    // 진행 값 = 최고 스테이지 (Stage_Id)
    Stage = 1,
    // 캐릭터 레벨
    Level,
    // 누적 접속 일
    Login,
}

// 패스 단계 : 진행 값이 Goal 이상이면 무료 보상, 프리미엄(SystemChart Pass_Price_{종류}, 패스마다 1회 구매)이면 프리미엄 보상도
[Serializable]
public class PassData : ChartDataBase
{
    public PassType Pass_Type;
    public int Goal;
    public int Free_Reward_Id;
    public double Free_Reward_Value;
    public int Premium_Reward_Id;
    public double Premium_Reward_Value;

    public override void SetData(JsonData _jsonData)
    {
        base.SetData(_jsonData);
        Pass_Type = (PassType)GameUtils.GameUtils.TryParse<int>("Pass_Type", _jsonData);
        Goal = GameUtils.GameUtils.TryParse<int>("Goal", _jsonData);
        Free_Reward_Id = GameUtils.GameUtils.TryParse<int>("Free_Reward_Id", _jsonData);
        Free_Reward_Value = GameUtils.GameUtils.TryParse<double>("Free_Reward_Value", _jsonData);
        Premium_Reward_Id = GameUtils.GameUtils.TryParse<int>("Premium_Reward_Id", _jsonData);
        Premium_Reward_Value = GameUtils.GameUtils.TryParse<double>("Premium_Reward_Value", _jsonData);
    }
}
