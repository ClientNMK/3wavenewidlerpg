using System;
using LitJson;
using BackEnd;

// 성장 : 골드 강화/스탯 강화 레벨 (차트 Id 별), 남은 스탯 포인트
[Serializable]
public class UserGrowthData : UserDataBase
{
    public SerializableDictionary<int, int> GoldLevels = new();
    public SerializableDictionary<int, int> StatPointLevels = new();
    public int StatPoint = 0;

    public override void SetData(JsonData _jsonData)
    {
        ParseMap("GoldLevels", _jsonData, GoldLevels);
        ParseMap("StatPointLevels", _jsonData, StatPointLevels);
        StatPoint = GameUtils.GameUtils.TryParse<int>("StatPoint", _jsonData);
    }

    public override Param GetParam()
    {
        Param param = new Param();
        param.Add("GoldLevels", ToMap(GoldLevels));
        param.Add("StatPointLevels", ToMap(StatPointLevels));
        param.Add("StatPoint", StatPoint);
        return param;
    }
}
