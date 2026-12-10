using System;
using System.Collections.Generic;
using LitJson;

// 레벨 구간 행 [Level_Start, Level_End). 레벨 L 의 값 = 구간 시작 값 + (L - Level_Start) x 증가량
[Serializable]
public class LevelRangeData : ChartDataBase
{
    public int Level_Start;
    public int Level_End;

    public override void SetData(JsonData _jsonData)
    {
        Level_Start = GameUtils.GameUtils.TryParse<int>("Level_Start", _jsonData);
        Level_End = GameUtils.GameUtils.TryParse<int>("Level_End", _jsonData);
    }

    public double GetValue(double _startValue, double _increaseValue, int _level)
    {
        return _startValue + (_level - Level_Start) * _increaseValue;
    }

    // Id 별 구간 목록 (Level_Start 순)
    public static Dictionary<int, List<T>> Group<T>(IEnumerable<T> _datas, Func<T, int> _id) where T : LevelRangeData
    {
        Dictionary<int, List<T>> groups = new();
        foreach (T data in _datas)
        {
            if (!groups.TryGetValue(_id(data), out List<T> list))
                groups.Add(_id(data), list = new List<T>());
            list.Add(data);
        }
        foreach (List<T> list in groups.Values)
            list.Sort((a, b) => a.Level_Start.CompareTo(b.Level_Start));
        return groups;
    }

    // 레벨이 속한 구간 (최대 레벨은 마지막 구간)
    public static T Find<T>(List<T> _ranges, int _level) where T : LevelRangeData
    {
        int low = 0, high = _ranges.Count - 1;
        while (low < high)
        {
            int mid = (low + high + 1) / 2;
            if (_ranges[mid].Level_Start <= _level)
                low = mid;
            else
                high = mid - 1;
        }
        return _ranges[low];
    }

    // _level 부터 최대 _count 레벨 (_maxLevel 까지) : 가진 양으로 올릴 수 있는 레벨 수와 그 비용. 하나도 못 올리면 (0, 1레벨 비용)
    public static (int count, double cost) Afford(int _level, int _maxLevel, int _count, double _have, Func<int, double> _cost)
    {
        int count = 0;
        double total = 0;
        while (count < _count && _level + count < _maxLevel)
        {
            double cost = _cost(_level + count);
            if (total + cost > _have)
                break;
            total += cost;
            count++;
        }
        return count > 0 ? (count, total) : (0, _cost(_level));
    }
}
