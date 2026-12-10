using System;
using System.Collections.Generic;
using BackEnd;
using LitJson;

// 공개 테이블 UserPvpData (유저당 1행, 본인만 씀) : 상대가 읽는 전투 스냅샷 + 내 PVP 기록
public class PvpData
{
    public const string TableName = "UserPvpData";

    public string RowInDate;
    // 상대 행을 찾는 키 (봇은 빈 값)
    public string GamerInDate = string.Empty;
    public string Nickname = string.Empty;
    public int JobTier;
    public double Power;
    public double Attack;
    public double Hp;
    public double AttackSpeed;
    public double MoveSpeed;
    public double CriPer;
    public double CriDmgPer;
    public double SummonAttackPer;
    public double SummonHpPer;
    public double SummonMoveSpeedPer;
    public double SummonAttackSpeedPer;
    // 슬롯(= 줄, 1열이 맨 앞)별 소환수 Id·마리 수, 슬롯별 스킬 Id·레벨 (Id 0 = 빈 슬롯)
    public int[] Summons = new int[UserSummonData.SlotCount];
    public int[] SummonCounts = new int[UserSummonData.SlotCount];
    public int[] Skills = new int[UserSkillData.SlotCount];
    public int[] SkillLevels = new int[UserSkillData.SlotCount];
    // 0 = PVP 에 들어온 적 없음 (랜덤 조회·랭킹에 없음)
    public int Score;
    // Day 가 오늘일 때의 도전·새로고침 횟수
    public long Day;
    public int Tries;
    public int Refreshes;
    // 지금 상대 목록 (GamerInDate, 빈 값 = 봇). 비어 있으면 새로 뽑음
    public string[] Opponents = new string[0];

    public bool IsBot => string.IsNullOrEmpty(GamerInDate);
    // 표시·승점 계산 점수 : 0(들어온 적 없음·주간 초기화 뒤 아직 안 들어옴)이면 시작 점수
    public int DisplayScore => Math.Max(Score, DataManager.Instance.SystemData.Pvp_Start_Score);

    public void SetData(JsonData _json)
    {
        RowInDate = _json["inDate"].ToString();
        GamerInDate = GameUtils.GameUtils.TryParse<string>("GamerInDate", _json);
        Nickname = GameUtils.GameUtils.TryParse<string>("Nickname", _json);
        JobTier = GameUtils.GameUtils.TryParse<int>("JobTier", _json);
        Power = GameUtils.GameUtils.TryParse<double>("Power", _json);
        Attack = GameUtils.GameUtils.TryParse<double>("Attack", _json);
        Hp = GameUtils.GameUtils.TryParse<double>("Hp", _json);
        AttackSpeed = GameUtils.GameUtils.TryParse<double>("AttackSpeed", _json);
        MoveSpeed = GameUtils.GameUtils.TryParse<double>("MoveSpeed", _json);
        CriPer = GameUtils.GameUtils.TryParse<double>("CriPer", _json);
        CriDmgPer = GameUtils.GameUtils.TryParse<double>("CriDmgPer", _json);
        SummonAttackPer = GameUtils.GameUtils.TryParse<double>("SummonAttackPer", _json);
        SummonHpPer = GameUtils.GameUtils.TryParse<double>("SummonHpPer", _json);
        SummonMoveSpeedPer = GameUtils.GameUtils.TryParse<double>("SummonMoveSpeedPer", _json);
        SummonAttackSpeedPer = GameUtils.GameUtils.TryParse<double>("SummonAttackSpeedPer", _json);
        for (int i = 0; i < Summons.Length; i++)
        {
            Summons[i] = GameUtils.GameUtils.TryParse<int>(_json["Summons"][i].ToString());
            SummonCounts[i] = GameUtils.GameUtils.TryParse<int>(_json["SummonCounts"][i].ToString());
        }
        for (int i = 0; i < Skills.Length; i++)
        {
            Skills[i] = GameUtils.GameUtils.TryParse<int>(_json["Skills"][i].ToString());
            SkillLevels[i] = GameUtils.GameUtils.TryParse<int>(_json["SkillLevels"][i].ToString());
        }
        Score = GameUtils.GameUtils.TryParse<int>("Score", _json);
        Day = GameUtils.GameUtils.TryParse<long>("Day", _json);
        Tries = GameUtils.GameUtils.TryParse<int>("Tries", _json);
        Refreshes = GameUtils.GameUtils.TryParse<int>("Refreshes", _json);
        Opponents = new string[_json["Opponents"].Count];
        for (int i = 0; i < Opponents.Length; i++)
            Opponents[i] = _json["Opponents"][i].ToString();
    }

