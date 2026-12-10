using System;
using LitJson;

public enum EquipType
{
    Weapon = 1,
    Armor,
    Helmet,
    Gloves,
    Shoes,
    // 장신구 (장비 팝업 장신구 탭, 장신구 던전 드랍)
    Ring,
    Necklace,
    Earring,
    Vanguard,
    Center,
    Rear,
}

// 장비·장신구 (종류마다 등급별 4개, Data_Id = 10000 + 종류 x 1000 + 등급 x 10 + 번호). 레벨 L(1 부터) 의 효과 = Value + (L - 1) x Increase_Value,
// L -> L+1 강화 = Upgrade_Goods_Id 를 Upgrade_Goods_Value + (L - 1) x Upgrade_Goods_Increase_Value 개, 합성 = 여분 Merge_Count 개로 다음 장비 1개
[Serializable]
public class EquipmentData : ItemData
{
    // ItemManager 가 이 Id 부터 장비로 봄
    public const int IdStart = 10000;

    public EquipType Equip_Type;
    // 1 일반 ~ 6 초월
    public int Grade;
    public StatType Equip_Stat_Id;
    public double Equip_Stat_Value;
    public double Equip_Stat_Increase_Value;
    public StatType Have_Stat_Id;
    public double Have_Stat_Value;
    public double Have_Stat_Increase_Value;
    public int Max_Level;
    public int Upgrade_Goods_Id;
    public double Upgrade_Goods_Value;
    public double Upgrade_Goods_Increase_Value;
    public int Merge_Count;

    public override void SetData(JsonData _jsonData)
    {
        base.SetData(_jsonData);
        Item_Type = ItemType.Equipment;
        Equip_Type = (EquipType)GameUtils.GameUtils.TryParse<int>("Equip_Type", _jsonData);
        Grade = GameUtils.GameUtils.TryParse<int>("Grade", _jsonData);
        Equip_Stat_Id = (StatType)GameUtils.GameUtils.TryParse<int>("Equip_Stat_Id", _jsonData);
        Equip_Stat_Value = GameUtils.GameUtils.TryParse<double>("Equip_Stat_Value", _jsonData);
        Equip_Stat_Increase_Value = GameUtils.GameUtils.TryParse<double>("Equip_Stat_Increase_Value", _jsonData);
        Have_Stat_Id = (StatType)GameUtils.GameUtils.TryParse<int>("Have_Stat_Id", _jsonData);
        Have_Stat_Value = GameUtils.GameUtils.TryParse<double>("Have_Stat_Value", _jsonData);
        Have_Stat_Increase_Value = GameUtils.GameUtils.TryParse<double>("Have_Stat_Increase_Value", _jsonData);
        Max_Level = GameUtils.GameUtils.TryParse<int>("Max_Level", _jsonData);
        Upgrade_Goods_Id = GameUtils.GameUtils.TryParse<int>("Upgrade_Goods_Id", _jsonData);
        Upgrade_Goods_Value = GameUtils.GameUtils.TryParse<double>("Upgrade_Goods_Value", _jsonData);
        Upgrade_Goods_Increase_Value = GameUtils.GameUtils.TryParse<double>("Upgrade_Goods_Increase_Value", _jsonData);
        Merge_Count = GameUtils.GameUtils.TryParse<int>("Merge_Count", _jsonData);
    }

    public bool IsAccessory => Equip_Type >= EquipType.Ring;
    public double GetEquipStat(int _level) => Equip_Stat_Value + (_level - 1) * Equip_Stat_Increase_Value;
    public double GetHaveStat(int _level) => Have_Stat_Value + (_level - 1) * Have_Stat_Increase_Value;
    public double GetUpgradeCost(int _level) => Upgrade_Goods_Value + (_level - 1) * Upgrade_Goods_Increase_Value;
}
