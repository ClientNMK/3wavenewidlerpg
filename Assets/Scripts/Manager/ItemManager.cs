using System;
using System.Collections.Generic;
using System.Linq;

public enum DataId
{
    Gold = 1,
    Exp,
    Jewel,
    // 유료 재화 상품에 딸려 쌓이고, 마일리지 상점에서 씀
    Mileage = 5,
    // 유료 재화 : 현금으로만 사고, 패키지·보석은 이걸로 삼
    Cash = 100,
    GuildCoin = 301,
}

public class RewardData
{
    public int DataId;
    public double Count;
    public RewardData(int _dataId, double _count) { DataId = _dataId; Count = _count; }
}

// 모든 아이템 지급/소모 진입점. ItemType 별로 해당 UserData 에 반영 후 저장 등록.
// 유물(조각 강화, 만렙 후 남은 조각 반환), 장비(장착·강화·합성), 뽑기(유물·장비 소환), 대장간 제작 장비(제작·장착·분해)도 여기서.
// 보유 효과는 "Relic_{Id}"·"EquipHave_{Id}", 장착 효과는 "Equip_{종류}"·"Craft_{종류}" 로 InGameBuffManager 에 반영
public class ItemManager : Singleton<ItemManager>
{
    // 채팅에 알리는 장비 등급 (신화 이상)
    const int SummonNoticeGrade = 5;

    public Action<ItemData, double> OnAddItem = null;
    // 유물 강화/소환하면
    public Action OnChangeRelic = null;
    // 장비 획득/장착/강화/합성하면
    public Action OnChangeEquipment = null;
    // 대장간 제작/제작 장비 장착하면
    public Action OnChangeCraft = null;

    Dictionary<int, List<RelicData>> relicDatas = null;
    // 종류별 장비 (Data_Id 순 = 등급·번호 순. 합성하면 다음 장비)
    Dictionary<EquipType, List<EquipmentData>> equipmentDatas = null;
    // 뽑기 종류별 소환 레벨 (SummonChart)
    Dictionary<SummonType, List<SummonData>> summonDatas = null;

    UserRelicData UserRelicData => UserManager.Instance.UserRelicData;
    UserEquipmentData UserEquipmentData => UserManager.Instance.UserEquipmentData;
    UserCraftData UserCraftData => UserManager.Instance.UserCraftData;

    // InGameScene 시작 시 InGameBuffManager.Setup 이후 (보유·장착 효과 반영)
    public void Setup()
    {
        relicDatas = LevelRangeData.Group(DataManager.Instance.RelicData.Datas.Values, x => x.Relic_Id);
        foreach (int relicId in relicDatas.Keys)
            ApplyRelic(relicId);

        equipmentDatas = new();
        foreach (EquipmentData data in DataManager.Instance.EquipmentData.Datas.Values)
        {
            if (!equipmentDatas.TryGetValue(data.Equip_Type, out List<EquipmentData> list))
                equipmentDatas.Add(data.Equip_Type, list = new List<EquipmentData>());
            list.Add(data);
        }
        foreach (KeyValuePair<EquipType, List<EquipmentData>> pair in equipmentDatas)
        {
            pair.Value.Sort((a, b) => a.Data_Id.CompareTo(b.Data_Id));
            foreach (EquipmentData data in pair.Value)
                ApplyEquipmentHave(data);
            ApplyEquip(pair.Key);
        }

        summonDatas = new();
        foreach (SummonData data in DataManager.Instance.SummonData.Datas.Values)
        {
            if (!summonDatas.TryGetValue(data.Summon_Type, out List<SummonData> list))
                summonDatas.Add(data.Summon_Type, list = new List<SummonData>());
            list.Add(data);
        }

        foreach (int kind in DataManager.Instance.CraftEquipData.Datas.Keys)
            ApplyCraft(kind);
    }

    public void AddItem(ItemData _itemData, double _addValue, List<RewardData> _resultDatas = null)
    {
        _addValue = Math.Truncate(_addValue);
        switch (_itemData.Item_Type)
        {
            case ItemType.Goods:
                UserManager.Instance.UserGoodsData.AddCount(_itemData.Data_Id, _addValue);
                UserManager.Instance.AddSaveUserData(UserManager.Instance.UserGoodsData);
                break;
            case ItemType.Equipment:
                AddEquipment((EquipmentData)_itemData, (int)_addValue);
                SaveEquipment();
                break;
        }
        OnAddItem?.Invoke(_itemData, _addValue);

        // 보상 팝업 표시용 결과 합산
        if (_resultDatas != null)
        {
            RewardData rewardData = _resultDatas.Find(x => x.DataId == _itemData.Data_Id);
            if (rewardData == null)
                _resultDatas.Add(new RewardData(_itemData.Data_Id, _addValue));
            else
                rewardData.Count += _addValue;
        }
    }

