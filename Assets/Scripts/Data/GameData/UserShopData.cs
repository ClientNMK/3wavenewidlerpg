using System;
using LitJson;
using BackEnd;

// 상점 : 한도 있는 상품의 구매 횟수 (상품 Id 별), 다음 일간·주간 초기화 시각
[Serializable]
public class UserShopData : UserDataBase
{
    public SerializableDictionary<int, int> Counts = new();
    public long DailyResetTimestamp = 0L;
    public long WeeklyResetTimestamp = 0L;

    public override void SetData(JsonData _jsonData)
    {
        ParseMap("Counts", _jsonData, Counts);
        DailyResetTimestamp = GameUtils.GameUtils.TryParse<long>("DailyResetTimestamp", _jsonData);
        WeeklyResetTimestamp = GameUtils.GameUtils.TryParse<long>("WeeklyResetTimestamp", _jsonData);
    }

    public override Param GetParam()
    {
        Param param = new Param();
        param.Add("Counts", ToMap(Counts));
        param.Add("DailyResetTimestamp", DailyResetTimestamp);
        param.Add("WeeklyResetTimestamp", WeeklyResetTimestamp);
        return param;
    }
}