    // 점수는 다시 읽은 직후(처음 입장·승리)에만 씀 : 접속 중 갖고 있던 점수가 주간 초기화를 덮어쓰지 않게
    public Param GetParam(bool _withScore)
    {
        Param param = new Param();
        param.Add("GamerInDate", GamerInDate);
        param.Add("Nickname", Nickname);
        param.Add("JobTier", JobTier);
        param.Add("Power", Power);
        param.Add("Attack", Attack);
        param.Add("Hp", Hp);
        param.Add("AttackSpeed", AttackSpeed);
        param.Add("MoveSpeed", MoveSpeed);
        param.Add("CriPer", CriPer);
        param.Add("CriDmgPer", CriDmgPer);
        param.Add("SummonAttackPer", SummonAttackPer);
        param.Add("SummonHpPer", SummonHpPer);
        param.Add("SummonMoveSpeedPer", SummonMoveSpeedPer);
        param.Add("SummonAttackSpeedPer", SummonAttackSpeedPer);
        param.Add("Summons", Summons);
        param.Add("SummonCounts", SummonCounts);
        param.Add("Skills", Skills);
        param.Add("SkillLevels", SkillLevels);
        if (_withScore)
            param.Add("Score", Score);
        param.Add("Day", Day);
        param.Add("Tries", Tries);
        param.Add("Refreshes", Refreshes);
        param.Add("Opponents", Opponents);
        return param;
    }

    // 지금 내 전투 스탯·직업·편성(현재 프리셋)으로
    public void TakeSnapshot()
    {
        Status status = InGameBuffManager.Instance.BuffStatus.TotalStatus;
        UserSkillData skillData = UserManager.Instance.UserSkillData;
        GamerInDate = UserManager.Instance.UserInfo.inDate;
        Nickname = UserManager.Instance.UserInfo.nickname;
        JobTier = UserManager.Instance.UserProfileData.JobTier;
        Power = InGameBuffManager.Instance.CombatPower;
        Attack = status.GetValue(StatType.Attack);
        Hp = status.GetValue(StatType.Hp);
        AttackSpeed = status.GetValue(StatType.AttackSpeed);
        MoveSpeed = status.GetValue(StatType.MoveSpeed);
        CriPer = status.GetValue(StatType.Cri_Per);
        CriDmgPer = status.GetValue(StatType.Cri_Dmg_Per);
        SummonAttackPer = status.GetValue(StatType.Summon_Attack_Per);
        SummonHpPer = status.GetValue(StatType.Summon_Hp_Per);
        SummonMoveSpeedPer = status.GetValue(StatType.Summon_MoveSpeed_Per);
        SummonAttackSpeedPer = status.GetValue(StatType.Summon_AttackSpeed_Per);
        Array.Copy(InGameCharacterManager.Instance.EquipSummons, Summons, Summons.Length);
        for (int i = 0; i < SummonCounts.Length; i++)
            SummonCounts[i] = (int)status.GetValue(StatType.Summon_Count_1 + i);
        Array.Copy(skillData.EquipSkills[skillData.PresetNum], Skills, Skills.Length);
        for (int i = 0; i < SkillLevels.Length; i++)
            SkillLevels[i] = Skills[i] > 0 ? InGameSkillManager.Instance.GetSkillLevel(Skills[i]) : 0;
    }

