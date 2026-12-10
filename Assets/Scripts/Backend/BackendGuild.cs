using System;
using System.Collections.Generic;
using BackEnd;
using BackEnd.Leaderboard;
using LitJson;

public enum GuildPosition
{
    Master = 1,
    ViceMaster,
    Member,
}

// 길드 (뒤끝 길드 + 메타 : notice, flag, symbol, color, power, level). 경험치 = 길드 재화 goods1 (내 길드만 불러옴)
public class GuildInfo
{
    public string InDate;
    public string Name;
    public string MasterNickname;
    public int MemberCount;
    public bool IsAutoJoin;
    public string Notice = string.Empty;
    public int Flag;
    public int Symbol;
    public int Color;
    // 길드원 전투력 합 (길드장·부길드장이 열 때 갱신, 공성전 매칭용)
    public double Power;
    public int Level = 1;
    public double Exp;

    // Guild_Level_Exp : 레벨별 누적 경험치 (1레벨 = 0)
    public static int GetLevel(double _exp)
    {
        double[] exps = DataManager.Instance.SystemData.Guild_Level_Exp;
        int level = 1;
        while (level < exps.Length && _exp >= exps[level])
            level++;
        return level;
    }
}

public class GuildMember
{
    public string GamerInDate;
    public string Nickname;
    public GuildPosition Position;
    public string LastLogin;
    // 아직 공개 행을 안 쓴 길드원은 null
    public GuildMemberData Data;
}

// 공개 테이블 GuildMemberData (유저당 1행, 본인만 씀) : 길드원·상대 길드가 읽는 전투 스냅샷과 기록
public class GuildMemberData
{
    public const string TableName = "GuildMemberData";

    public string RowInDate;
    public string GuildInDate = string.Empty;
    public string Nickname = string.Empty;
    public int JobTier;
    public int Level;
    // 스테이지 랭킹 (0 = 순위 없음)
    public int Rank;
    public double Power;
    public double Attack;
    public double Hp;
    public double AttackSpeed;
    public double MoveSpeed;
    public double CriPer;
    public double CriDmgPer;
    public double SummonAttackPer;
    public double SummonHpPer;
    public int[] Summons = new int[UserSummonData.SlotCount];
    // 출석·기부한 날 (그날의 다음 초기화 시각), 기부 종류별 그날 횟수
    public long AttendDay;
    public long DonateDay;
    public int[] DonateCounts = new int[2];
    // 주간 기여 (길드 경험치) : WeekKey 가 이번 주가 아니면 0
    public long WeekKey;
    public double WeeklyExp;
    // 길드 보스 : BossWeek 가 이번 주일 때의 누적 피해·최고 피해·받은 단계 보상(비트), BossDay 가 오늘일 때의 도전 횟수
    public long BossWeek;
    public double BossDamage;
    public double BossBest;
    public int BossClaims;
    public long BossDay;
    public int BossTries;
    // 공성전 : SiegeDay 가 오늘일 때의 공격 횟수
    public long SiegeDay;
    public int SiegeTries;

