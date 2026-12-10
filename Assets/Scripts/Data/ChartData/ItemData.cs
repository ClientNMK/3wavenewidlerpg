using System;
using LitJson;

public enum ItemType
{
    Goods = 1,
    Equipment,
}

[Serializable]
public class ItemData : ChartDataBase
{
    public ItemType Item_Type;
    public string TextCode_Name;
    public string Icon;

    public override void SetData(JsonData _jsonData)
    {
        base.SetData(_jsonData);
        Item_Type = GameUtils.GameUtils.TryParse<ItemType>("Item_Type", _jsonData);
        TextCode_Name = GameUtils.GameUtils.TryParse<string>("TextCode_Name", _jsonData);
        Icon = GameUtils.GameUtils.TryParse<string>("Icon", _jsonData);
    }
}
