using System;
using LitJson;
using BackEnd;

// 소환수 프리셋 : 프리셋마다 슬롯별 장착 소환수 Id (0 = 빈 슬롯). 컬럼 EquipSummons_{프리셋}, PresetNum
[Serializable]
public class UserSummonData : UserDataBase
{
    public const int PresetCount = 5;
    public const int SlotCount = 3;
    // 신규 유저는 첫 프리셋에 처음부터 쓸 수 있는 소환수 (방어 → 근접 → 원거리 순)
    static readonly int[] DefaultSummonIds = { 1, 4 };

    // 현재 프리셋 (0 부터)
    public int PresetNum = 0;
    public int[][] EquipSummons = new int[PresetCount][];

    public override void Init()
    {
        base.Init();
        for (int i = 0; i < PresetCount; i++)
            EquipSummons[i] = new int[SlotCount];
        DefaultSummonIds.CopyTo(EquipSummons[0], 0);
    }

    public override void SetData(JsonData _jsonData)
    {
        PresetNum = GameUtils.GameUtils.TryParse<int>("PresetNum", _jsonData);
        for (int i = 0; i < PresetCount; i++)
        {
            JsonData summonIds = _jsonData[$"EquipSummons_{i}"];
            for (int slot = 0; slot < SlotCount; slot++)
                EquipSummons[i][slot] = GameUtils.GameUtils.TryParse<int>(summonIds[slot].ToString());
        }
    }

    public override Param GetParam()
    {
        Param param = new Param();
        param.Add("PresetNum", PresetNum);
        for (int i = 0; i < PresetCount; i++)
            param.Add($"EquipSummons_{i}", EquipSummons[i]);
        return param;
    }
}