    public void SetData(JsonData _json)
    {
        RowInDate = _json["inDate"].ToString();
        GuildInDate = GameUtils.GameUtils.TryParse<string>("GuildInDate", _json);
        Nickname = GameUtils.GameUtils.TryParse<string>("Nickname", _json);
        JobTier = GameUtils.GameUtils.TryParse<int>("JobTier", _json);
        Level = GameUtils.GameUtils.TryParse<int>("Level", _json);
        Rank = GameUtils.GameUtils.TryParse<int>("Rank", _json);
        Power = GameUtils.GameUtils.TryParse<double>("Power", _json);
        Attack = GameUtils.GameUtils.TryParse<double>("Attack", _json);
        Hp = GameUtils.GameUtils.TryParse<double>("Hp", _json);
        AttackSpeed = GameUtils.GameUtils.TryParse<double>("AttackSpeed", _json);
        MoveSpeed = GameUtils.GameUtils.TryParse<double>("MoveSpeed", _json);
        CriPer = GameUtils.GameUtils.TryParse<double>("CriPer", _json);
        CriDmgPer = GameUtils.GameUtils.TryParse<double>("CriDmgPer", _json);
        SummonAttackPer = GameUtils.GameUtils.TryParse<double>("SummonAttackPer", _json);
        SummonHpPer = GameUtils.GameUtils.TryParse<double>("SummonHpPer", _json);
        for (int i = 0; i < Summons.Length; i++)
            Summons[i] = GameUtils.GameUtils.TryParse<int>(_json["Summons"][i].ToString());
        AttendDay = GameUtils.GameUtils.TryParse<long>("AttendDay", _json);
        DonateDay = GameUtils.GameUtils.TryParse<long>("DonateDay", _json);
        for (int i = 0; i < DonateCounts.Length; i++)
            DonateCounts[i] = GameUtils.GameUtils.TryParse<int>(_json["DonateCounts"][i].ToString());
        WeekKey = GameUtils.GameUtils.TryParse<long>("WeekKey", _json);
        WeeklyExp = GameUtils.GameUtils.TryParse<double>("WeeklyExp", _json);
        BossWeek = GameUtils.GameUtils.TryParse<long>("BossWeek", _json);
        BossDamage = GameUtils.GameUtils.TryParse<double>("BossDamage", _json);
        BossBest = GameUtils.GameUtils.TryParse<double>("BossBest", _json);
        BossClaims = GameUtils.GameUtils.TryParse<int>("BossClaims", _json);
        BossDay = GameUtils.GameUtils.TryParse<long>("BossDay", _json);
        BossTries = GameUtils.GameUtils.TryParse<int>("BossTries", _json);
        SiegeDay = GameUtils.GameUtils.TryParse<long>("SiegeDay", _json);
        SiegeTries = GameUtils.GameUtils.TryParse<int>("SiegeTries", _json);
    }

    public Param GetParam()
    {
        Param param = new Param();
        param.Add("GuildInDate", GuildInDate);
        param.Add("Nickname", Nickname);
        param.Add("JobTier", JobTier);
        param.Add("Level", Level);
        param.Add("Rank", Rank);
        param.Add("Power", Power);
        param.Add("Attack", Attack);
        param.Add("Hp", Hp);
        param.Add("AttackSpeed", AttackSpeed);
        param.Add("MoveSpeed", MoveSpeed);
        param.Add("CriPer", CriPer);
        param.Add("CriDmgPer", CriDmgPer);
        param.Add("SummonAttackPer", SummonAttackPer);
        param.Add("SummonHpPer", SummonHpPer);
        param.Add("Summons", Summons);
        param.Add("AttendDay", AttendDay);
        param.Add("DonateDay", DonateDay);
        param.Add("DonateCounts", DonateCounts);
        param.Add("WeekKey", WeekKey);
        param.Add("WeeklyExp", WeeklyExp);
        param.Add("BossWeek", BossWeek);
        param.Add("BossDamage", BossDamage);
        param.Add("BossBest", BossBest);
        param.Add("BossClaims", BossClaims);
        param.Add("BossDay", BossDay);
        param.Add("BossTries", BossTries);
        param.Add("SiegeDay", SiegeDay);
        param.Add("SiegeTries", SiegeTries);
        return param;
    }

    // 지금 내 전투 스탯·직업·랭킹으로
    public void TakeSnapshot(int _rank)
    {
        UserProfileData profile = UserManager.Instance.UserProfileData;
        Status status = InGameBuffManager.Instance.BuffStatus.TotalStatus;
        Nickname = UserManager.Instance.UserInfo.nickname;
        JobTier = profile.JobTier;
        Level = profile.Level;
        Rank = _rank;
        Power = InGameBuffManager.Instance.CombatPower;
        Attack = status.GetValue(StatType.Attack);
        Hp = status.GetValue(StatType.Hp);
        AttackSpeed = status.GetValue(StatType.AttackSpeed);
        MoveSpeed = status.GetValue(StatType.MoveSpeed);
        CriPer = status.GetValue(StatType.Cri_Per);
        CriDmgPer = status.GetValue(StatType.Cri_Dmg_Per);
        SummonAttackPer = status.GetValue(StatType.Summon_Attack_Per);
        SummonHpPer = status.GetValue(StatType.Summon_Hp_Per);
        Array.Copy(InGameCharacterManager.Instance.EquipSummons, Summons, Summons.Length);
    }
}