    public void AddItems(IEnumerable<RewardData> _rewardDatas, List<RewardData> _resultDatas = null)
    {
        foreach (RewardData rewardData in _rewardDatas)
            AddItem(GetItemData(rewardData.DataId), rewardData.Count, _resultDatas);
    }

    // 스테이지 몬스터 처치 보상 : 골드/경험치 + 확률 드롭 (메인 캐릭터의 획득량/드롭 증가 스탯 적용)
    public void DropStageItems(StageData _stageData)
    {
        Status status = InGameBuffManager.Instance.BuffStatus.TotalStatus;
        AddItem(GetItemData((int)DataId.Gold), _stageData.Gold_Value * (1 + status.GetValue(StatType.Gold_Per)));
        AddItem(GetItemData((int)DataId.Exp), _stageData.Exp_Value * (1 + status.GetValue(StatType.Exp_Per)));
        for (int i = 0; i < _stageData.DropItem_Id.Length; i++)
        {
            if (UnityEngine.Random.value < _stageData.DropItem_Rate[i])
                AddItem(GetItemData(_stageData.DropItem_Id[i]), _stageData.DropItem_Value[i]);
        }
    }

    // 던전 확률 드랍 _count 회 : 회마다 Drop_Rate 확률로 장신구 1개 (등급은 Drop_Grade_Rate 비율, 그 등급 장신구 중 무작위)
    public void DropDungeonItems(DungeonData _dungeonData, int _count, List<RewardData> _resultDatas)
    {
        for (int i = 0; i < _count; i++)
        {
            if (UnityEngine.Random.value >= _dungeonData.Drop_Rate)
                continue;

            double pick = UnityEngine.Random.value * _dungeonData.Drop_Grade_Rate.Sum();
            int idx = Array.FindIndex(_dungeonData.Drop_Grade_Rate, x => (pick -= x) < 0);
            // Random.value 가 1 이면 비율이 있는 마지막 등급
            int grade = (idx >= 0 ? idx : Array.FindLastIndex(_dungeonData.Drop_Grade_Rate, x => x > 0)) + 1;
            List<EquipmentData> datas = DataManager.Instance.EquipmentData.Datas.Values.Where(x => x.IsAccessory && x.Grade == grade).ToList();
            AddItem(datas[UnityEngine.Random.Range(0, datas.Count)], 1, _resultDatas);
        }
    }

    // 하루 한 번 (KST 0시 이후 처음) 던전 입장권 충전
    public void RechargeDungeonTickets()
    {
        UserDungeonData userDungeonData = UserManager.Instance.UserDungeonData;
        if (TimeManager.Instance.GetCurrentTimeStamp() < userDungeonData.NextChargeTimestamp)
            return;

        userDungeonData.NextChargeTimestamp = TimeManager.Instance.GetNextDailyResetTimeStamp(TimeManager.Instance.GetCurrentDateTime());
        foreach (WorldData worldData in DataManager.Instance.WorldData.Datas.Values)
        {
            if (worldData.Daily_Charge <= 0)
                continue;

            double addCount = worldData.Daily_Charge;
            if (worldData.Daily_Charge_Limit > 0)
                addCount = Math.Min(addCount, worldData.Daily_Charge_Limit - GetItemCount(worldData.Goods_Id));
            if (addCount > 0)
                AddItem(GetItemData(worldData.Goods_Id), addCount);
        }
        UserManager.Instance.AddSaveUserData(userDungeonData);
    }

    public bool UseItem(int _dataId, double _count)
    {
        if (GetItemCount(_dataId) < _count)
            return false;

        AddItem(GetItemData(_dataId), -_count);
        return true;
    }

    public double GetItemCount(int _dataId)
    {
        return UserManager.Instance.UserGoodsData.GetCount(_dataId);
    }

