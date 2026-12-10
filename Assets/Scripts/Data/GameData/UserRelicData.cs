using System;
using LitJson;
using BackEnd;

// 유물 : 레벨, 남은 조각 수 (유물 Id 별, 둘 다 0 이면 미획득)
[Serializable]
public class UserRelicData : UserDataBase
{
    public SerializableDictionary<int, int> Levels = new();
    public SerializableDictionary<int, int> Counts = new();

    public override void SetData(JsonData _jsonData)
    {
        ParseMap("Levels", _jsonData, Levels);
        ParseMap("Counts", _jsonData, Counts);
    }

    public override Param GetParam()
    {
        Param param = new Param();
        param.Add("Levels", ToMap(Levels));
        param.Add("Counts", ToMap(Counts));
        return param;
    }
}