// 길드 리더보드 (공성 점수)
public class GuildRankEntry
{
    public int Rank;
    public string InDate;
    public string Name;
    public double Score;
}

// 뒤끝 길드 : 내 길드·길드원(뒤끝 목록 + 공개 행), 찾기·가입·만들기·탈퇴, 관리(신청 승인·추방·임명·공지), 출석·기부
public class BackendGuild
{
    const int GoodsCount = 10;
    const int ListLimit = 20;
    const int RecommendCount = 4;
    // 공성전 매칭 : 길드 목록에서 전투력이 가장 가까운 SiegeMatchCount 곳 중 무작위
    const int SiegeListLimit = 100;
    const int SiegeMatchCount = 3;
    const int RankLimit = 50;
    // 기부 종류
    public const int DonateGold = 0;
    public const int DonateJewel = 1;

    public GuildInfo MyGuild { get; private set; }
    public GuildPosition MyPosition { get; private set; } = GuildPosition.Member;
    public List<GuildMember> Members { get; } = new();
    public GuildMemberData MyData { get; } = new();
    // 내 길드·길드원이 다시 정해지면
    public Action OnChangeGuild = null;

    public bool IsManager => MyPosition != GuildPosition.Member;
    public long Today => TimeManager.Instance.GetNextDailyResetTimeStamp(TimeManager.Instance.GetCurrentDateTime());
    public long ThisWeek => TimeManager.Instance.GetNextWeeklyResetTimeStamp(TimeManager.Instance.GetCurrentDateTime());

    // 인게임 진입 시 : 내 공개 행(없으면 생성), 랭킹, 내 길드
    public void Setup()
    {
        BackendManager.Instance.BackendGameData.GetMyData(GuildMemberData.TableName, callback =>
        {
            if (!Check(callback))
                return;

            JsonData rows = callback.FlattenRows();
            if (rows.Count > 0)
                MyData.SetData(rows[0]);
            BackendManager.Instance.BackendRank.GetMyRank(RankType.Stage, _rank =>
            {
                MyData.TakeSnapshot(_rank);
                if (rows.Count > 0)
                {
                    Refresh();
                    return;
                }
                BackendManager.Instance.BackendGameData.InsertGameData(GuildMemberData.TableName, MyData.GetParam(), inserted =>
                {
                    if (!Check(inserted))
                        return;
                    MyData.RowInDate = inserted.GetInDate();
                    Refresh();
                });
            });
        });
    }

    // 내 길드 → 경험치 → 길드원 (뒤끝 목록 + 공개 행). 내 행의 길드가 다르면 고쳐 씀
    public void Refresh(Action _onComplete = null)
    {
        SendQueue.Enqueue(Backend.Guild.GetMyGuildInfoV3, callback =>
        {
            if (!callback.IsSuccess())
            {
                // 길드 없음
                MyGuild = null;
                Members.Clear();
                SetMyGuildInDate(string.Empty);
                OnChangeGuild?.Invoke();
                _onComplete?.Invoke();
                return;
            }

            MyGuild = ParseGuild(callback.GetFlattenJSON()["guild"]);
            SendQueue.Enqueue(Backend.Guild.GetMyGuildGoodsV3, goods =>
            {
                if (!Check(goods))
                    return;
                MyGuild.Exp = GameUtils.GameUtils.TryParse<double>("totalGoods1Amount", goods.GetFlattenJSON()["goods"]);
                int metaLevel = MyGuild.Level;
                MyGuild.Level = GuildInfo.GetLevel(MyGuild.Exp);
                LoadMembers(MyGuild.InDate, _members =>
                {
                    Members.Clear();
                    Members.AddRange(_members);
                    MyPosition = _members.Find(x => x.GamerInDate == UserManager.Instance.UserInfo.inDate)?.Position ?? GuildPosition.Member;
                    SetMyGuildInDate(MyGuild.InDate);
                    UpdateMeta(metaLevel);
                    OnChangeGuild?.Invoke();
                    _onComplete?.Invoke();
                });
            });
        });
    }

