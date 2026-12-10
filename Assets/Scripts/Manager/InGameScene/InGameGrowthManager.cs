using System;
using System.Collections.Generic;
using UnityEngine;

// 성장 : 골드 강화, 레벨업 + 스탯 포인트 강화, 전직. 스탯은 InGameBuffManager 에 출처별 key 로 반영
// 강화 요청 수(_count)는 x1/x10/x100/MAX(int.MaxValue). 가진 재화로 되는 만큼만 올리고 올린 레벨 수를 돌려줌
public class InGameGrowthManager : MonoBehaviour
{
    public static InGameGrowthManager Instance { get; private set; }

    // 골드 강화/레벨/스탯 포인트/전직이 바뀌면
    public Action OnChangeGrowth = null;

    Dictionary<int, List<GoldUpgradeData>> goldDatas = null;
    Dictionary<int, List<StatPointData>> statPointDatas = null;
    List<CharLevelData> levelDatas = null;

    UserGrowthData UserGrowthData => UserManager.Instance.UserGrowthData;
    UserProfileData UserProfileData => UserManager.Instance.UserProfileData;

    void Awake()
    {
        Instance = this;
    }

    // InGameBuffManager.Setup 이후
    public void Setup()
    {
        DataManager dataManager = DataManager.Instance;
        goldDatas = LevelRangeData.Group(dataManager.GoldUpgradeData.Datas.Values, x => x.Gold_Id);
        statPointDatas = LevelRangeData.Group(dataManager.StatPointData.Datas.Values, x => x.StatPoint_Id);
        levelDatas = LevelRangeData.Group(dataManager.CharLevelData.Datas.Values, x => 0)[0];
        foreach (int goldId in goldDatas.Keys)
            ApplyGold(goldId);
        foreach (int statPointId in statPointDatas.Keys)
            ApplyStatPoint(statPointId);
        ApplyJob();
    }

    // ------------------------------------------------------------------ 골드 강화
    public IEnumerable<int> GoldIds => goldDatas.Keys;
    public GoldUpgradeData GetGoldData(int _goldId, int _level) => LevelRangeData.Find(goldDatas[_goldId], _level);
    public int GetGoldLevel(int _goldId) => UserGrowthData.GoldLevels.GetValueOrDefault(_goldId);

    public double GetGoldStat(int _goldId, int _level)
    {
        GoldUpgradeData data = GetGoldData(_goldId, _level);
        return data.GetValue(data.Upgrade_Stat_Value, data.Upgrade_Stat_Increase_Value, _level);
    }

    // Open_Gold_Id 가 최대 레벨이어야 열림
    public bool IsGoldOpen(int _goldId)
    {
        int openId = goldDatas[_goldId][0].Open_Gold_Id;
        return openId == 0 || GetGoldLevel(openId) >= goldDatas[openId][0].Max_Gold;
    }

    public (int count, double cost) GetGoldUpgrade(int _goldId, int _count)
    {
        GoldUpgradeData data = goldDatas[_goldId][0];
        return LevelRangeData.Afford(GetGoldLevel(_goldId), data.Max_Gold, _count, ItemManager.Instance.GetItemCount(data.Upgrade_Goods_Id), level =>
        {
            GoldUpgradeData levelData = GetGoldData(_goldId, level);
            return levelData.GetValue(levelData.Upgrade_Goods_Value, levelData.Upgrade_Goods_Increase_Value, level);
        });
    }

    public int UpgradeGold(int _goldId, int _count)
    {
        (int count, double cost) = GetGoldUpgrade(_goldId, _count);
        ItemManager.Instance.UseItem(goldDatas[_goldId][0].Upgrade_Goods_Id, cost);
        UserGrowthData.GoldLevels[_goldId] = GetGoldLevel(_goldId) + count;
        UserManager.Instance.AddSaveUserData(UserGrowthData);
        ApplyGold(_goldId);
        OnChangeGrowth?.Invoke();
        InGameMissionManager.Instance.AddCount(MissionCondition.GoldUpgrade, count);
        return count;
    }

    void ApplyGold(int _goldId)
    {
        InGameBuffManager buffManager = InGameBuffManager.Instance;
        buffManager.SetBuff(buffManager.BuffStatus.GoldUpgradeStatData, goldDatas[_goldId][0].Upgrade_Stat_Id, $"Gold_{_goldId}", GetGoldStat(_goldId, GetGoldLevel(_goldId)));
    }

    // ------------------------------------------------------------------ 레벨업 (경험치), 레벨업마다 스탯 포인트
    public int MaxLevel => levelDatas[0].Max_Level;
    public int GetLevelUpStatPoint(int _level) => LevelRangeData.Find(levelDatas, _level).LevelUp_Reward_Stat_Point;

    public (int count, double cost) GetLevelUp(int _count)
    {
        return LevelRangeData.Afford(UserProfileData.Level, MaxLevel, _count, ItemManager.Instance.GetItemCount(levelDatas[0].LevelUp_Goods_Id), level =>
        {
            CharLevelData data = LevelRangeData.Find(levelDatas, level);
            return data.GetValue(data.LevelUp_Goods_Value, data.LevelUp_Goods_Increase_Value, level);
        });
    }

