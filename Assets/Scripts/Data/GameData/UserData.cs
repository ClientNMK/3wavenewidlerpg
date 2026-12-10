using System;
using System.Collections.Generic;
using LitJson;
using BackEnd;

// 뒤끝 게임정보 테이블 1개 = 클래스 1개 (테이블명 = 클래스명)
// 테이블마다 Slot 0/1 행 2개. 유효 데이터는 UserSaveMeta 에 커밋된 Slot 의 행
[Serializable]
public class UserDataBase
{
    public string tableName = string.Empty;
    public string[] inDates = new string[2];
    public string owner_inDate;
    public int Slot = 0;

    virtual public void Init()
    {
        tableName = GetType().Name;
    }
    virtual public void SetData(JsonData _jsonData) { }
    virtual public Param GetParam() { return new Param(); }

    // Id 별 값 컬럼 (뒤끝 맵 : 키는 문자열)
    protected static Dictionary<string, int> ToMap(Dictionary<int, int> _values)
    {
        Dictionary<string, int> map = new();
        foreach (KeyValuePair<int, int> pair in _values)
            map.Add(pair.Key.ToString(), pair.Value);
        return map;
    }

    protected static void ParseMap(string _key, JsonData _jsonData, Dictionary<int, int> _values)
    {
        _values.Clear();
        JsonData map = _jsonData[_key];
        foreach (string key in map.Keys)
            _values[int.Parse(key)] = GameUtils.GameUtils.TryParse<int>(map[key].ToString());
    }

    // 배열 컬럼. 컬럼 추가 전 저장된 행은 기본값 그대로, 짧은 행(종류 추가 전)은 앞부분만
    protected static void ParseArray(string _key, JsonData _jsonData, int[] _values)
    {
        if (!_jsonData.ContainsKey(_key))
            return;

        JsonData values = _jsonData[_key];
        for (int i = 0; i < values.Count; i++)
            _values[i] = GameUtils.GameUtils.TryParse<int>(values[i].ToString());
    }
}

[Serializable]
public class UserInfo
{
    public string gamerId;
    public string nickname;
    public string inDate;
    public string countryCode;

    public Action OnChangeNickname = null;

    public void SetData(JsonData _jsonData)
    {
        gamerId = GameUtils.GameUtils.TryParse<string>("gamerId", _jsonData);
        nickname = GameUtils.GameUtils.TryParse<string>("nickname", _jsonData);
        inDate = GameUtils.GameUtils.TryParse<string>("inDate", _jsonData);
        countryCode = GameUtils.GameUtils.TryParse<string>("countryCode", _jsonData);
    }
}

[Serializable]
public class UserProfileData : UserDataBase
{
    // 오프라인 보상 계산 기준 (마지막 저장 시각)
    public long LastSaveTimestamp = 0L;
    // 현재 진행 스테이지 (StageChart Stage_Id)
    public int CurStage = 1;
    // 최고 스테이지 (보스를 아직 못 깬 곳). 스테이지 이동은 여기까지
    public int MaxStage = 1;
    public int Level = 1;
    // 전직 단계 (0 : 전직 전). 스킬은 SkillChart Open_Job 이하만 보유
    public int JobTier = 0;
    // 장착 칭호 = 그 전직 단계의 JobChart TextCode_Title (JobTier 이하)
    public int TitleTier = 0;

    public override void SetData(JsonData _jsonData)
    {
        LastSaveTimestamp = GameUtils.GameUtils.TryParse<long>("LastSaveTimestamp", _jsonData);
        // 컬럼 추가 전 저장된 행은 0
        CurStage = Math.Max(1, GameUtils.GameUtils.TryParse<int>("CurStage", _jsonData));
        MaxStage = Math.Max(CurStage, GameUtils.GameUtils.TryParse<int>("MaxStage", _jsonData));
        Level = Math.Max(1, GameUtils.GameUtils.TryParse<int>("Level", _jsonData));
        JobTier = GameUtils.GameUtils.TryParse<int>("JobTier", _jsonData);
        TitleTier = GameUtils.GameUtils.TryParse<int>("TitleTier", _jsonData);
    }
    public override Param GetParam()
    {
        Param param = new Param();
        param.Add("LastSaveTimestamp", LastSaveTimestamp);
        param.Add("CurStage", CurStage);
        param.Add("MaxStage", MaxStage);
        param.Add("Level", Level);
        param.Add("JobTier", JobTier);
        param.Add("TitleTier", TitleTier);
        return param;
    }
}
