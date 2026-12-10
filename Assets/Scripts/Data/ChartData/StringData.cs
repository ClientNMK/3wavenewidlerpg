using System;
using System.Collections.Generic;
using UnityEngine;
using LitJson;

[Serializable]
public class StringData
{
    public string String_Id;
    public string Kr;
    public string En;
    public string Jp;
    public string Cn;

    public void SetData(JsonData _jsonData)
    {
        String_Id = GameUtils.GameUtils.TryParse<string>("String_Id", _jsonData);
        Kr = Parse("Kr", _jsonData);
        En = Parse("En", _jsonData);
        Jp = Parse("Ja", _jsonData);
        Cn = Parse("TW", _jsonData);
    }

    static string Parse(string _key, JsonData _jsonData)
    {
        return GameUtils.GameUtils.TryParse<string>(_key, _jsonData)?.Replace("\\n", "\n");
    }
}

// 로컬 CSV(차트 로드 전 타이틀용) + 서버 StringChart. 같은 키는 서버 값으로 덮어씀
public class SerializableStringData
{
    Dictionary<string, StringData> datas = new();

    public void SetLocalStringData()
    {
        string[] lines = Resources.Load<TextAsset>("LocalString/LocalStringChart").text.Split('\n');
        // 0행 : 헤더 (String_Id,Kr,En,Ja,TW)
        for (int i = 1; i < lines.Length; i++)
        {
            string[] values = GameUtils.GameUtils.SplitCSVFile(lines[i].TrimEnd('\r'));
            if (values.Length < 5 || string.IsNullOrEmpty(values[0]))
                continue;

            datas[values[0]] = new StringData
            {
                String_Id = values[0],
                Kr = values[1].Replace("\\n", "\n"),
                En = values[2].Replace("\\n", "\n"),
                Jp = values[3].Replace("\\n", "\n"),
                Cn = values[4].Replace("\\n", "\n"),
            };
        }
    }

    public void SetStringData()
    {
        JsonData jsonData = ChartManager.Instance.GetChartJsonData("StringChart");
        for (int i = 0; i < jsonData.Count; i++)
        {
            StringData data = new StringData();
            data.SetData(jsonData[i]);
            datas[data.String_Id] = data;
        }
    }

    public StringData GetData(string _key)
    {
        datas.TryGetValue(_key, out StringData data);
        return data;
    }
}
