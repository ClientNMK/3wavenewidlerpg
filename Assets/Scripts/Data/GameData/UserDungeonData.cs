using System;
using System.Collections.Generic;
using LitJson;
using BackEnd;

// 던전 : 종류(DungeonType)별 최고 클리어 단계, 다음 입장권 충전 시각 (KST 0시)
[Serializable]
public class UserDungeonData : UserDataBase
{
    public SerializableDictionary<int, int> Steps = new();
    public long NextChargeTimestamp = 0L;

    public int GetStep(DungeonType _dungeonType) => Steps.GetValueOrDefault((int)_dungeonType);

    public override void SetData(JsonData _jsonData)
    {
        ParseMap("Steps", _jsonData, Steps);
        NextChargeTimestamp = GameUtils.GameUtils.TryParse<long>("NextChargeTimestamp", _jsonData);
    }

    public override Param GetParam()
    {
        Param param = new Param();
        param.Add("Steps", ToMap(Steps));
        param.Add("NextChargeTimestamp", NextChargeTimestamp);
        return param;
    }
}