    // 뒤끝 길드원 목록에 공개 행을 붙여서
    public void LoadMembers(string _guildInDate, Action<List<GuildMember>> _onComplete)
    {
        SendQueue.Enqueue(Backend.Guild.GetGuildMemberListV3, _guildInDate, callback =>
        {
            if (!Check(callback))
                return;

            List<GuildMember> members = new();
            JsonData rows = callback.FlattenRows();
            for (int i = 0; i < rows.Count; i++)
            {
                string position = rows[i]["position"].ToString();
                members.Add(new GuildMember
                {
                    GamerInDate = rows[i]["gamerInDate"].ToString(),
                    Nickname = rows[i]["nickname"].ToString(),
                    LastLogin = rows[i]["lastLogin"].ToString(),
                    Position = position == "master" ? GuildPosition.Master : position == "viceMaster" ? GuildPosition.ViceMaster : GuildPosition.Member,
                });
            }

            Where where = new Where();
            where.Equal("GuildInDate", _guildInDate);
            SendQueue.Enqueue(Backend.GameData.Get, GuildMemberData.TableName, where, ListLimit, data =>
            {
                if (!Check(data))
                    return;

                JsonData dataRows = data.FlattenRows();
                for (int i = 0; i < dataRows.Count; i++)
                {
                    GuildMember member = members.Find(x => x.GamerInDate == dataRows[i]["owner_inDate"].ToString());
                    if (member == null)
                        continue;
                    member.Data = new GuildMemberData();
                    member.Data.SetData(dataRows[i]);
                }
                _onComplete(members);
            });
        });
    }

    // 가입할 만한 길드 : 자리가 남은 길드 중 무작위 RecommendCount 개
    public void GetRecommends(Action<List<GuildInfo>> _onComplete)
    {
        SendQueue.Enqueue(Backend.Guild.GetGuildListV3, ListLimit, callback =>
        {
            if (!Check(callback))
                return;

            List<GuildInfo> guilds = new();
            JsonData rows = callback.FlattenRows();
            for (int i = 0; i < rows.Count; i++)
            {
                GuildInfo guild = ParseGuild(rows[i]);
                if (guild.MemberCount < DataManager.Instance.SystemData.Guild_Max_Member)
                    guilds.Add(guild);
            }
            for (int i = guilds.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (guilds[i], guilds[j]) = (guilds[j], guilds[i]);
            }
            _onComplete(guilds.GetRange(0, Math.Min(RecommendCount, guilds.Count)));
        });
    }

    // 이름으로 찾기 (없으면 null)
    public void Search(string _name, Action<GuildInfo> _onComplete)
    {
        SendQueue.Enqueue(Backend.Guild.GetGuildIndateByGuildNameV3, _name, callback =>
        {
            if (!callback.IsSuccess())
            {
                _onComplete(null);
                return;
            }
            GetGuild(callback.GetReturnValuetoJSON()["guildInDate"]["S"].ToString(), _onComplete);
        });
    }

    public void GetGuild(string _guildInDate, Action<GuildInfo> _onComplete)
    {
        SendQueue.Enqueue(Backend.Guild.GetGuildInfoV3, _guildInDate, callback =>
        {
            if (Check(callback))
                _onComplete(ParseGuild(callback.GetFlattenJSON()["guild"]));
        });
    }

    // 실패하면 뒤끝 에러 코드 (이름 중복 등), 성공하면 null
    public void Create(string _name, int _flag, int _symbol, int _color, bool _isAutoJoin, Action<string> _onComplete)
    {
        Param param = new Param();
        param.Add("notice", string.Empty);
        param.Add("flag", _flag);
        param.Add("symbol", _symbol);
        param.Add("color", _color);
        param.Add("power", MyData.Power);
        SendQueue.Enqueue(Backend.Guild.CreateGuildV4, _name, GoodsCount, param, callback =>
        {
            if (!callback.IsSuccess())
            {
                _onComplete(callback.GetErrorCode());
                return;
            }
            RewardData cost = DataManager.Instance.SystemData.Guild_Create_Cost;
            ItemManager.Instance.UseItem(cost.DataId, cost.Count);
            SendQueue.Enqueue(Backend.Guild.SetRegistrationValueV3, _isAutoJoin, registered => Refresh(() => _onComplete(null)));
        });
    }