    public int LevelUp(int _count)
    {
        (int count, double cost) = GetLevelUp(_count);
        ItemManager.Instance.UseItem(levelDatas[0].LevelUp_Goods_Id, cost);
        for (int i = 0; i < count; i++)
            UserGrowthData.StatPoint += GetLevelUpStatPoint(UserProfileData.Level + i);
        UserProfileData.Level += count;
        UserManager.Instance.AddSaveUserData(UserProfileData);
        UserManager.Instance.AddSaveUserData(UserGrowthData);
        OnChangeGrowth?.Invoke();
        return count;
    }

    // ------------------------------------------------------------------ 스탯 포인트 강화
    public IEnumerable<int> StatPointIds => statPointDatas.Keys;
    public StatPointData GetStatPointData(int _id, int _level) => LevelRangeData.Find(statPointDatas[_id], _level);
    public int GetStatPointLevel(int _id) => UserGrowthData.StatPointLevels.GetValueOrDefault(_id);
    public bool IsStatPointOpen(int _id) => UserProfileData.Level >= statPointDatas[_id][0].Open_CharLevel;

    public double GetStatPointStat(int _id, int _level)
    {
        StatPointData data = GetStatPointData(_id, _level);
        return data.GetValue(data.Upgrade_Stat_Value, data.Upgrade_Stat_Increase_Value, _level);
    }

    public (int count, double cost) GetStatPointUpgrade(int _id, int _count)
    {
        return LevelRangeData.Afford(GetStatPointLevel(_id), statPointDatas[_id][0].Max_Level, _count, UserGrowthData.StatPoint, level => GetStatPointData(_id, level).Upgrade_Goods_Value);
    }

    public int UpgradeStatPoint(int _id, int _count)
    {
        (int count, double cost) = GetStatPointUpgrade(_id, _count);
        UserGrowthData.StatPoint -= (int)cost;
        UserGrowthData.StatPointLevels[_id] = GetStatPointLevel(_id) + count;
        UserManager.Instance.AddSaveUserData(UserGrowthData);
        ApplyStatPoint(_id);
        OnChangeGrowth?.Invoke();
        return count;
    }

    // 쓴 포인트를 모두 돌려받음
    public void ResetStatPoint()
    {
        foreach (KeyValuePair<int, int> pair in UserGrowthData.StatPointLevels)
        {
            for (int level = 0; level < pair.Value; level++)
                UserGrowthData.StatPoint += GetStatPointData(pair.Key, level).Upgrade_Goods_Value;
        }
        UserGrowthData.StatPointLevels.Clear();
        UserManager.Instance.AddSaveUserData(UserGrowthData);
        foreach (int statPointId in statPointDatas.Keys)
            ApplyStatPoint(statPointId);
        OnChangeGrowth?.Invoke();
    }

    void ApplyStatPoint(int _id)
    {
        InGameBuffManager buffManager = InGameBuffManager.Instance;
        buffManager.SetBuff(buffManager.BuffStatus.StatPointStatData, statPointDatas[_id][0].Upgrade_Stat_Id, $"StatPoint_{_id}", GetStatPointStat(_id, GetStatPointLevel(_id)));
    }

    // ------------------------------------------------------------------ 전직 : 시련 던전을 다음 단계의 Open_Dungeon_Step 까지 깨면
    public JobData CurJobData => DataManager.Instance.JobData.GetData(UserProfileData.JobTier);
    // 최종 전직이면 null
    public JobData NextJobData => DataManager.Instance.JobData.GetData(UserProfileData.JobTier + 1);
    public bool CanJobAdvance => NextJobData != null && UserManager.Instance.UserDungeonData.GetStep(DungeonType.Job) >= NextJobData.Open_Dungeon_Step;

    // 외형은 MainCharacter 가 OnChangeGrowth 에서 교체
    public void JobAdvance()
    {
        UserProfileData.JobTier++;
        UserManager.Instance.AddSaveUserData(UserProfileData);
        ApplyJob();
        OnChangeGrowth?.Invoke();
    }

    // 단계마다 스탯 종류가 다를 수 있어 전 단계 스탯을 지우고 현재 단계 스탯
    void ApplyJob()
    {
        InGameBuffManager buffManager = InGameBuffManager.Instance;
        StatManagedData jobStatData = buffManager.BuffStatus.JobStatData;
        foreach (JobData data in DataManager.Instance.JobData.Datas.Values)
        {
            foreach (StatType statType in data.Reward_Stat_Id)
                buffManager.ReleaseBuff(jobStatData, statType, "Job");
        }
        JobData jobData = CurJobData;
        for (int i = 0; i < jobData.Reward_Stat_Id.Length; i++)
            buffManager.SetBuff(jobStatData, jobData.Reward_Stat_Id[i], "Job", jobData.Reward_Stat_Value[i]);
    }
}
