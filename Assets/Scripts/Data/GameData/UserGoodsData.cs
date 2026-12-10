using System;
using UnityEngine;
using LitJson;
using BackEnd;

// 컬럼명 = GoodsChart 의 Key
[Serializable]
public class UserGoodsData : UserDataBase
{
    [SerializeField] SerializableDictionary<int, double> goodsCounts = new();

    public override void SetData(JsonData _jsonData)
    {
        foreach (GoodsData data in DataManager.Instance.GoodsData.Datas.Values)
            goodsCounts[data.Data_Id] = GameUtils.GameUtils.TryParse<double>(data.Key, _jsonData);
    }

    public override Param GetParam()
    {
        Param param = new Param();
        foreach (GoodsData data in DataManager.Instance.GoodsData.Datas.Values)
            param.Add(data.Key, GetCount(data.Data_Id));
        return param;
    }

    public double GetCount(int _dataId)
    {
        return goodsCounts.TryGetValue(_dataId, out double count) ? count : 0;
    }

    public void AddCount(int _dataId, double _addValue)
    {
        goodsCounts[_dataId] = GetCount(_dataId) + _addValue;
    }
}