    // DataId 대역별로 차트 분기 (아이템 종류 추가 시 확장)
    public ItemData GetItemData(int _dataId)
    {
        if (_dataId >= EquipmentData.IdStart)
            return DataManager.Instance.EquipmentData.GetData(_dataId);
        return DataManager.Instance.GoodsData.GetData(_dataId);
    }

    // ------------------------------------------------------------------ 유물 : 같은 유물 조각 Upgrade_Goods_Value 개로 강화. 종류(일반·고급)마다 소환, 앞 종류를 모두 만렙하면 다음 종류
    // 유물 소환 종류 (RelicChart Relic_Type 순, 종류가 늘면 같이 늘어남)
    public IEnumerable<SummonType> GetRelicSummonTypes() => relicDatas.Values.Select(x => SummonType.Relic + x[0].Relic_Type - 1).Distinct();
    public IEnumerable<int> GetRelicIds(SummonType _type) => relicDatas.Keys.Where(x => SummonType.Relic + relicDatas[x][0].Relic_Type - 1 == _type);
    public bool IsOpenRelic(SummonType _type) => _type == SummonType.Relic || IsAllMaxRelic(_type - 1);
    public bool IsAllMaxRelic(SummonType _type) => GetRelicIds(_type).All(IsMaxRelic);
    public bool IsMaxRelic(int _relicId) => GetRelicLevel(_relicId) >= relicDatas[_relicId][0].Max_Level;
    public RelicData GetRelicData(int _relicId, int _level) => LevelRangeData.Find(relicDatas[_relicId], _level);
    public int GetRelicLevel(int _relicId) => UserRelicData.Levels.GetValueOrDefault(_relicId);
    public int GetRelicCount(int _relicId) => UserRelicData.Counts.GetValueOrDefault(_relicId);
    public bool IsOwnedRelic(int _relicId) => GetRelicLevel(_relicId) > 0 || GetRelicCount(_relicId) > 0;

    public double GetRelicStat(int _relicId, int _level)
    {
        RelicData data = GetRelicData(_relicId, _level);
        return data.GetValue(data.Have_Stat_Value, data.Have_Stat_Increase_Value, _level);
    }

    public bool CanEnhanceRelic(int _relicId)
    {
        return !IsMaxRelic(_relicId) && GetRelicCount(_relicId) >= GetRelicData(_relicId, GetRelicLevel(_relicId)).Upgrade_Goods_Value;
    }

    public void EnhanceRelic(int _relicId)
    {
        EnhanceRelicOne(_relicId);
        SaveRelic();
    }

    // _type 유물을 조각이 모자랄 때까지 전부
    public void EnhanceAllRelics(SummonType _type)
    {
        foreach (int relicId in GetRelicIds(_type))
        {
            while (CanEnhanceRelic(relicId))
                EnhanceRelicOne(relicId);
        }
        SaveRelic();
    }

    // 만렙 유물의 남은 조각 -> 다이아 (조각 1개 = 1회 소환 비용)
    public double GetRelicReturnJewel(int _relicId)
    {
        SystemData systemData = DataManager.Instance.SystemData;
        SummonType type = SummonType.Relic + relicDatas[_relicId][0].Relic_Type - 1;
        return GetRelicCount(_relicId) * systemData.Summon_Cost[type][0] / systemData.Summon_Number[type][0];
    }

    public void ReturnRelic(int _relicId, List<RewardData> _resultDatas)
    {
        AddItem(GetItemData((int)DataId.Jewel), GetRelicReturnJewel(_relicId), _resultDatas);
        UserRelicData.Counts[_relicId] = 0;
        SaveRelic();
    }

    void EnhanceRelicOne(int _relicId)
    {
        int level = GetRelicLevel(_relicId);
        UserRelicData.Counts[_relicId] = GetRelicCount(_relicId) - GetRelicData(_relicId, level).Upgrade_Goods_Value;
        UserRelicData.Levels[_relicId] = level + 1;
        ApplyRelic(_relicId);
    }

    void ApplyRelic(int _relicId)
    {
        InGameBuffManager buffManager = InGameBuffManager.Instance;
        buffManager.SetBuff(buffManager.BuffStatus.RelicStatData, relicDatas[_relicId][0].Have_Stat_Id, $"Relic_{_relicId}", GetRelicStat(_relicId, GetRelicLevel(_relicId)));
    }