    // 봇 : 내 스냅샷의 전투력·공격력·체력·점수 x _rate (이름은 화면에서)
    // 봇 : 내 스냅샷 x _rate. 개발 빌드(테스트)는 전직·소환수 종류를 무작위로 (슬롯마다 다른 종류, 빈 슬롯도 1마리)
    public PvpData MakeBot(double _rate)
    {
        PvpData bot = (PvpData)MemberwiseClone();
        bot.GamerInDate = string.Empty;
        bot.Power *= _rate;
        bot.Attack *= _rate;
        bot.Hp *= _rate;
        bot.Score = (int)Math.Round(Score * _rate);
        if (!GameManager.Instance.IsDevelopBuild)
            return bot;

        DataManager dataManager = DataManager.Instance;
        bot.JobTier = UnityEngine.Random.Range(0, dataManager.JobData.Datas.Count);
        List<int> summonIds = new(dataManager.SummonCharacterData.Datas.Keys);
        // MemberwiseClone 은 배열을 같이 쓰므로 새로 만듦
        bot.Summons = new int[Summons.Length];
        bot.SummonCounts = new int[SummonCounts.Length];
        for (int i = 0; i < bot.Summons.Length; i++)
        {
            int pick = UnityEngine.Random.Range(0, summonIds.Count);
            bot.Summons[i] = summonIds[pick];
            summonIds.RemoveAt(pick);
            bot.SummonCounts[i] = Math.Max(SummonCounts[i], 1);
        }
        return bot;
    }
}

// PVP (비실시간) : 랜덤 조회로 점수가 비슷한 유저 3명을 뽑아 그 공개 행(스냅샷)과 내 기기에서 전투. 후보가 모자라면 내 스냅샷으로 만든 봇.
// 입장할 때 도전 1회·패배 보상을 저장한 뒤 시작해서, 전투 중 앱을 꺼도 패배로 끝난 상태. 이기면 추가 보상 + 점수
public class BackendPvp
{
    public const int OpponentCount = 3;
    // 랜덤 조회 : 내 점수의 순위 ±RandomGap 안에서 RandomCount 명
    const int RandomGap = 10;
    const int RandomCount = 10;

    public PvpData MyData { get; } = new();
    // 지금 상대 (MyData.Opponents 순서)
    public List<PvpData> Opponents { get; } = new();
    // 싸우는 중인 상대
    public PvpData Enemy { get; private set; }
    // 내 PVP 순위 (0 = 순위 없음), 입장 전 점수·순위 (결과 화면의 변화)
    public int Rank { get; private set; }
    public int ScoreBefore { get; private set; }
    public int RankBefore { get; private set; }

    // 뒤끝이 월요일 00:00 에 UserPvpData.Score 를 0 으로 초기화 (리더보드 정산과 같은 때). 그 앞뒤는 대전·PVP 랭킹을 막음
    static readonly TimeSpan SettleFrom = new(23, 55, 0), SettleTo = new(1, 0, 0);
    // 랜덤 조회 값 = 시즌(SeasonBase 부터 지난 주 수) x SeasonScale + 점수. 랜덤 조회는 초기화할 수 없어 이번 시즌에 등록하지 않은 유저(지난 시즌 랭커)를 이 값으로 거름
    const int SeasonScale = 100000;
    static readonly DateTime SeasonBase = new(2026, 1, 5, 1, 0, 0);

    string randomUuid = null;
    // 이번 접속에서 랜덤 조회에 등록했는지 (접속 후 처음 읽을 때 지금 형식·이번 시즌 값으로 다시 등록)
    bool isRegistered = false;
    // 내 행을 읽은 주 (월요일 01:00 기준)
    DateTime loadedWeek;

