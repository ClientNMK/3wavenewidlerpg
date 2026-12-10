using System;
using System.Collections.Generic;
using BackEnd;
using BackEnd.Leaderboard;

// 랭킹 종류 = UserRankData 의 점수 컬럼 이름 (콘솔 리더보드를 이 컬럼으로 찾음)
public enum RankType
{
    Stage,
    CombatPower,
    Pvp,
}

// 랭킹 1줄. 직업은 리더보드 추가 항목(Extra : 전직 단계)에서 읽음 (다른 유저 게임 정보를 따로 불러오지 않음)
public class RankEntry
{
    public int Rank;
    public string GamerInDate;
    public string Nickname;
    // 스테이지 : 누적 스테이지, 전투력 : 자연로그 (GameUtils.RestoreBigDoubleRankScore 로 복원)
    public double Score;
    public int JobTier;
    public bool IsMine;
}

public class RankRewardData
{
    public int StartRank;
    public int EndRank;
    public List<RewardData> Rewards = new();
}

// 뒤끝 리더보드 : 점수는 UserRankData(유저당 1행, 비공개 테이블)에 UpdateMyDataAndRefreshLeaderboard 로만 씀
public class BackendRank
{
    const string TableName = "UserRankData";
    const string ExtraColumn = "Extra";
    const int ListLimit = 50;

    Dictionary<RankType, LeaderboardTableItem> leaderboards = null;
    string rowInDate = null;
    Dictionary<RankType, double> sentScores = new();

    // 정산 주기 : day, week, month, 2months~6months, infinity, custom
    // 콘솔에 리더보드를 만들기 전(PVP)은 정산 없음으로
    public string GetResetType(RankType _rankType) => leaderboards.TryGetValue(_rankType, out LeaderboardTableItem item) ? item.date : "infinity";

    // 내 행(없으면 실제 값으로 생성)과 리더보드 정보 준비 (처음 한 번).
    // 행을 먼저 만듦 : 콘솔에 리더보드가 없으면 GetLeaderboards 가 404 라서, 리더보드를 만들려면 행(컬럼)이 먼저 있어야 함
    void Prepare(Action _onComplete)
    {
        if (leaderboards != null && rowInDate != null)
        {
            _onComplete();
            return;
        }

        BackendManager.Instance.BackendGameData.GetMyData(TableName, myData =>
        {
            if (!myData.IsSuccess())
            {
                BackendManager.Instance.BackendError.ShowErrPopup(myData);
                return;
            }

            LitJson.JsonData rows = myData.FlattenRows();
            if (rows.Count > 0)
            {
                rowInDate = rows[0]["inDate"].ToString();
                GetLeaderboards(_onComplete);
                return;
            }

            BackendManager.Instance.BackendGameData.InsertGameData(TableName, GetParam(), inserted =>
            {
                if (!inserted.IsSuccess())
                {
                    BackendManager.Instance.BackendError.ShowErrPopup(inserted);
                    return;
                }
                rowInDate = inserted.GetInDate();
                GetLeaderboards(_onComplete);
            });
        });
    }

    void GetLeaderboards(Action _onComplete)
    {
        Backend.Leaderboard.User.GetLeaderboards(callback =>
        {
            if (!callback.IsSuccess())
            {
                BackendManager.Instance.BackendError.ShowErrPopup(callback);
                return;
            }

            // 리더보드 이름 규칙 : {이름}_Dev / {이름}_Kr1 (빌드 종류에 맞는 것만), 점수 컬럼 이름 = RankType
            string suffix = GameManager.Instance.IsDevelopBuild ? "_Dev" : "_Kr1";
            leaderboards = new();
            foreach (LeaderboardTableItem item in callback.GetLeaderboardTableList())
                if (item.table == TableName && item.title.EndsWith(suffix) && Enum.TryParse(item.column, out RankType rankType))
                    leaderboards[rankType] = item;
            _onComplete();
        });
    }

    // 내 행의 모든 컬럼 (처음 만들 때 실제 값이 있어야 콘솔에서 리더보드 컬럼을 고를 수 있음)
    static Param GetParam()
    {
        Param param = new Param();
        foreach (RankType rankType in Enum.GetValues(typeof(RankType)))
            param.Add(rankType.ToString(), GetMyScore(rankType));
        param.Add(ExtraColumn, UserManager.Instance.UserProfileData.JobTier.ToString());
        return param;
    }

    static double GetMyScore(RankType _rankType) => _rankType switch
    {
        RankType.Stage => UserManager.Instance.UserProfileData.MaxStage,
        RankType.CombatPower => GameUtils.GameUtils.ConvertBigDoubleRankScore(InGameBuffManager.Instance.CombatPower),
        _ => BackendManager.Instance.BackendPvp.RankScore,
    };

    // 바뀐 점수만 차례로 갱신
    public void UpdateMyScores(Action _onComplete = null)
    {
        Prepare(() => UpdateScore(0, _onComplete));
    }