    // 자유 가입이면 바로 가입, 아니면 신청 (true = 가입됨)
    public void Join(GuildInfo _guild, Action<bool> _onComplete)
    {
        SendQueue.Enqueue(Backend.Guild.ApplyGuildV3, _guild.InDate, callback =>
        {
            if (!Check(callback))
                return;
            if (_guild.IsAutoJoin)
                Refresh(() => _onComplete(MyGuild != null));
            else
                _onComplete(false);
        });
    }

    public void Leave(Action _onComplete) => SendQueue.Enqueue(Backend.Guild.WithdrawGuildV3, callback => Done(callback, _onComplete));

    // 가입 신청자 (gamerInDate, 닉네임)
    public void GetRequests(Action<List<(string inDate, string nickname)>> _onComplete)
    {
        SendQueue.Enqueue(Backend.Guild.GetApplicantsV3, callback =>
        {
            if (!Check(callback))
                return;
            List<(string, string)> requests = new();
            JsonData rows = callback.FlattenRows();
            for (int i = 0; i < rows.Count; i++)
                requests.Add((rows[i]["inDate"].ToString(), rows[i]["nickname"].ToString()));
            _onComplete(requests);
        });
    }

    public void Approve(string _gamerInDate, Action _onComplete) => SendQueue.Enqueue(Backend.Guild.ApproveApplicantV3, _gamerInDate, callback => Done(callback, _onComplete));
    public void Reject(string _gamerInDate, Action _onComplete) => SendQueue.Enqueue(Backend.Guild.RejectApplicantV3, _gamerInDate, callback => Done(callback, _onComplete));
    public void Kick(string _gamerInDate, Action _onComplete) => SendQueue.Enqueue(Backend.Guild.ExpelMemberV3, _gamerInDate, callback => Done(callback, _onComplete));
    public void SetMaster(string _gamerInDate, Action _onComplete) => SendQueue.Enqueue(Backend.Guild.NominateMasterV3, _gamerInDate, callback => Done(callback, _onComplete));
    public void SetViceMaster(string _gamerInDate, Action _onComplete) => SendQueue.Enqueue(Backend.Guild.NominateViceMasterV3, _gamerInDate, callback => Done(callback, _onComplete));
    public void ReleaseViceMaster(string _gamerInDate, Action _onComplete) => SendQueue.Enqueue(Backend.Guild.ReleaseViceMasterV3, _gamerInDate, callback => Done(callback, _onComplete));

    public void SetNotice(string _notice, Action _onComplete)
    {
        Param param = new Param();
        param.Add("notice", _notice);
        SendQueue.Enqueue(Backend.Guild.ModifyGuildV5, param, callback =>
        {
            if (!Check(callback))
                return;
            MyGuild.Notice = _notice;
            _onComplete();
        });
    }

    public bool IsAttended => MyData.AttendDay == Today;
    public int GetDonateCount(int _type) => MyData.DonateDay == Today ? MyData.DonateCounts[_type] : 0;
    public double WeeklyExp(GuildMemberData _data) => _data.WeekKey == ThisWeek ? _data.WeeklyExp : 0;
    public int AttendCount => Members.FindAll(x => x.Data != null && x.Data.AttendDay == Today).Count;

    // 하루 한 번 : 길드 코인, 길드 경험치
    public void Attend(Action<List<RewardData>> _onComplete)
    {
        double[] reward = DataManager.Instance.SystemData.Guild_Attend_Reward;
        MyData.AttendDay = Today;
        Contribute(reward[0], reward[1], _onComplete);
    }

