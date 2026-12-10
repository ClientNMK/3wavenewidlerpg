using System;
using LitJson;
using BackEnd;

// 장비·장신구 : 레벨(0 이면 미획득), 합성용 여분 개수 (장비 Id 별), 종류별 장착 장비 Id (EquipType - 1 번째, 0 = 없음), 장비 종류별 누적 소환 횟수
[Serializable]
public class UserEquipmentData : UserDataBase
{
    static readonly int TypeCount = Enum.GetValues(typeof(EquipType)).Length;
    // 장신구 앞까지
    const int EquipCount = (int)EquipType.Shoes;

    public SerializableDictionary<int, int> Levels = new();
    public SerializableDictionary<int, int> Counts = new();
    public int[] EquipIds = new int[TypeCount];
    public int[] SummonCounts = new int[EquipCount];

    // 신규 유저 : 장비 종류마다 일반 1번 장비 (Data_Id x1011) 를 Lv.1 로 보유·장착 (장신구는 없음)
    public override void Init()
    {
        base.Init();
        for (int i = 0; i < EquipCount; i++)
        {
            EquipIds[i] = EquipmentData.IdStart + (i + 1) * 1000 + 11;
            Levels[EquipIds[i]] = 1;
        }
    }

    public override void SetData(JsonData _jsonData)
    {
        ParseMap("Levels", _jsonData, Levels);
        ParseMap("Counts", _jsonData, Counts);
        ParseArray("EquipIds", _jsonData, EquipIds);
        ParseArray("SummonCounts", _jsonData, SummonCounts);
    }

    public override Param GetParam()
    {
        Param param = new Param();
        param.Add("Levels", ToMap(Levels));
        param.Add("Counts", ToMap(Counts));
        param.Add("EquipIds", EquipIds);
        param.Add("SummonCounts", SummonCounts);
        return param;
    }
}
