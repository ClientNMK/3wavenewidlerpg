using System;
using System.Collections.Generic;
using LitJson;

[Serializable]
public class ChartDataBase
{
    public int Data_Id;

    virtual public void SetData(JsonData _jsonData)
    {
        Data_Id = GameUtils.GameUtils.TryParse<int>("Data_Id", _jsonData);
    }

    // 콤마 구분 컬럼 → 배열 (컬럼이 없으면 빈 배열)
    protected static T[] TryParseArray<T>(string _key, JsonData _jsonData)
    {
        string value = GameUtils.GameUtils.TryParse<string>(_key, _jsonData);
        if (string.IsNullOrEmpty(value))
            return Array.Empty<T>();
        return Array.ConvertAll(value.Split(','), x => GameUtils.GameUtils.TryParse<T>(x.Trim()));
    }
}

// 차트 1개 = 클래스 1개. 최초 접근 시 ChartManager 의 {chartKey} 차트를 파싱
public class SerializableChartData<T> where T : ChartDataBase, new()
{
    readonly string chartKey;
    Dictionary<int, T> datas = null;

    public SerializableChartData(string _chartKey)
    {
        chartKey = _chartKey;
    }

    public Dictionary<int, T> Datas
    {
        get
        {
            if (datas == null)
                SetChartData();
            return datas;
        }
    }

    public T GetData(int _dataId)
    {
        Datas.TryGetValue(_dataId, out T data);
        return data;
    }

    void SetChartData()
    {
        datas = new Dictionary<int, T>();
        JsonData jsonData = ChartManager.Instance.GetChartJsonData(chartKey);
        for (int i = 0; i < jsonData.Count; i++)
        {
            T data = new T();
            data.SetData(jsonData[i]);
            datas.Add(data.Data_Id, data);
        }
    }
}
