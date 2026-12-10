using System;
using LitJson;
using BackEnd;

// 미션 : 진행 수, 보상 받은 수 (미션 Id 별), 다음 일간·주간 초기화 시각
[Serializable]
public class UserMissionData : UserDataBase
{
    public SerializableDictionary<int, int> Counts = new();
    public SerializableDictionary<int, int> Claims = new();
    public long DailyResetTimestamp = 0L;
    public long WeeklyResetTimestamp = 0L;

    public override void SetData(JsonData _jsonData)
    {
        ParseMap("Counts", _jsonData, Counts);
        ParseMap("Claims", _jsonData, Claims);
        DailyResetTimestamp = GameUtils.GameUtils.TryParse<long>("DailyResetTimestamp", _jsonData);
        WeeklyResetTimestamp = GameUtils.GameUtils.TryParse<long>("WeeklyResetTimestamp", _jsonData);
    }

    public override Param GetParam()
    {
        Param param = new Param();
        param.Add("Counts", ToMap(Counts));
        param.Add("Claims", ToMap(Claims));
        param.Add("DailyResetTimestamp", DailyResetTimestamp);
        param.Add("WeeklyResetTimestamp", WeeklyResetTimestamp);
        return param;
    }
}