    // 종류별 하루 Guild_Donate_Daily 번 : 비용을 내고 길드 코인, 길드 경험치
    public void Donate(int _type, Action<List<RewardData>> _onComplete)
    {
        SystemData systemData = DataManager.Instance.SystemData;
        ItemManager.Instance.UseItem(systemData.Guild_Donate_Cost[_type].DataId, systemData.Guild_Donate_Cost[_type].Count);
        if (MyData.DonateDay != Today)
        {
            MyData.DonateDay = Today;
            Array.Clear(MyData.DonateCounts, 0, MyData.DonateCounts.Length);
        }
        MyData.DonateCounts[_type]++;
        Contribute(systemData.Guild_Donate_Reward[_type][0], systemData.Guild_Donate_Reward[_type][1], _onComplete);
    }

    void Contribute(double _coin, double _exp, Action<List<RewardData>> _onComplete)
    {
        if (MyData.WeekKey != ThisWeek)
        {
            MyData.WeekKey = ThisWeek;
            MyData.WeeklyExp = 0;
        }
        MyData.WeeklyExp += _exp;
        SendQueue.Enqueue(Backend.Guild.ContributeGoodsV5, goodsType.goods1, (int)_exp, callback =>
        {
            if (!Check(callback))
                return;
            List<RewardData> rewards = new();
            ItemManager.Instance.AddItem(ItemManager.Instance.GetItemData((int)DataId.GuildCoin), _coin, rewards);
            SaveMyData(() => Refresh(() => _onComplete(rewards)));
        });
    }

    // ------------------------------------------------------------------ 길드 보스 : 길드원 주간 누적 피해 합으로 단계, 단계 보상은 주에 한 번씩
    public double BossDamage(GuildMemberData _data) => _data.BossWeek == ThisWeek ? _data.BossDamage : 0;
    public double BossBest => MyData.BossWeek == ThisWeek ? MyData.BossBest : 0;
    public int BossTriesLeft => DataManager.Instance.SystemData.Guild_Boss_Daily - (MyData.BossDay == Today ? MyData.BossTries : 0);
    public bool IsBossClaimed(int _stage) => MyData.BossWeek == ThisWeek && (MyData.BossClaims & (1 << _stage)) != 0;

    public double GuildBossDamage
    {
        get
        {
            double sum = 0;
            foreach (GuildMember member in Members)
                sum += member.Data == null ? 0 : BossDamage(member.Data);
            return sum;
        }
    }

    // 누적 피해로 지금 단계(0부터), 그 단계의 남은 체력·전체 체력. 마지막 단계를 넘으면 마지막 단계에 남은 체력 1
    public static int GetBossStage(double _damage, out double _remain, out double _hp)
    {
        double[] hps = DataManager.Instance.SystemData.Guild_Boss_Hp;
        int stage = 0;
        while (stage < hps.Length - 1 && _damage >= hps[stage])
        {
            _damage -= hps[stage];
            stage++;
        }
        _hp = hps[stage];
        _remain = Math.Max(1, _hp - _damage);
        return stage;
    }

    // 도전 시작 (끝나기 전에 나가도 1회)
    public void UseBossTry()
    {
        if (MyData.BossDay != Today)
        {
            MyData.BossDay = Today;
            MyData.BossTries = 0;
        }
        MyData.BossTries++;
    }

    // 도전이 끝나거나 소탕하면 피해를 내 주간 누적에 더해 저장 후 길드를 다시 불러옴
    public void AddBossDamage(double _damage, Action _onComplete)
    {
        ResetBossWeek();
        MyData.BossDamage += _damage;
        MyData.BossBest = Math.Max(MyData.BossBest, _damage);
        SaveMyData(() => Refresh(_onComplete));
    }

    public void ClaimBossStage(int _stage, Action<List<RewardData>> _onComplete)
    {
        ResetBossWeek();
        MyData.BossClaims |= 1 << _stage;
        RewardData reward = DataManager.Instance.SystemData.Guild_Boss_Reward[_stage];
        List<RewardData> rewards = new();
        ItemManager.Instance.AddItem(ItemManager.Instance.GetItemData(reward.DataId), reward.Count, rewards);
        SaveMyData(() => _onComplete(rewards));
    }