    SystemData SystemData => DataManager.Instance.SystemData;
    long Today => TimeManager.Instance.GetNextDailyResetTimeStamp(TimeManager.Instance.GetCurrentDateTime());
    public int TriesLeft => SystemData.Pvp_Daily - (MyData.Day == Today ? MyData.Tries : 0);
    public int FreeRefreshesLeft => SystemData.Pvp_Refresh_Free - (MyData.Day == Today ? MyData.Refreshes : 0);
    // 일요일 23:55 ~ 월요일 01:00
    public bool IsSettling
    {
        get
        {
            DateTime now = TimeManager.Instance.GetCurrentDateTime();
            return now.DayOfWeek == DayOfWeek.Sunday && now.TimeOfDay >= SettleFrom || now.DayOfWeek == DayOfWeek.Monday && now.TimeOfDay < SettleTo;
        }
    }
    // 리더보드에 올릴 점수 : 정산 시간이거나 이번 주에 내 행을 다시 읽지 않았으면 0 (안 올림)
    public int RankScore => !IsSettling && loadedWeek == WeekStart(TimeManager.Instance.GetCurrentDateTime()) ? MyData.Score : 0;

    int Season => (int)((WeekStart(TimeManager.Instance.GetCurrentDateTime()) - SeasonBase).TotalDays / 7);

    // _time 이전의 가장 가까운 월요일 01:00
    static DateTime WeekStart(DateTime _time)
    {
        DateTime start = _time.Date.AddDays(-(((int)_time.DayOfWeek + 6) % 7)) + SettleTo;
        return start > _time ? start.AddDays(-7) : start;
    }

    // 인게임 진입·대전 화면·전투 결과 : 내 공개 행을 다시 읽음 (없으면 지금 스냅샷으로 생성). 접속 중 지난 주간 초기화를 놓치지 않게
    public void Setup(Action _onComplete = null)
    {
        loadedWeek = WeekStart(TimeManager.Instance.GetCurrentDateTime());
        BackendManager.Instance.BackendGameData.GetMyData(PvpData.TableName, callback =>
        {
            if (!Check(callback))
                return;

            JsonData rows = callback.FlattenRows();
            if (rows.Count > 0)
            {
                MyData.SetData(rows[0]);
                if (!isRegistered && MyData.Score > 0)
                    RegisterScore(null);
                _onComplete?.Invoke();
                return;
            }
            MyData.TakeSnapshot();
            BackendManager.Instance.BackendGameData.InsertGameData(PvpData.TableName, MyData.GetParam(true), inserted =>
            {
                if (!Check(inserted))
                    return;
                MyData.RowInDate = inserted.GetInDate();
                _onComplete?.Invoke();
            });
        });
    }

    // 대전 화면을 열 때 : 내 행을 다시 읽고, 처음(또는 주간 초기화 뒤)이면 시작 점수로 랜덤 조회에 등록하고 지난 상대 목록은 버림,
    // 스냅샷 저장, 상대 목록 (없으면 새로 뽑음), 내 순위
    public void Enter(Action _onComplete) => Setup(() =>
    {
        bool isFirst = MyData.Score == 0;
        if (isFirst)
        {
            MyData.Score = SystemData.Pvp_Start_Score;
            MyData.Opponents = new string[0];
        }

        void LoadList()
        {
            Action done = () => RefreshRank(_onComplete);
            if (MyData.Opponents.Length == 0)
                FindOpponents(done);
            else if (Opponents.Count == 0)
                LoadOpponents(done);
            else
                done();
        }
        SaveMyData(isFirst ? () => RegisterScore(LoadList) : new Action(LoadList), isFirst);
    });

    // 하루 Pvp_Refresh_Free 회 무료, 이후 Pvp_Refresh_Cost (모자라면 false : 화면에서 토스트)
    public bool Refresh(Action _onComplete)
    {
        ResetDay();
        bool isFree = MyData.Refreshes < SystemData.Pvp_Refresh_Free;
        if (!isFree && !ItemManager.Instance.UseItem(SystemData.Pvp_Refresh_Cost.DataId, SystemData.Pvp_Refresh_Cost.Count))
            return false;

        MyData.Refreshes++;
        // 비용은 바로 저장 (앱을 꺼서 되돌린 뒤 새 목록만 받는 것을 막음)
        if (!isFree)
            UserManager.Instance.SaveUserDatasImmediately();
        FindOpponents(_onComplete);
        return true;
    }

