using System;
using System.Collections.Generic;
using UnityEngine;

// 미션·패스. 미션 : 각 시스템이 AddCount (몬스터 처치는 여기서), 일간(KST 0시)·주간(월요일 0시) 초기화, 보상 받으면 같은 종류의 완료 보상 미션 진행.
// 패스 : 진행 값(최고 스테이지·레벨·누적 접속 일)이 단계 Goal 이상이면 무료, 프리미엄을 샀으면 프리미엄 보상도. 날이 바뀌면 접속 미션·접속 일 +1
public class InGameMissionManager : MonoBehaviour
{
    // 날이 바뀌었는지 보는 주기 (초)
    const float ResetCheckInterval = 30f;

    public static InGameMissionManager Instance { get; private set; }

    // 미션 진행·보상, 패스 보상·구매가 바뀌면
    public Action OnChangeMission = null;

    UserMissionData UserMissionData => UserManager.Instance.UserMissionData;
    UserPassData UserPassData => UserManager.Instance.UserPassData;

    void Awake()
    {
        Instance = this;
    }

    public void Setup()
    {
        InGameCharacterManager.Instance.OnDeadEnter += _character =>
        {
            if (_character is MonsterBase)
                AddCount(MissionCondition.KillMonster);
        };
        InGameGrowthManager.Instance.OnChangeGrowth += () => OnChangeMission?.Invoke();
        InvokeRepeating(nameof(CheckReset), 0f, ResetCheckInterval);
    }

    // ------------------------------------------------------------------ 미션
    public List<MissionData> GetMissions(MissionType _type)
    {
        List<MissionData> datas = new List<MissionData>(DataManager.Instance.MissionData.Datas.Values).FindAll(x => x.Mission_Type == _type);
        datas.Sort((a, b) => a.Sort.CompareTo(b.Sort));
        return datas;
    }

    public int GetCount(MissionData _data) => UserMissionData.Counts.GetValueOrDefault(_data.Data_Id);
    public bool IsClaimed(MissionData _data) => _data.Mission_Type != MissionType.Repeat && UserMissionData.Claims.GetValueOrDefault(_data.Data_Id) > 0;
    public bool CanClaim(MissionData _data) => !IsClaimed(_data) && GetCount(_data) >= _data.Goal;
    public bool HasClaimableMission() => new List<MissionData>(DataManager.Instance.MissionData.Datas.Values).Exists(CanClaim);

    public void AddCount(MissionCondition _condition, int _count = 1)
    {
        foreach (MissionData data in DataManager.Instance.MissionData.Datas.Values)
        {
            if (data.Condition_Type == _condition)
                UserMissionData.Counts[data.Data_Id] = GetCount(data) + _count;
        }
        UserManager.Instance.AddSaveUserData(UserMissionData);
        OnChangeMission?.Invoke();
    }

    // 받을 수 있는 것 전부 (완료 보상으로 새로 받을 수 있게 된 것까지)
    public List<RewardData> ClaimAll(MissionType _type)
    {
        List<RewardData> results = new();
        List<MissionData> datas = GetMissions(_type);
        while (datas.Exists(CanClaim))
        {
            foreach (MissionData data in datas)
            {
                if (CanClaim(data))
                    ClaimOne(data, results);
            }
        }
        UserManager.Instance.AddSaveUserData(UserMissionData);
        OnChangeMission?.Invoke();
        return results;
    }

    public List<RewardData> Claim(MissionData _data)
    {
        List<RewardData> results = new();
        ClaimOne(_data, results);
        UserManager.Instance.AddSaveUserData(UserMissionData);
        OnChangeMission?.Invoke();
        return results;
    }

    void ClaimOne(MissionData _data, List<RewardData> _results)
    {
        ItemManager.Instance.AddItem(ItemManager.Instance.GetItemData(_data.Reward_Id), _data.Reward_Value, _results);
        if (_data.Mission_Type == MissionType.Repeat)
            UserMissionData.Counts[_data.Data_Id] = GetCount(_data) - _data.Goal;
        else
            UserMissionData.Claims[_data.Data_Id] = 1;
        if (_data.Condition_Type == MissionCondition.ClearMission)
            return;

        foreach (MissionData data in GetMissions(_data.Mission_Type))
        {
            if (data.Condition_Type == MissionCondition.ClearMission)
                UserMissionData.Counts[data.Data_Id] = GetCount(data) + 1;
        }
    }