    void ResetBossWeek()
    {
        if (MyData.BossWeek == ThisWeek)
            return;
        MyData.BossWeek = ThisWeek;
        MyData.BossDamage = 0;
        MyData.BossBest = 0;
        MyData.BossClaims = 0;
    }

    // ------------------------------------------------------------------ 공성전 : 전투력이 비슷한 길드의 공개 행과 시뮬레이션 (상대는 모름). 승리하면 길드 재화 goods3 = 공성 점수(길드 리더보드)
    public GuildInfo SiegeEnemy { get; private set; }
    public List<GuildMemberData> SiegeEnemyMembers { get; } = new();
    public int SiegeTriesLeft => DataManager.Instance.SystemData.Guild_Siege_Daily - (MyData.SiegeDay == Today ? MyData.SiegeTries : 0);

    // 우리 쪽 : 공개 행이 있는 길드원 + 나(지금 스냅샷). 내 행은 길드를 막 바꾸면 아직 이 길드로 저장 전이라 목록에 없을 수 있음
    public List<GuildMemberData> SiegeMembers
    {
        get
        {
            MyData.TakeSnapshot(MyData.Rank);
            string myInDate = UserManager.Instance.UserInfo.inDate;
            List<GuildMemberData> members = Members.FindAll(x => x.Data != null && x.GamerInDate != myInDate).ConvertAll(x => x.Data);
            members.Add(MyData);
            return members;
        }
    }

    // 상대가 없으면 SiegeEnemy = null
    public void FindSiegeEnemy(Action _onComplete)
    {
        SendQueue.Enqueue(Backend.Guild.GetGuildListV3, SiegeListLimit, callback =>
        {
            if (!Check(callback))
                return;

            List<GuildInfo> guilds = new();
            JsonData rows = callback.FlattenRows();
            for (int i = 0; i < rows.Count; i++)
            {
                GuildInfo guild = ParseGuild(rows[i]);
                if (guild.InDate != MyGuild.InDate)
                    guilds.Add(guild);
            }
            SiegeEnemyMembers.Clear();
            if (guilds.Count == 0)
            {
                SiegeEnemy = null;
                _onComplete();
                return;
            }

            double power = MembersPower;
            guilds.Sort((a, b) => Math.Abs(a.Power - power).CompareTo(Math.Abs(b.Power - power)));
            SiegeEnemy = guilds[UnityEngine.Random.Range(0, Math.Min(SiegeMatchCount, guilds.Count))];
            LoadMembers(SiegeEnemy.InDate, _members =>
            {
                foreach (GuildMember member in _members)
                {
                    if (member.Data != null)
                        SiegeEnemyMembers.Add(member.Data);
                }
                _onComplete();
            });
        });
    }

    // 공격 시작 (끝나기 전에 나가도 1회)
    public void UseSiegeTry()
    {
        if (MyData.SiegeDay != Today)
        {
            MyData.SiegeDay = Today;
            MyData.SiegeTries = 0;
        }
        MyData.SiegeTries++;
    }

    // 보상 [승리, 패배], 이기면 공성 점수를 길드에 더함 → 저장
    public void FinishSiege(bool _isWin, Action<List<RewardData>> _onComplete)
    {
        SystemData systemData = DataManager.Instance.SystemData;
        RewardData reward = systemData.Guild_Siege_Reward[_isWin ? 0 : 1];
        List<RewardData> rewards = new();
        ItemManager.Instance.AddItem(ItemManager.Instance.GetItemData(reward.DataId), reward.Count, rewards);
        if (!_isWin)
        {
            SaveMyData(() => _onComplete(rewards));
            return;
        }
        SendQueue.Enqueue(Backend.Guild.ContributeGoodsV5, goodsType.goods3, systemData.Guild_Siege_Point, callback =>
        {
            if (Check(callback))
                SaveMyData(() => _onComplete(rewards));
        });
    }