    void SaveRelic()
    {
        UserManager.Instance.AddSaveUserData(UserRelicData);
        OnChangeRelic?.Invoke();
    }

    // ------------------------------------------------------------------ 장비 : 장착, 장비석 강화, 합성(여분 Merge_Count 개 -> 다음 장비 1개)
    public List<EquipmentData> GetEquipmentDatas(EquipType _type) => equipmentDatas[_type];
    public int GetEquipmentLevel(int _dataId) => UserEquipmentData.Levels.GetValueOrDefault(_dataId);
    public int GetEquipmentCount(int _dataId) => UserEquipmentData.Counts.GetValueOrDefault(_dataId);
    public bool IsOwnedEquipment(int _dataId) => GetEquipmentLevel(_dataId) > 0;
    public int GetEquipId(EquipType _type) => UserEquipmentData.EquipIds[(int)_type - 1];

    // 합성 결과 (마지막 장비면 null)
    public EquipmentData GetNextEquipment(EquipmentData _data)
    {
        List<EquipmentData> datas = equipmentDatas[_data.Equip_Type];
        int idx = datas.IndexOf(_data) + 1;
        return idx < datas.Count ? datas[idx] : null;
    }

    public bool CanMergeEquipment(EquipmentData _data) => GetNextEquipment(_data) != null && GetEquipmentCount(_data.Data_Id) >= _data.Merge_Count;

    public void Equip(EquipmentData _data)
    {
        UserEquipmentData.EquipIds[(int)_data.Equip_Type - 1] = _data.Data_Id;
        ApplyEquip(_data.Equip_Type);
        SaveEquipment();
    }

    // 장비(또는 장신구) 종류마다 장착 효과가 가장 큰 보유 장비로 (바뀐 게 있으면 true)
    public bool AutoEquip(bool _isAccessory)
    {
        bool isChanged = false;
        foreach (KeyValuePair<EquipType, List<EquipmentData>> pair in equipmentDatas)
        {
            if (pair.Key >= EquipType.Ring != _isAccessory)
                continue;

            EquipmentData best = null;
            foreach (EquipmentData data in pair.Value)
            {
                if (IsOwnedEquipment(data.Data_Id) && (best == null || data.GetEquipStat(GetEquipmentLevel(data.Data_Id)) > best.GetEquipStat(GetEquipmentLevel(best.Data_Id))))
                    best = data;
            }
            if (best == null || GetEquipId(pair.Key) == best.Data_Id)
                continue;

            UserEquipmentData.EquipIds[(int)pair.Key - 1] = best.Data_Id;
            ApplyEquip(pair.Key);
            isChanged = true;
        }
        if (isChanged)
            SaveEquipment();
        return isChanged;
    }

    public void EnhanceEquipment(EquipmentData _data)
    {
        int level = GetEquipmentLevel(_data.Data_Id);
        UseItem(_data.Upgrade_Goods_Id, _data.GetUpgradeCost(level));
        UserEquipmentData.Levels[_data.Data_Id] = level + 1;
        ApplyEquipmentHave(_data);
        if (GetEquipId(_data.Equip_Type) == _data.Data_Id)
            ApplyEquip(_data.Equip_Type);
        SaveEquipment();
    }

    public void MergeEquipment(EquipmentData _data)
    {
        MergeEquipmentOne(_data);
        SaveEquipment();
    }

    // 장비(또는 장신구)를 낮은 것부터 (합성으로 생긴 다음 장비도 이어서). 합성한 게 있으면 true
    public bool MergeAllEquipments(bool _isAccessory)
    {
        bool isMerged = false;
        foreach (KeyValuePair<EquipType, List<EquipmentData>> pair in equipmentDatas)
        {
            if (pair.Key >= EquipType.Ring != _isAccessory)
                continue;

            foreach (EquipmentData data in pair.Value)
            {
                while (CanMergeEquipment(data))
                {
                    MergeEquipmentOne(data);
                    isMerged = true;
                }
            }
        }
        if (isMerged)
            SaveEquipment();
        return isMerged;
    }

    void MergeEquipmentOne(EquipmentData _data)
    {
        UserEquipmentData.Counts[_data.Data_Id] = GetEquipmentCount(_data.Data_Id) - _data.Merge_Count;
        AddEquipment(GetNextEquipment(_data), 1);
    }

