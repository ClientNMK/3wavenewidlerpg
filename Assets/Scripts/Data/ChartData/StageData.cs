using System;
using LitJson;

// 키 컬럼 : Stage_Id (누적 스테이지). Monster_* / Boss_Monster_* 는 같은 인덱스끼리 한 종류
[Serializable]
public class StageData : ChartDataBase
{
    public int World_Id;
    public int Stage_Number;

    public int[] Monster_Id;
    public BigDouble[] Monster_Hp;
    public BigDouble[] Monster_Attack;
    // 스폰 구역당 최대 수
    public int[] Monster_Spawn_Count;

    public int[] Boss_Monster_Id;
    public BigDouble[] Boss_Monster_Hp;
    public BigDouble[] Boss_Monster_Attack;

    public double Gold_Value;
    public double Exp_Value;
    public int[] DropItem_Id;
    public double[] DropItem_Value;
    public float[] DropItem_Rate;

    public int[] First_Clear_Goods_Id;
    public double[] First_Clear_Value;

    public override void SetData(JsonData _jsonData)
    {
        Data_Id = GameUtils.GameUtils.TryParse<int>("Stage_Id", _jsonData);
        World_Id = GameUtils.GameUtils.TryParse<int>("World_Id", _jsonData);
        Stage_Number = GameUtils.GameUtils.TryParse<int>("Stage_Number", _jsonData);

        Monster_Id = TryParseArray<int>("Monster_Id", _jsonData);
        Monster_Hp = TryParseArray<BigDouble>("Monster_Hp", _jsonData);
        Monster_Attack = TryParseArray<BigDouble>("Monster_Attack", _jsonData);
        Monster_Spawn_Count = TryParseArray<int>("Monster_Spawn_Count", _jsonData);

        Boss_Monster_Id = TryParseArray<int>("Boss_Monster_Id", _jsonData);
        Boss_Monster_Hp = TryParseArray<BigDouble>("Boss_Monster_Hp", _jsonData);
        Boss_Monster_Attack = TryParseArray<BigDouble>("Boss_Monster_Attack", _jsonData);

        Gold_Value = GameUtils.GameUtils.TryParse<double>("Gold_Value", _jsonData);
        Exp_Value = GameUtils.GameUtils.TryParse<double>("Exp_Value", _jsonData);
        DropItem_Id = TryParseArray<int>("DropItem_Id", _jsonData);
        DropItem_Value = TryParseArray<double>("DropItem_Value", _jsonData);
        DropItem_Rate = TryParseArray<float>("DropItem_Rate", _jsonData);

        First_Clear_Goods_Id = TryParseArray<int>("First_Clear_Goods_Id", _jsonData);
        First_Clear_Value = TryParseArray<double>("First_Clear_Value", _jsonData);
    }
}
