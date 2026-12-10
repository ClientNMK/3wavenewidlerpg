using System;
using LitJson;

// 골드 강화 (Gold_Id 별 레벨 구간)
[Serializable]
public class GoldUpgradeData : LevelRangeData
{
    public int Gold_Id;
    public int Step;
    public StatType Upgrade_Stat_Id;
    public double Upgrade_Goods_Value;
    public double Upgrade_Goods_Increase_Value;
    public double Upgrade_Stat_Value;
    public double Upgrade_Stat_Increase_Value;
    // 이 골드 강화가 최대 레벨이어야 열림 (0 : 처음부터 열림)
    public int Open_Gold_Id;
    public int Upgrade_Goods_Id;
    public int Max_Gold;

    public override void SetData(JsonData _jsonData)
    {
        base.SetData(_jsonData);
        Gold_Id = GameUtils.GameUtils.TryParse<int>("Gold_Id", _jsonData);
        Step = GameUtils.GameUtils.TryParse<int>("Step", _jsonData);
        Data_Id = Gold_Id * 10000 + Step;
        Upgrade_Stat_Id = (StatType)GameUtils.GameUtils.TryParse<int>("Upgrade_Stat_Id", _jsonData);
        Upgrade_Goods_Value = GameUtils.GameUtils.TryParse<double>("Upgrade_Goods_Value", _jsonData);
        Upgrade_Goods_Increase_Value = GameUtils.GameUtils.TryParse<double>("Upgrade_Goods_Increase_Value", _jsonData);
        Upgrade_Stat_Value = GameUtils.GameUtils.TryParse<double>("Upgrade_Stat_Value", _jsonData);
        Upgrade_Stat_Increase_Value = GameUtils.GameUtils.TryParse<double>("Upgrade_Stat_Increase_Value", _jsonData);
        Open_Gold_Id = GameUtils.GameUtils.TryParse<int>("Open_Gold_Id", _jsonData);
        Upgrade_Goods_Id = GameUtils.GameUtils.TryParse<int>("Upgrade_Goods_Id", _jsonData);
        Max_Gold = GameUtils.GameUtils.TryParse<int>("Max_Gold", _jsonData);
    }
}
