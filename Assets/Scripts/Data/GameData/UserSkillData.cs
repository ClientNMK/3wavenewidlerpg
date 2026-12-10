using System;
using LitJson;
using BackEnd;

// 스킬 프리셋 : 프리셋마다 슬롯별 장착 스킬 Id (0 = 빈 슬롯). 컬럼 EquipSkills_{프리셋}, PresetNum. 스킬 레벨 (Id 별, 없으면 1)
[Serializable]
public class UserSkillData : UserDataBase
{
    public const int PresetCount = 5;
    public const int SlotCount = 4;
    // TODO : 스킬 획득/장착 팝업 전, 신규 유저는 첫 프리셋 첫 슬롯에 기본 스킬
    const int DefaultSkillId = 1;

    // 현재 프리셋 (0 부터)
    public int PresetNum = 0;
    public int[][] EquipSkills = new int[PresetCount][];
    public SerializableDictionary<int, int> Levels = new();

    public override void Init()
    {
        base.Init();
        for (int i = 0; i < PresetCount; i++)
            EquipSkills[i] = new int[SlotCount];
        EquipSkills[0][0] = DefaultSkillId;
    }

    public override void SetData(JsonData _jsonData)
    {
        PresetNum = GameUtils.GameUtils.TryParse<int>("PresetNum", _jsonData);
        // 레벨이 생기기 전에 저장된 데이터는 Levels 가 없음
        if (_jsonData.ContainsKey("Levels"))
            ParseMap("Levels", _jsonData, Levels);
        for (int i = 0; i < PresetCount; i++)
        {
            JsonData skillIds = _jsonData[$"EquipSkills_{i}"];
            for (int slot = 0; slot < SlotCount; slot++)
                EquipSkills[i][slot] = GameUtils.GameUtils.TryParse<int>(skillIds[slot].ToString());
        }
    }

    public override Param GetParam()
    {
        Param param = new Param();
        param.Add("PresetNum", PresetNum);
        param.Add("Levels", ToMap(Levels));
        for (int i = 0; i < PresetCount; i++)
            param.Add($"EquipSkills_{i}", EquipSkills[i]);
        return param;
    }
}
