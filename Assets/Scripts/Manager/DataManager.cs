// 타입별 차트 데이터. 차트 추가 시 필드 추가
public class DataManager : Singleton<DataManager>
{
    public SerializableChartData<GoodsData> GoodsData = new("GoodsChart");
    public SerializableChartData<StatData> StatData = new("StatChart");
    public SerializableChartData<WorldData> WorldData = new("WorldChart");
    public SerializableChartData<StageData> StageData = new("StageChart");
    public SerializableChartData<MonsterData> MonsterData = new("MonsterChart");
    public SerializableChartData<SkillData> SkillData = new("SkillChart");
    public SerializableChartData<SummonCharacterData> SummonCharacterData = new("SummonCharacterChart");
    public SerializableChartData<GoldUpgradeData> GoldUpgradeData = new("GoldUpgradeChart");
    public SerializableChartData<StatPointData> StatPointData = new("StatPointChart");
    public SerializableChartData<CharLevelData> CharLevelData = new("CharLevelChart");
    public SerializableChartData<RelicData> RelicData = new("RelicChart");
    public SerializableChartData<SummonData> SummonData = new("SummonChart");
    public SerializableChartData<SummonRateData> SummonRateData = new("SummonRateChart");
    public SerializableChartData<DungeonData> DungeonData = new("DungeonChart");
    public SerializableChartData<JobData> JobData = new("JobChart");
    public SerializableChartData<EquipmentData> EquipmentData = new("EquipmentChart");
    public SerializableChartData<ShopData> ShopData = new("ShopChart");
    public SerializableChartData<MissionData> MissionData = new("MissionChart");
    public SerializableChartData<PassData> PassData = new("PassChart");
    public SerializableChartData<CraftData> CraftData = new("CraftChart");
    public SerializableChartData<CraftEquipData> CraftEquipData = new("CraftEquipChart");
    public SerializableStringData StringData = new();

    SystemData systemData = null;
    public SystemData SystemData => systemData ??= new SystemData();
}
