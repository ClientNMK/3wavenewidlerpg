using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public class InGameSkillData
{
    public SkillData SkillData;
    public int DataId;
    public int SlotNum;
    // 스킬 프리팹 이름 (Resources/Prefabs/Skill)
    public string ResourceKey;
    public float CoolTimeLength;
    // 타겟이 이 거리 안이어야 사용
    public float SkillRange;
    // 1타 피해 = EventInstigator 의 공격력 x DamageRate
    public double DamageRate;
    public float CoolTime = 0f;
    // 스킬을 사용하는 캐릭터 (메인 캐릭터, PVP 상대 등)
    public CharacterBase EventInstigator = null;

    public InGameSkillData(SkillData _skillData, int _slotNum, CharacterBase _eventInstigator)
    {
        SkillData = _skillData;
        DataId = _skillData.Skill_Id;
        SlotNum = _slotNum;
        ResourceKey = $"Skill_{DataId:000}";
        CoolTimeLength = _skillData.Cool_Time;
        SkillRange = _skillData.Skill_Range;
        DamageRate = _skillData.Damage_Rate;
        EventInstigator = _eventInstigator;
    }

    public void ResetCoolTime()
    {
        CoolTime = CoolTimeLength;
    }
}

// 스킬 장착/쿨타임/사용. 즉시 발동 : 캐릭터는 하던 행동을 계속하고 스킬 오브젝트(SkillBase)만 생성
// 레벨 : 스킬석으로 강화, 메인 캐릭터의 피해 배율과 보유 효과(보유한 스킬만)가 레벨 값 (SkillChart 레벨 구간)
// 장착 스킬을 사용 캐릭터(EventInstigator)와 함께 한 목록에 두므로, PVP 상대의 스킬도 EquipSkill 로 넣으면 같이 처리됨
public class InGameSkillManager : MonoBehaviour
{
    public static InGameSkillManager Instance { get; private set; }

    public List<InGameSkillData> EquipSkills = new();
    // 연출 중인 스킬 오브젝트
    List<SkillBase> activeSkills = new();

    public Action<InGameSkillData> OnEquipSkill = null;
    public Action<InGameSkillData> OnUnequipSkill = null;
    public Action<InGameSkillData> OnUseSkill = null;
    public Action OnChangePreset = null;
    public Action OnChangeSkillLevel = null;

    // 메인 캐릭터의 자동 사용 여부 (그 외 캐릭터는 항상 자동)
    public bool IsAutoSkill = true;
    bool isCountSkillCooltime = true;
    // 스킬 그림 표시 여부 (이펙트 옵션, 절전 모드). 꺼도 쿨타임/판정은 그대로
    public bool IsActiveSkillRenderer { get; private set; } = true;

    // 스킬 Id 별 레벨 구간
    Dictionary<int, List<SkillData>> skillDatas = null;
    UserSkillData UserSkillData => UserManager.Instance.UserSkillData;

    void Awake()
    {
        Instance = this;
    }

    // InGameBuffManager.Setup 이후 (보유 효과). 전직하면 새로 생긴 스킬의 보유 효과
    public void Setup()
    {
        skillDatas = LevelRangeData.Group(DataManager.Instance.SkillData.Datas.Values, x => x.Skill_Id);
        EquipSkills.Clear();
        isCountSkillCooltime = true;
        EquipPreset();
        ApplySkillHaves();
        InGameGrowthManager.Instance.OnChangeGrowth += ApplySkillHaves;
    }

    // 현재 프리셋의 슬롯별 스킬 Id (0 = 빈 슬롯)
    public int[] EquipSkillIds => UserManager.Instance.UserSkillData.EquipSkills[UserManager.Instance.UserSkillData.PresetNum];

    // 현재 프리셋의 스킬을 메인 캐릭터에 장착
    void EquipPreset()
    {
        int[] skillIds = EquipSkillIds;
        for (int slot = 0; slot < skillIds.Length; slot++)
        {
            if (skillIds[slot] > 0)
                EquipSkill(CreateMainSkillData(slot, skillIds[slot]));
        }
    }