    // 공성 점수 랭킹 (콘솔의 길드 리더보드 하나 = goods3) : 상위 RankLimit, 내 길드 (순위 없으면 null)
    public void GetSiegeRanks(Action<List<GuildRankEntry>, GuildRankEntry> _onComplete)
    {
        Backend.Leaderboard.Guild.GetLeaderboards(tables =>
        {
            if (!Check(tables))
                return;

            string uuid = tables.GetLeaderboardTableList()[0].uuid;
            Backend.Leaderboard.Guild.GetLeaderboard(uuid, RankLimit, list =>
            {
                if (!Check(list))
                    return;

                List<GuildRankEntry> entries = list.GetGuildLeaderboardList().ConvertAll(ToRankEntry);
                Backend.Leaderboard.Guild.GetMyLeaderboard(uuid, mine =>
                    _onComplete(entries, mine.IsSuccess() && mine.GetGuildLeaderboardList().Count > 0 ? ToRankEntry(mine.GetGuildLeaderboardList()[0]) : null));
            });
        });
    }

    static GuildRankEntry ToRankEntry(GuildLeaderboardItem _item) => new GuildRankEntry
    {
        Rank = GameUtils.GameUtils.TryParse<int>(_item.rank),
        InDate = _item.guildInDate,
        Name = _item.guildName,
        Score = GameUtils.GameUtils.TryParse<double>(_item.score),
    };

    // 지금 스냅샷으로 내 공개 행 저장
    public void SaveMyData(Action _onComplete = null)
    {
        MyData.TakeSnapshot(MyData.Rank);
        BackendManager.Instance.BackendGameData.UpdateGameData(GuildMemberData.TableName, MyData.RowInDate, UserManager.Instance.UserInfo.inDate, MyData.GetParam(), callback =>
        {
            if (Check(callback))
                _onComplete?.Invoke();
        });
    }

    void SetMyGuildInDate(string _guildInDate)
    {
        if (MyData.GuildInDate == _guildInDate)
            return;
        MyData.GuildInDate = _guildInDate;
        SaveMyData();
    }

    double MembersPower
    {
        get
        {
            double power = 0;
            foreach (GuildMember member in Members)
                power += member.Data?.Power ?? 0;
            return power;
        }
    }

    // 길드장·부길드장 : 길드원 전투력 합(매칭용)·레벨(목록용)이 바뀌었으면 메타 갱신
    void UpdateMeta(int _metaLevel)
    {
        if (!IsManager)
            return;
        double power = MembersPower;
        if (power == MyGuild.Power && _metaLevel == MyGuild.Level)
            return;
        MyGuild.Power = power;
        Param param = new Param();
        param.Add("power", power);
        param.Add("level", MyGuild.Level);
        SendQueue.Enqueue(Backend.Guild.ModifyGuildV5, param, callback => Check(callback));
    }

    // 성공하면 길드를 다시 불러온 뒤
    void Done(BackendReturnObject _bro, Action _onComplete)
    {
        if (Check(_bro))
            Refresh(_onComplete);
    }

    static bool Check(BackendReturnObject _bro)
    {
        if (!_bro.IsSuccess())
            BackendManager.Instance.BackendError.ShowErrPopup(_bro);
        return _bro.IsSuccess();
    }

    static GuildInfo ParseGuild(JsonData _json) => new GuildInfo
    {
        InDate = _json["inDate"].ToString(),
        Name = _json["guildName"].ToString(),
        MasterNickname = GameUtils.GameUtils.TryParse<string>("masterNickname", _json),
        MemberCount = GameUtils.GameUtils.TryParse<int>("memberCount", _json),
        IsAutoJoin = _json.ContainsKey("_immediateRegistration") && _json["_immediateRegistration"].ToString() == "True",
        Notice = _json.ContainsKey("notice") ? _json["notice"].ToString() : string.Empty,
        Flag = GameUtils.GameUtils.TryParse<int>("flag", _json),
        Symbol = GameUtils.GameUtils.TryParse<int>("symbol", _json),
        Color = GameUtils.GameUtils.TryParse<int>("color", _json),
        Power = GameUtils.GameUtils.TryParse<double>("power", _json),
        Level = Math.Max(1, GameUtils.GameUtils.TryParse<int>("level", _json)),
    };
}