    // 초기화 시각이 지났으면 그 종류의 진행·보상을 지우고 다음 시각으로. 날이 바뀌면 접속 미션·누적 접속 일
    void CheckReset()
    {
        long now = TimeManager.Instance.GetCurrentTimeStamp();
        DateTime nowDateTime = TimeManager.Instance.GetCurrentDateTime();
        bool isDaily = now >= UserMissionData.DailyResetTimestamp;
        bool isWeekly = now >= UserMissionData.WeeklyResetTimestamp;
        if (isDaily || isWeekly)
        {
            foreach (MissionData data in DataManager.Instance.MissionData.Datas.Values)
            {
                if ((isDaily && data.Mission_Type == MissionType.Daily) || (isWeekly && data.Mission_Type == MissionType.Weekly))
                {
                    UserMissionData.Counts.Remove(data.Data_Id);
                    UserMissionData.Claims.Remove(data.Data_Id);
                }
            }
            if (isDaily)
                UserMissionData.DailyResetTimestamp = TimeManager.Instance.GetNextDailyResetTimeStamp(nowDateTime);
            if (isWeekly)
                UserMissionData.WeeklyResetTimestamp = TimeManager.Instance.GetNextWeeklyResetTimeStamp(nowDateTime);
            UserManager.Instance.AddSaveUserData(UserMissionData);
        }
        if (now >= UserPassData.NextLoginTimestamp)
        {
            UserPassData.LoginDays++;
            UserPassData.NextLoginTimestamp = TimeManager.Instance.GetNextDailyResetTimeStamp(nowDateTime);
            UserManager.Instance.AddSaveUserData(UserPassData);
            AddCount(MissionCondition.Login);
        }
        else if (isDaily || isWeekly)
            OnChangeMission?.Invoke();
    }

    // ------------------------------------------------------------------ 패스
    public List<PassData> GetPasses(PassType _type)
    {
        List<PassData> datas = new List<PassData>(DataManager.Instance.PassData.Datas.Values).FindAll(x => x.Pass_Type == _type);
        datas.Sort((a, b) => a.Goal.CompareTo(b.Goal));
        return datas;
    }

    public int GetPassProgress(PassType _type)
    {
        UserProfileData profileData = UserManager.Instance.UserProfileData;
        return _type == PassType.Stage ? profileData.MaxStage : _type == PassType.Level ? profileData.Level : UserPassData.LoginDays;
    }

    public bool IsPremium(PassType _type) => UserPassData.Premiums.GetValueOrDefault((int)_type) > 0;
    public int GetPassClaims(PassData _data) => UserPassData.Claims.GetValueOrDefault(_data.Data_Id);
    bool IsReached(PassData _data) => GetPassProgress(_data.Pass_Type) >= _data.Goal;
    bool CanClaimFree(PassData _data) => IsReached(_data) && (GetPassClaims(_data) & UserPassData.FreeClaimed) == 0;
    bool CanClaimPremium(PassData _data) => IsReached(_data) && IsPremium(_data.Pass_Type) && (GetPassClaims(_data) & UserPassData.PremiumClaimed) == 0;
    public bool CanClaimPass(PassData _data) => CanClaimFree(_data) || CanClaimPremium(_data);
    public bool HasClaimablePass() => new List<PassData>(DataManager.Instance.PassData.Datas.Values).Exists(CanClaimPass);

    // 그 단계의 받을 수 있는 무료·프리미엄 보상
    public List<RewardData> ClaimPass(PassData _data)
    {
        List<RewardData> results = new();
        int claims = GetPassClaims(_data);
        if (CanClaimFree(_data))
        {
            ItemManager.Instance.AddItem(ItemManager.Instance.GetItemData(_data.Free_Reward_Id), _data.Free_Reward_Value, results);
            claims |= UserPassData.FreeClaimed;
        }
        if (CanClaimPremium(_data))
        {
            ItemManager.Instance.AddItem(ItemManager.Instance.GetItemData(_data.Premium_Reward_Id), _data.Premium_Reward_Value, results);
            claims |= UserPassData.PremiumClaimed;
        }
        UserPassData.Claims[_data.Data_Id] = claims;
        UserManager.Instance.AddSaveUserData(UserPassData);
        OnChangeMission?.Invoke();
        return results;
    }

    public void BuyPremium(PassType _type)
    {
        UserPassData.Premiums[(int)_type] = 1;
        UserManager.Instance.AddSaveUserData(UserPassData);
        OnChangeMission?.Invoke();
    }
}
