using System;
using LitJson;
using BackEnd;

// 패스 : 프리미엄 구매 (PassType 별 1), 받은 보상 (단계 Id 별 : 1 무료 | 2 프리미엄), 누적 접속 일과 다음에 하루를 더할 시각 (KST 0시)
[Serializable]
public class UserPassData : UserDataBase
{
    public const int FreeClaimed = 1;
    public const int PremiumClaimed = 2;

    public SerializableDictionary<int, int> Premiums = new();
    public SerializableDictionary<int, int> Claims = new();
    public int LoginDays = 0;
    public long NextLoginTimestamp = 0L;

    public override void SetData(JsonData _jsonData)
    {
        ParseMap("Premiums", _jsonData, Premiums);
        ParseMap("Claims", _jsonData, Claims);
        LoginDays = GameUtils.GameUtils.TryParse<int>("LoginDays", _jsonData);
        NextLoginTimestamp = GameUtils.GameUtils.TryParse<long>("NextLoginTimestamp", _jsonData);
    }

    public override Param GetParam()
    {
        Param param = new Param();
        param.Add("Premiums", ToMap(Premiums));
        param.Add("Claims", ToMap(Claims));
        param.Add("LoginDays", LoginDays);
        param.Add("NextLoginTimestamp", NextLoginTimestamp);
        return param;
    }
}
