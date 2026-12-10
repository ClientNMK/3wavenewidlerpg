using System;
using LitJson;

// 전직 단계 (0 : 전직 전). 시련 던전을 Open_Dungeon_Step 단계까지 깨면 이 단계로 전직. 스탯은 이 단계의 전체 값 (누적 아님)
[Serializable]
public class JobData : ChartDataBase
{
    public string TextCode_Name;
    // 캐릭터 외형 (Spine)
    public string Resource;
    // Icon 아틀라스 스프라이트 이름 (전직 탭 캐릭터 그림)
    public string Icon;
    public int Open_Dungeon_Type;
    public int Open_Dungeon_Step;
    public StatType[] Reward_Stat_Id;
    public double[] Reward_Stat_Value;
    // 전직하면 얻는 칭호, 소환수 (0 : 없음)
    public string TextCode_Title;
    public int Summon_Id;

    public override void SetData(JsonData _jsonData)
    {
        Data_Id = GameUtils.GameUtils.TryParse<int>("Job_Tier", _jsonData);
        TextCode_Name = GameUtils.GameUtils.TryParse<string>("TextCode_Name", _jsonData);
        Resource = GameUtils.GameUtils.TryParse<string>("Resource", _jsonData);
        Icon = GameUtils.GameUtils.TryParse<string>("Icon", _jsonData);
        Open_Dungeon_Type = GameUtils.GameUtils.TryParse<int>("Open_Dungeon_Type", _jsonData);
        Open_Dungeon_Step = GameUtils.GameUtils.TryParse<int>("Open_Dungeon_Step", _jsonData);
        Reward_Stat_Id = Array.ConvertAll(TryParseArray<int>("Reward_Stat_Id", _jsonData), x => (StatType)x);
        Reward_Stat_Value = TryParseArray<double>("Reward_Stat_Value", _jsonData);
        TextCode_Title = GameUtils.GameUtils.TryParse<string>("TextCode_Title", _jsonData);
        Summon_Id = GameUtils.GameUtils.TryParse<int>("Summon_Id", _jsonData);
    }
}