    // 입장 : 도전 1회 + 패배 보상을 바로 저장한 뒤 시작. 상대 목록은 비움 (다음에 새로 뽑음)
    public void StartBattle(int _idx, Action _onComplete)
    {
        ResetDay();
        MyData.Tries++;
        Enemy = Opponents[_idx];
        ScoreBefore = MyData.Score;
        RankBefore = Rank;
        MyData.Opponents = new string[0];
        Opponents.Clear();
        ItemManager.Instance.AddItems(SystemData.Pvp_Lose_Reward);
        SaveMyData(() => UserManager.Instance.SaveUserDatasImmediately(_isSuccess =>
        {
            if (_isSuccess)
                _onComplete();
        }));
    }

    // 결과에 보일 보상 (입장 때 받은 패배 보상 + 이기면 추가 보상). 이기면 내 행을 다시 읽고 점수를 더해 저장 → 랜덤 조회·랭킹 갱신 → 내 순위.
    // 정산 시간에 끝난 전투는 점수 없이 보상만, 전투 중 주간 초기화가 지났으면 시작 점수부터
    public void FinishBattle(bool _isWin, Action<List<RewardData>> _onComplete)
    {
        List<RewardData> rewards = new();
        foreach (RewardData reward in SystemData.Pvp_Lose_Reward)
            rewards.Add(new RewardData(reward.DataId, reward.Count));
        if (!_isWin)
        {
            _onComplete(rewards);
            return;
        }

        ItemManager.Instance.AddItems(SystemData.Pvp_Win_Reward, rewards);
        if (IsSettling)
        {
            _onComplete(rewards);
            return;
        }

        Setup(() =>
        {
            if (MyData.Score == 0)
            {
                ScoreBefore = SystemData.Pvp_Start_Score;
                RankBefore = 0;
            }
            MyData.Score = MyData.DisplayScore + GetWinScore(Enemy);
            SaveMyData(() => UserManager.Instance.SaveUserDatasImmediately(_isSuccess =>
            {
                if (_isSuccess)
                    RegisterScore(() => BackendManager.Instance.BackendRank.UpdateMyScores(() => RefreshRank(() => _onComplete(rewards))));
            }), true);
        });
    }

    // 기본 + (상대 점수 - 내 점수) x 배율, 최소 ~ 최대
    public int GetWinScore(PvpData _enemy)
    {
        double[] v = SystemData.Pvp_Win_Score;
        return (int)Math.Min(v[3], Math.Max(v[2], Math.Round(v[0] + (_enemy.DisplayScore - MyData.DisplayScore) * v[1])));
    }

    void RefreshRank(Action _onComplete) => BackendManager.Instance.BackendRank.GetMyRank(RankType.Pvp, _rank =>
    {
        Rank = _rank;
        _onComplete();
    });

    void ResetDay()
    {
        if (MyData.Day == Today)
            return;
        MyData.Day = Today;
        MyData.Tries = 0;
        MyData.Refreshes = 0;
    }

