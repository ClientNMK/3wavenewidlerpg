using System;
using LitJson;

public enum MonsterType
{
    NormalMonster = 1,
    BossMonster,
    SpecialMonster,
}

public enum MonsterDetectionType
{
    DetectTracking = 1,     // 탐지 범위에 들어오면 추적
    DetectRunAway = 2,      // 탐지 범위에 들어오면 도망
    AttackRunAway = 3,      // 공격당하면 도망
    RandomRunAway = 4,      // 랜덤으로 도망
}

[Serializable]
public class MonsterData : ChartDataBase
{
    // 프리팹 키 (Resources/Prefabs/Character/Monster/{Resource})
    public string Resource;
    public string Icon;
    public string TextCode_Name;
    public MonsterType Monster_Type;
    public float Monster_Scale;
    public double Monster_Move_Speed;
    public MonsterDetectionType Monster_Detection_Type;
    public float Monster_Detection_Range;
    public float Monster_Attack_Range;
    public float Monster_Attack_Speed;
    // 여러 개면 스폰 시 랜덤
    public string[] Skin_Names;

    public override void SetData(JsonData _jsonData)
    {
        base.SetData(_jsonData);
        Resource = GameUtils.GameUtils.TryParse<string>("Resource", _jsonData);
        Icon = GameUtils.GameUtils.TryParse<string>("Icon", _jsonData);
        TextCode_Name = GameUtils.GameUtils.TryParse<string>("TextCode_Name", _jsonData);
        Monster_Type = GameUtils.GameUtils.TryParse<MonsterType>("Monster_Type", _jsonData);
        Monster_Scale = GameUtils.GameUtils.TryParse<float>("Monster_Scale", _jsonData);
        Monster_Move_Speed = GameUtils.GameUtils.TryParse<double>("Monster_Move_Speed", _jsonData);
        Monster_Detection_Type = GameUtils.GameUtils.TryParse<MonsterDetectionType>("Monster_Detection_Type", _jsonData);
        Monster_Detection_Range = GameUtils.GameUtils.TryParse<float>("Monster_Detection_Range", _jsonData);
        Monster_Attack_Range = GameUtils.GameUtils.TryParse<float>("Monster_Attack_Range", _jsonData);
        Monster_Attack_Speed = GameUtils.GameUtils.TryParse<float>("Monster_Attack_Speed", _jsonData);
        Skin_Names = TryParseArray<string>("Skin_Name", _jsonData);
    }
}
