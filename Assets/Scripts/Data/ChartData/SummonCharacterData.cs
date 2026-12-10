using System;
using LitJson;

public enum SummonRole
{
    Melee = 1,
    Defense,
    Ranged,
}

// 소환수 종류 : 기사 스탯에 곱하는 공격·체력·공격 속도 배율, 사거리. 프리팹 : Resources/Prefabs/Character/Summon/summon_character_{Summon_Id:000}
[Serializable]
public class SummonCharacterData : ChartDataBase
{
    public string TextCode_Name;
    public string TextCode_Desc;
    public SummonRole Role;
    public double Attack_Rate;
    public double Hp_Rate;
    // 공격 애니메이션 재생 속도에 곱함
    public double AttackSpeed_Rate;
    public float Attack_Range;
    // Icon 아틀라스 스프라이트 이름 (전신)
    public string Icon;

    public override void SetData(JsonData _jsonData)
    {
        Data_Id = GameUtils.GameUtils.TryParse<int>("Summon_Id", _jsonData);
        TextCode_Name = GameUtils.GameUtils.TryParse<string>("TextCode_Name", _jsonData);
        TextCode_Desc = GameUtils.GameUtils.TryParse<string>("TextCode_Desc", _jsonData);
        Role = GameUtils.GameUtils.TryParse<SummonRole>("Role", _jsonData);
        Attack_Rate = GameUtils.GameUtils.TryParse<double>("Attack_Rate", _jsonData);
        Hp_Rate = GameUtils.GameUtils.TryParse<double>("Hp_Rate", _jsonData);
        AttackSpeed_Rate = GameUtils.GameUtils.TryParse<double>("AttackSpeed_Rate", _jsonData);
        Attack_Range = GameUtils.GameUtils.TryParse<float>("Attack_Range", _jsonData);
        Icon = GameUtils.GameUtils.TryParse<string>("Icon", _jsonData);
    }
}
