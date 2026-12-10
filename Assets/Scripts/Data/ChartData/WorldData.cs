using System;
using LitJson;

// 콘텐츠 추가 시 확장
public enum WorldType
{
    Stage = 1,
    Dungeon,
    // 디펜스 레이드 (컨텐츠 팝업 레이드 탭, 던전 목록에 안 나옴)
    Raid,
}

// 키 컬럼 : World_Id (던전은 DungeonType 번호)
[Serializable]
public class WorldData : ChartDataBase
{
    public WorldType World_Type;
    public DungeonType Dungeon_Type;
    // 던전 입장권 (0 : 없음). 매일 Daily_Charge 장 충전, Daily_Charge_Limit 까지 (0 : 제한 없음)
    public int Goods_Id;
    public double Daily_Charge;
    public double Daily_Charge_Limit;
    // 맵 스프라이트 이름 (Bg 아틀라스)
    public string World_Resource;
    public string TextCode_Name;
    public string TextCode_Desc;

    public override void SetData(JsonData _jsonData)
    {
        Data_Id = GameUtils.GameUtils.TryParse<int>("World_Id", _jsonData);
        World_Type = GameUtils.GameUtils.TryParse<WorldType>("World_Type", _jsonData);
        Dungeon_Type = (DungeonType)GameUtils.GameUtils.TryParse<int>("DungeonType", _jsonData);
        Goods_Id = GameUtils.GameUtils.TryParse<int>("Goods_Id", _jsonData);
        Daily_Charge = GameUtils.GameUtils.TryParse<double>("Daily_Charge", _jsonData);
        Daily_Charge_Limit = GameUtils.GameUtils.TryParse<double>("Daily_Charge_Limit", _jsonData);
        World_Resource = GameUtils.GameUtils.TryParse<string>("World_Resource", _jsonData);
        TextCode_Name = GameUtils.GameUtils.TryParse<string>("TextCode_Name", _jsonData);
        TextCode_Desc = GameUtils.GameUtils.TryParse<string>("TextCode_Desc", _jsonData);
    }
}