    // 프리셋을 바꿔 쿨타임을 건너뛰지 못하게 새로 장착한 스킬은 쿨타임부터
    public void ChangePreset(int _presetNum)
    {
        CharacterBase mainCharacter = InGameCharacterManager.Instance.MainCharacter;
        for (int slot = 0; slot < UserSkillData.SlotCount; slot++)
            UnequipSkill(mainCharacter, slot);

        UserSkillData userSkillData = UserManager.Instance.UserSkillData;
        userSkillData.PresetNum = _presetNum;
        UserManager.Instance.AddSaveUserData(userSkillData);
        EquipPreset();
        foreach (InGameSkillData skill in EquipSkills)
        {
            if (skill.EventInstigator == mainCharacter)
                skill.ResetCoolTime();
        }
        OnChangePreset?.Invoke();
    }

    // 현재 프리셋의 슬롯에 장착 (있던 스킬은 교체). 새로 장착한 스킬은 쿨타임부터
    public void EquipSkill(int _slotNum, int _skillId)
    {
        EquipSkillIds[_slotNum] = _skillId;
        UserManager.Instance.AddSaveUserData(UserManager.Instance.UserSkillData);
        InGameSkillData skillData = CreateMainSkillData(_slotNum, _skillId);
        skillData.ResetCoolTime();
        EquipSkill(skillData);
    }

    // 메인 캐릭터 스킬은 레벨의 피해 배율
    InGameSkillData CreateMainSkillData(int _slotNum, int _skillId)
    {
        return new InGameSkillData(GetSkillData(_skillId), _slotNum, InGameCharacterManager.Instance.MainCharacter) { DamageRate = GetSkillDamageRate(_skillId, GetSkillLevel(_skillId)) };
    }

    // 보유한 액티브 스킬을 피해 배율 높은 순으로 슬롯 1 부터
    public void RecommendSkills()
    {
        List<int> skillIds = SkillDatas.Where(x => x.Skill_Type == SkillType.Active && IsOwnedSkill(x))
            .OrderByDescending(x => GetSkillDamageRate(x.Skill_Id, GetSkillLevel(x.Skill_Id))).Select(x => x.Skill_Id).ToList();
        for (int slot = 0; slot < UserSkillData.SlotCount; slot++)
        {
            if (slot < skillIds.Count && EquipSkillIds[slot] != skillIds[slot])
                EquipSkill(slot, skillIds[slot]);
            else if (slot >= skillIds.Count && EquipSkillIds[slot] > 0)
                UnequipSkill(slot);
        }
    }

    // ------------------------------------------------------------------ 레벨
    // 스킬마다 첫 구간 (이름, 아이콘, 전직 등 레벨과 무관한 값)
    public IEnumerable<SkillData> SkillDatas => skillDatas.Values.Select(x => x[0]);
    public SkillData GetSkillData(int _skillId, int _level = 1) => LevelRangeData.Find(skillDatas[_skillId], _level);
    public bool IsOwnedSkill(SkillData _skillData) => _skillData.Open_Job <= UserManager.Instance.UserProfileData.JobTier;
    public int GetSkillLevel(int _skillId) => UserSkillData.Levels.GetValueOrDefault(_skillId, 1);
    public bool IsMaxSkillLevel(int _skillId) => GetSkillLevel(_skillId) >= skillDatas[_skillId][0].Max_Level;

    public double GetSkillDamageRate(int _skillId, int _level)
    {
        SkillData data = GetSkillData(_skillId, _level);
        return data.GetValue(data.Damage_Rate, data.Damage_Rate_Increase_Value, _level);
    }

    public double GetSkillHaveStat(int _skillId, int _level)
    {
        SkillData data = GetSkillData(_skillId, _level);
        return data.GetValue(data.Have_Stat_Value, data.Have_Stat_Increase_Value, _level);
    }

    public bool CanEnhanceSkill(int _skillId)
    {
        SkillData data = GetSkillData(_skillId, GetSkillLevel(_skillId));
        return !IsMaxSkillLevel(_skillId) && ItemManager.Instance.GetItemCount(data.Upgrade_Goods_Id) >= data.Upgrade_Goods_Value;
    }

    // 장착 중인 메인 캐릭터 스킬의 피해 배율도 바로
    public void EnhanceSkill(int _skillId)
    {
        int level = GetSkillLevel(_skillId);
        SkillData data = GetSkillData(_skillId, level);
        ItemManager.Instance.UseItem(data.Upgrade_Goods_Id, data.Upgrade_Goods_Value);
        UserSkillData.Levels[_skillId] = level + 1;
        UserManager.Instance.AddSaveUserData(UserSkillData);
        ApplySkillHave(GetSkillData(_skillId));
        foreach (InGameSkillData skill in EquipSkills)
        {
            if (skill.DataId == _skillId && skill.EventInstigator == InGameCharacterManager.Instance.MainCharacter)
                skill.DamageRate = GetSkillDamageRate(_skillId, level + 1);
        }
        OnChangeSkillLevel?.Invoke();
    }

