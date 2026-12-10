using System;
using System.Collections.Generic;
using LitJson;
using BackEnd;
using BackEnd.Content;

// 뒤끝 CDN 차트 로드. 차트명 규칙 : {키}_Live / {키}_Dev (빌드 종류에 맞는 차트만 로드)
public class ChartManager : Singleton<ChartManager>
{
    Dictionary<string, JsonData> chartJsonDatas = new();

    public int CurLoadChartCount { get; private set; } = 0;
    public int MaxLoadChartCount { get; private set; } = 0;

    public void LoadAllChartData(Action _onProgress, Action _onComplete)
    {
        chartJsonDatas.Clear();
        CurLoadChartCount = 0;

        Backend.CDN.Content.Table.Get(tableCallback =>
        {
            if (!tableCallback.IsSuccess())
            {
                BackendManager.Instance.BackendError.ShowErrPopup(tableCallback);
                return;
            }

            string suffix = GameManager.Instance.IsDevelopBuild ? "_Dev" : "_Live";
            List<ContentTableItem> loadItems = tableCallback.GetContentTableItemList().FindAll(x => x.chartName.EndsWith(suffix));
            MaxLoadChartCount = loadItems.Count;

            Backend.CDN.Content.Local.Update(loadItems, (total, remain, fileName) => { }, callback =>
            {
                if (!callback.IsSuccess())
                {
                    BackendManager.Instance.BackendError.ShowErrPopup(callback);
                    return;
                }

                Dictionary<string, ContentItem> contents = callback.GetContentDictionarySortByChartId();
                foreach (ContentTableItem item in loadItems)
                {
                    string key = item.chartName.Substring(0, item.chartName.Length - suffix.Length);
                    chartJsonDatas[key] = JsonMapper.ToObject(contents[item.chartId].contentString);
                    CurLoadChartCount++;
                    _onProgress?.Invoke();
                }
                _onComplete?.Invoke();
            });
        });
    }

    public JsonData GetChartJsonData(string _chartKey)
    {
        return chartJsonDatas[_chartKey];
    }
}