    // 처음 얻으면 Lv.1, 이후는 합성용 여분
    void AddEquipment(EquipmentData _data, int _count)
    {
        if (!IsOwnedEquipment(_data.Data_Id))
        {
            UserEquipmentData.Levels[_data.Data_Id] = 1;
            ApplyEquipmentHave(_data);
            _count--;
        }
        UserEquipmentData.Counts[_data.Data_Id] = GetEquipmentCount(_data.Data_Id) + _count;
    }

    void ApplyEquipmentHave(EquipmentData _data)
    {
        InGameBuffManager buffManager = InGameBuffManager.Instance;
        if (IsOwnedEquipment(_data.Data_Id))
            buffManager.SetBuff(buffManager.BuffStatus.EquipItemStatData, _data.Have_Stat_Id, $"EquipHave_{_data.Data_Id}", _data.GetHaveStat(GetEquipmentLevel(_data.Data_Id)));
    }

    void ApplyEquip(EquipType _type)
    {
        int equipId = GetEquipId(_type);
        if (equipId == 0)
            return;

        EquipmentData data = DataManager.Instance.EquipmentData.GetData(equipId);
        InGameBuffManager buffManager = InGameBuffManager.Instance;
        buffManager.SetBuff(buffManager.BuffStatus.EquipItemStatData, data.Equip_Stat_Id, $"Equip_{_type}", data.GetEquipStat(GetEquipmentLevel(equipId)));
    }

    void SaveEquipment()
    {
        UserManager.Instance.AddSaveUserData(UserEquipmentData);
        OnChangeEquipment?.Invoke();
    }

    // ------------------------------------------------------------------ 뽑기 : 장비는 종류별 누적 소환 횟수로 소환 레벨, 레벨별 확률 (SummonRateChart). 유물은 만렙 아닌 유물 중 같은 확률
    public int GetSummonCount(SummonType _type) => UserEquipmentData.SummonCounts[(int)_type - 1];

    // 마지막 레벨을 넘으면 마지막 레벨
    public SummonData GetSummonLevelData(SummonType _type) => summonDatas[_type].Find(x => GetSummonCount(_type) < x.Exp_End) ?? summonDatas[_type][summonDatas[_type].Count - 1];

    public List<SummonRateData> GetSummonRates(SummonType _type) => GetSummonRates(_type, GetSummonLevelData(_type).Summon_Level);

    public List<SummonRateData> GetSummonRates(SummonType _type, int _level)
    {
        return new List<SummonRateData>(DataManager.Instance.SummonRateData.Datas.Values).FindAll(x => x.Summon_Type == _type && x.Level == _level);
    }

    public int GetSummonMaxLevel(SummonType _type) => summonDatas[_type].Count;

    // SystemChart 의 _type 소환 _idx 버튼으로 소환 (나온 유물 Id·장비 Id). 소환 레벨이 오르면 지난 레벨들의 보상
    public List<int> SummonItems(SummonType _type, int _idx, int _multiple)
    {
        SystemData systemData = DataManager.Instance.SystemData;
        RewardData cost = systemData.GetSummonCost(_type, _idx, _multiple);
        UseItem(cost.DataId, cost.Count);
        int count = systemData.GetSummonCount(_type, _idx, _multiple);
        List<int> results = new();
        if (_type >= SummonType.Relic)
        {
            List<int> relicIds = GetRelicIds(_type).Where(x => !IsMaxRelic(x)).ToList();
            for (int i = 0; i < count; i++)
            {
                int id = relicIds[UnityEngine.Random.Range(0, relicIds.Count)];
                UserRelicData.Counts[id] = GetRelicCount(id) + 1;
                results.Add(id);
            }
            SaveRelic();
            return results;
        }

        List<SummonRateData> rates = GetSummonRates(_type);
        float total = 0f;
        foreach (SummonRateData rate in rates)
            total += rate.Rate;
        for (int i = 0; i < count; i++)
        {
            float pick = UnityEngine.Random.value * total;
            int id = (rates.Find(x => (pick -= x.Rate) < 0f) ?? rates[rates.Count - 1]).Item_Id;
            AddEquipment(DataManager.Instance.EquipmentData.GetData(id), 1);
            results.Add(id);
        }

        int prevCount = GetSummonCount(_type);
        UserEquipmentData.SummonCounts[(int)_type - 1] += count;
        InGameMissionManager.Instance.AddCount(MissionCondition.SummonEquipment, count);
        // 한 번 소환에 가장 높은 장비 하나만
        EquipmentData best = null;
        foreach (int id in results)
        {
            EquipmentData data = DataManager.Instance.EquipmentData.GetData(id);
            if (best == null || data.Grade > best.Grade)
                best = data;
        }
        if (best.Grade >= SummonNoticeGrade)
            BackendManager.Instance.BackendChat.SendSummonNotice(best.Data_Id);
        foreach (SummonData data in summonDatas[_type])
        {
            if (prevCount < data.Exp_End && data.Exp_End <= GetSummonCount(_type))
                AddItem(GetItemData(data.Reward_Id), data.Reward_Value);
        }
        SaveEquipment();
        return results;
    }