    void ApplySkillHaves()
    {
        foreach (SkillData skillData in SkillDatas)
            ApplySkillHave(skillData);
    }

    void ApplySkillHave(SkillData _skillData)
    {
        if (!IsOwnedSkill(_skillData))
            return;

        int level = GetSkillLevel(_skillData.Skill_Id);
        InGameBuffManager buffManager = InGameBuffManager.Instance;
        buffManager.SetBuff(buffManager.BuffStatus.SkillStatData, GetSkillData(_skillData.Skill_Id, level).Have_Stat_Id, $"Skill_{_skillData.Skill_Id}", GetSkillHaveStat(_skillData.Skill_Id, level));
    }

    public void UnequipSkill(int _slotNum)
    {
        EquipSkillIds[_slotNum] = 0;
        UserManager.Instance.AddSaveUserData(UserManager.Instance.UserSkillData);
        UnequipSkill(InGameCharacterManager.Instance.MainCharacter, _slotNum);
    }

    // 같은 캐릭터의 같은 슬롯에 있던 스킬은 교체
    public void EquipSkill(InGameSkillData _skillData)
    {
        UnequipSkill(_skillData.EventInstigator, _skillData.SlotNum);
        EquipSkills.Add(_skillData);
        OnEquipSkill?.Invoke(_skillData);
    }

    public void UnequipSkill(CharacterBase _eventInstigator, int _slotNum)
    {
        InGameSkillData skillData = EquipSkills.Find(x => x.EventInstigator == _eventInstigator && x.SlotNum == _slotNum);
        if (skillData == null)
            return;

        EquipSkills.Remove(skillData);
        OnUnequipSkill?.Invoke(skillData);
    }

    // 연출/판정은 스킬 오브젝트가 EventInstigator 기준으로 처리
    public void UseSkill(InGameSkillData _skillData)
    {
        CharacterBase eventInstigator = _skillData.EventInstigator;
        if (_skillData.CoolTime > 0 || !eventInstigator.IsValidTarget || eventInstigator.State == State.Dead || eventInstigator.State == State.Pause)
            return;

        _skillData.ResetCoolTime();
        SkillBase skill = ObjectPoolManager.Instance.GetObject<SkillBase>("Skill", _skillData.ResourceKey);
        skill.SetActiveRenderer(IsActiveSkillRenderer);
        skill.OnRelease = ReleaseActiveSkill;
        activeSkills.Add(skill);
        skill.UseSkill(_skillData);
        OnUseSkill?.Invoke(_skillData);
    }

    void ReleaseActiveSkill(SkillBase _skill)
    {
        activeSkills.Remove(_skill);
    }

    // Release 가 목록에서 빼므로 뒤에서부터
    public void ReleaseAllActiveSkills()
    {
        for (int i = activeSkills.Count - 1; i >= 0; i--)
            activeSkills[i].Release();
    }

    // 연출 중인 스킬과 이후 사용하는 스킬 모두에 적용
    public void SetActiveSkillRenderer(bool _active)
    {
        IsActiveSkillRenderer = _active;
        foreach (SkillBase skill in activeSkills)
            skill.SetActiveRenderer(_active);
    }

    public void SetActiveSkillCooltimeCounting(bool _active)
    {
        isCountSkillCooltime = _active;
    }

    void FixedUpdate()
    {
        if (!isCountSkillCooltime)
            return;

        foreach (InGameSkillData skill in EquipSkills)
        {
            if (skill.CoolTime > 0)
                skill.CoolTime -= Time.fixedDeltaTime;
        }

        // 자동 스킬 : 쿨타임 끝났고 타겟이 사거리 안이면 1개씩 사용
        foreach (InGameSkillData skill in EquipSkills)
        {
            CharacterBase eventInstigator = skill.EventInstigator;
            if (skill.CoolTime > 0 || !eventInstigator.IsValidTarget)
                continue;
            if (eventInstigator.State == State.Dead || eventInstigator.State == State.Pause)
                continue;
            if (!IsAutoSkill && eventInstigator == InGameCharacterManager.Instance.MainCharacter)
                continue;
            if (Vector2.Distance(eventInstigator.transform.position, eventInstigator.Target.transform.position) > skill.SkillRange)
                continue;

            UseSkill(skill);
            break;
        }
    }
}
