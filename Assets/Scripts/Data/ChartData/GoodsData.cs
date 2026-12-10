using System;
using LitJson;

[Serializable]
public class GoodsData : ItemData
{
    // UserGoodsData 의 뒤끝 컬럼명
    public string Key;

    public override void SetData(JsonData _jsonData)
    {
        base.SetData(_jsonData);
        Item_Type = ItemType.Goods;
        Key = GameUtils.GameUtils.TryParse<string>("Key", _jsonData);
        // GoodsChart 는 이름 컬럼이 Goods_Name
        TextCode_Name = GameUtils.GameUtils.TryParse<string>("Goods_Name", _jsonData);
    }
}