    // ------------------------------------------------------------------ 대장간 : 누적 제작 횟수로 제작 레벨(CraftChart), 열린 칸 종류 중 하나를 그 레벨의 등급 확률·레벨 범위로 제작
    // 마지막 레벨을 넘으면 마지막 레벨
    public CraftData GetCraftLevelData()
    {
        Dictionary<int, CraftData> datas = DataManager.Instance.CraftData.Datas;
        int level = 1;
        while (datas.ContainsKey(level + 1) && UserCraftData.Count >= datas[level].Exp_End)
            level++;
        return datas[level];
    }

    public bool IsCraftOpen(int _kind) => GetCraftLevelData().Craft_Level >= DataManager.Instance.CraftEquipData.GetData(_kind).Open_Level;

    public CraftItem GetCraftItem(int _kind) => UserCraftData.GetItem(_kind);

    // 1회 제작 (비용 확인은 부르는 쪽). 장착·분해는 따로
    public CraftItem Craft()
    {
        RewardData cost = DataManager.Instance.SystemData.Craft_Cost;
        UseItem(cost.DataId, cost.Count);
        CraftData levelData = GetCraftLevelData();
        List<int> kinds = DataManager.Instance.CraftEquipData.Datas.Keys.Where(IsCraftOpen).ToList();
        double pick = UnityEngine.Random.value * levelData.Grade_Rate.Sum();
        int idx = Array.FindIndex(levelData.Grade_Rate, x => (pick -= x) < 0);
        // Random.value 가 1 이면 확률이 있는 마지막 등급
        int grade = (idx >= 0 ? idx : Array.FindLastIndex(levelData.Grade_Rate, x => x > 0)) + 1;
        CraftItem item = new(kinds[UnityEngine.Random.Range(0, kinds.Count)], grade, UnityEngine.Random.Range(levelData.Item_Level_Min, levelData.Item_Level_Max + 1));

        UserCraftData.Count++;
        UserManager.Instance.AddSaveUserData(UserCraftData);
        OnChangeCraft?.Invoke();
        return item;
    }

    public void EquipCraft(CraftItem _item)
    {
        UserCraftData.SetItem(_item);
        ApplyCraft(_item.Kind);
        UserManager.Instance.AddSaveUserData(UserCraftData);
        OnChangeCraft?.Invoke();
    }

    public void DismantleCraft(CraftItem _item)
    {
        RewardData reward = DataManager.Instance.SystemData.Craft_Dismantle_Reward[_item.Grade - 1];
        AddItem(GetItemData(reward.DataId), reward.Count);
    }

    public double GetCraftStat(CraftItem _item) => DataManager.Instance.CraftEquipData.GetData(_item.Kind).GetStat(_item);

    // _item 을 장착했을 때의 전투력
    public double GetCraftCombatPower(CraftItem _item)
    {
        InGameBuffManager buffManager = InGameBuffManager.Instance;
        CraftEquipData data = DataManager.Instance.CraftEquipData.GetData(_item.Kind);
        return buffManager.GetCombatPower(buffManager.BuffStatus.EquipItemStatData, data.Stat_Id, $"Craft_{_item.Kind}", data.GetStat(_item));
    }

    void ApplyCraft(int _kind)
    {
        CraftItem item = GetCraftItem(_kind);
        if (item.Grade == 0)
            return;

        InGameBuffManager buffManager = InGameBuffManager.Instance;
        buffManager.SetBuff(buffManager.BuffStatus.EquipItemStatData, DataManager.Instance.CraftEquipData.GetData(_kind).Stat_Id, $"Craft_{_kind}", GetCraftStat(item));
    }
}