    void UpdateScore(int _idx, Action _onComplete)
    {
        RankType[] rankTypes = (RankType[])Enum.GetValues(typeof(RankType));
        if (_idx >= rankTypes.Length)
        {
            _onComplete?.Invoke();
            return;
        }

        RankType rankType = rankTypes[_idx];
        double score = GetMyScore(rankType);
        // PVP 점수 0 = 들어온 적 없음·정산 시간·주간 초기화 뒤 아직 안 읽음 (안 올림). 보낸 점수도 잊어 초기화 뒤 같은 점수(시작 점수)도 다시 올림
        bool isPvpOff = rankType == RankType.Pvp && score == 0;
        if (isPvpOff)
            sentScores.Remove(rankType);
        if (isPvpOff || sentScores.TryGetValue(rankType, out double sent) && sent == score)
        {
            UpdateScore(_idx + 1, _onComplete);
            return;
        }

        Param param = new Param();
        param.Add(rankType.ToString(), score);
        param.Add(ExtraColumn, UserManager.Instance.UserProfileData.JobTier.ToString());
        void OnUpdated(BackendReturnObject _callback)
        {
            if (!_callback.IsSuccess())
            {
                BackendManager.Instance.BackendError.ShowErrPopup(_callback);
                return;
            }
            sentScores[rankType] = score;
            UpdateScore(_idx + 1, _onComplete);
        }
        // 콘솔에 리더보드를 만들기 전 : 컬럼만 써 둠 (리더보드는 행에 그 컬럼이 있어야 만들 수 있음)
        if (leaderboards.TryGetValue(rankType, out LeaderboardTableItem leaderboard))
            Backend.Leaderboard.User.UpdateMyDataAndRefreshLeaderboard(leaderboard.uuid, TableName, rowInDate, param, OnUpdated);
        else
            BackendManager.Instance.BackendGameData.UpdateGameData(TableName, rowInDate, UserManager.Instance.UserInfo.inDate, param, OnUpdated);
    }

    // 상위 목록 + 내 순위 (순위에 없으면 null)
    public void GetRankList(RankType _rankType, Action<List<RankEntry>, RankEntry> _onComplete)
    {
        UpdateMyScores(() =>
        {
            // 콘솔에 리더보드를 만들기 전(PVP)·PVP 정산 시간 : 빈 목록
            if (!leaderboards.TryGetValue(_rankType, out LeaderboardTableItem leaderboard) || _rankType == RankType.Pvp && BackendManager.Instance.BackendPvp.IsSettling)
            {
                _onComplete(new List<RankEntry>(), null);
                return;
            }
            string uuid = leaderboard.uuid;
            Backend.Leaderboard.User.GetLeaderboard(uuid, ListLimit, list =>
            {
                if (!list.IsSuccess())
                {
                    BackendManager.Instance.BackendError.ShowErrPopup(list);
                    return;
                }

                List<RankEntry> entries = list.GetUserLeaderboardList().ConvertAll(ToEntry);
                Backend.Leaderboard.User.GetMyLeaderboard(uuid, mine =>
                {
                    // 404 : 아직 순위에 없음
                    RankEntry myEntry = mine.IsSuccess() ? ToEntry(mine.GetUserLeaderboardList()[0]) : null;
                    if (myEntry != null)
                        myEntry.IsMine = true;
                    foreach (RankEntry entry in entries)
                        entry.IsMine = myEntry != null && entry.GamerInDate == myEntry.GamerInDate;
                    _onComplete(entries, myEntry);
                });
            });
        });
    }

    // 내 순위 (순위에 없으면 0)
    public void GetMyRank(RankType _rankType, Action<int> _onComplete)
    {
        Prepare(() =>
        {
            // 콘솔에 리더보드를 만들기 전(PVP) : 순위 없음
            if (!leaderboards.TryGetValue(_rankType, out LeaderboardTableItem leaderboard))
            {
                _onComplete(0);
                return;
            }
            Backend.Leaderboard.User.GetMyLeaderboard(leaderboard.uuid, mine => _onComplete(mine.IsSuccess() ? ToEntry(mine.GetUserLeaderboardList()[0]).Rank : 0));
        });
    }

    public void GetRewards(RankType _rankType, Action<List<RankRewardData>> _onComplete)
    {
        Prepare(() => Backend.Leaderboard.User.GetLeaderboardReward(leaderboards[_rankType].uuid, callback =>
        {
            List<RankRewardData> rewards = new();
            // 404 : 콘솔에 보상이 없음
            if (callback.IsSuccess())
            {
                foreach (LeaderboardRewardItem item in callback.GetLeaderboardRewardList())
                {
                    RankRewardData data = new() { StartRank = item.startRank, EndRank = item.endRank };
                    data.Rewards.Add(new RewardData(GameUtils.GameUtils.TryParse<int>(item.rewardItems["Data_Id"]), item.rewardItemCount));
                    rewards.Add(data);
                }
            }
            _onComplete(rewards);
        }));
    }

    static RankEntry ToEntry(UserLeaderboardItem _item)
    {
        return new RankEntry
        {
            Rank = GameUtils.GameUtils.TryParse<int>(_item.rank),
            GamerInDate = _item.gamerInDate,
            Nickname = _item.nickname,
            Score = GameUtils.GameUtils.TryParse<double>(_item.score),
            JobTier = GameUtils.GameUtils.TryParse<int>(_item.extraData),
        };
    }
}
