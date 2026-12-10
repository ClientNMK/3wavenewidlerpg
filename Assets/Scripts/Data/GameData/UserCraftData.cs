using System;
using LitJson;
using BackEnd;

// 대장간 제작 장비 1개 (Kind = CraftEquipChart 종류, Grade 0 = 빈 칸)
[Serializable]
public struct CraftItem
{
    public int Kind;
    public int Grade;
    public int Level;

    public CraftItem(int _kind, int _grade, int _level) { Kind = _kind; Grade = _grade; Level = _level; }
}

// 대장간 : 누적 제작 횟수 (제작 레벨), 종류별 장착한 제작 장비의 등급·레벨 (종류 - 1 번째)
[Serializable]
public class UserCraftData : UserDataBase
{
    // CraftEquipChart 종류 수
    const int KindCount = 10;

    public int Count = 0;
    public int[] Grades = new int[KindCount];
    public int[] Levels = new int[KindCount];

    public CraftItem GetItem(int _kind) => new(_kind, Grades[_kind - 1], Levels[_kind - 1]);

    public void SetItem(CraftItem _item)
    {
        Grades[_item.Kind - 1] = _item.Grade;
        Levels[_item.Kind - 1] = _item.Level;
    }

    public override void SetData(JsonData _jsonData)
    {
        Count = GameUtils.GameUtils.TryParse<int>("Count", _jsonData);
        ParseArray("Grades", _jsonData, Grades);
        ParseArray("Levels", _jsonData, Levels);
    }

    public override Param GetParam()
    {
        Param param = new Param();
        param.Add("Count", Count);
        param.Add("Grades", Grades);
        param.Add("Levels", Levels);
        return param;
    }
}