    // 랜덤 조회 그룹 uuid (콘솔 제목 규칙 : Pvp_Dev / Pvp_Kr1, 리더보드와 같음)
    void PrepareRandom(Action _onComplete)
    {
        if (randomUuid != null)
        {
            _onComplete();
            return;
        }

        Backend.RandomInfo.GetRandomDataTableList(callback =>
        {
            if (!Check(callback))
                return;

            string title = "Pvp" + (GameManager.Instance.IsDevelopBuild ? "_Dev" : "_Kr1");
            JsonData rows = callback.Rows();
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i]["title"].ToString() == title)
                    randomUuid = rows[i]["uuid"].ToString();
            }
            _onComplete();
        });
    }

    void RegisterScore(Action _onComplete) => PrepareRandom(() => Backend.RandomInfo.SetRandomData(RandomType.User, randomUuid, Season * SeasonScale + MyData.Score, callback =>
    {
        if (!Check(callback))
            return;
        isRegistered = true;
        _onComplete?.Invoke();
    }));

    // 후보(나·지난 시즌 제외) 중 점수가 가장 높은 유저, 가장 낮은 유저, 남은 후보 중 내 점수와 가장 가까운 유저. 모자란 자리는 봇 → 목록 저장
    void FindOpponents(Action _onComplete) => PrepareRandom(() => Backend.RandomInfo.GetRandomData(RandomType.User, randomUuid, Season * SeasonScale + MyData.Score, RandomGap, RandomCount, callback =>
    {
        if (!Check(callback))
            return;

        int season = Season;
        List<(string inDate, int score)> candidates = new();
        JsonData rows = callback.Rows();
        for (int i = 0; i < rows.Count; i++)
        {
            string inDate = rows[i]["gamerInDate"].ToString();
            int value = GameUtils.GameUtils.TryParse<int>(rows[i]["score"].ToString());
            if (inDate != MyData.GamerInDate && value / SeasonScale == season)
                candidates.Add((inDate, value % SeasonScale));
        }

        candidates.Sort((a, b) => b.score.CompareTo(a.score));
        string[] picks = { string.Empty, string.Empty, string.Empty };
        if (candidates.Count > 0)
        {
            picks[0] = candidates[0].inDate;
            candidates.RemoveAt(0);
        }
        if (candidates.Count > 0)
        {
            picks[2] = candidates[candidates.Count - 1].inDate;
            candidates.RemoveAt(candidates.Count - 1);
        }
        if (candidates.Count > 0)
        {
            candidates.Sort((a, b) => Math.Abs(a.score - MyData.Score).CompareTo(Math.Abs(b.score - MyData.Score)));
            picks[1] = candidates[0].inDate;
        }
        MyData.Opponents = picks;
        Opponents.Clear();
        SaveMyData(() => LoadOpponents(_onComplete));
    }));

    // 목록의 공개 행, 봇 자리는 내 스냅샷 x Pvp_Bot_Rate[자리]
    void LoadOpponents(Action _onComplete)
    {
        Opponents.Clear();
        MyData.TakeSnapshot();
        LoadOpponent(0, _onComplete);
    }

    void LoadOpponent(int _idx, Action _onComplete)
    {
        if (_idx >= MyData.Opponents.Length)
        {
            _onComplete();
            return;
        }

        if (string.IsNullOrEmpty(MyData.Opponents[_idx]))
        {
            Opponents.Add(MyData.MakeBot(SystemData.Pvp_Bot_Rate[_idx]));
            LoadOpponent(_idx + 1, _onComplete);
            return;
        }

        Where where = new Where();
        where.Equal("GamerInDate", MyData.Opponents[_idx]);
        SendQueue.Enqueue(Backend.GameData.Get, PvpData.TableName, where, 1, callback =>
        {
            if (!Check(callback))
                return;

            PvpData data = new PvpData();
            data.SetData(callback.FlattenRows()[0]);
            Opponents.Add(data);
            LoadOpponent(_idx + 1, _onComplete);
        });
    }

    // 지금 스냅샷으로 내 공개 행 저장 (점수는 _withScore 일 때만)
    void SaveMyData(Action _onComplete, bool _withScore = false)
    {
        MyData.TakeSnapshot();
        BackendManager.Instance.BackendGameData.UpdateGameData(PvpData.TableName, MyData.RowInDate, UserManager.Instance.UserInfo.inDate, MyData.GetParam(_withScore), callback =>
        {
            if (Check(callback))
                _onComplete();
        });
    }

    static bool Check(BackendReturnObject _bro)
    {
        if (!_bro.IsSuccess())
            BackendManager.Instance.BackendError.ShowErrPopup(_bro);
        return _bro.IsSuccess();
    }
}
