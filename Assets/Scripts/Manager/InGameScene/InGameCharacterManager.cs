using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 몬스터 프리팹 경로 : Resources/Prefabs/Character/Monster/{key}, 소환수 : Resources/Prefabs/Character/Summon/{GetSummonKey}
// 소환수는 현재 프리셋에 장착한 종류를 쿨타임마다 자동 소환. 슬롯 = 줄 (1열이 가장 앞), 전직하면 JobChart Summon_Id 가 열림 (없는 소환수는 처음부터)
public class InGameCharacterManager : MonoBehaviour
{
    // 메인 캐릭터 주변 소환 반경
    const float SummonRadius = 1.5f;
    // 우리 진영 대열 간격
    const float ArmySpacing = 0.7f;
    // 스냅샷 진영의 기사 : 공성전 기사에 전직 오라를 붙인 프리팹
    const string SnapshotKnightKey = "pvp_knight";
    // 스테이지 몬스터가 나오는 스폰 위치 수 (메인 캐릭터에서 먼 곳)
    const int SpawnAreaCount = 2;
    // 추천 배치 : 1열부터 이 역할 순
    static readonly SummonRole[] RecommendRoles = { SummonRole.Defense, SummonRole.Melee, SummonRole.Ranged };

    public static InGameCharacterManager Instance { get; private set; }

    public CharacterBase MainCharacter = null;
    public List<CharacterBase> Monsters = new();
    public List<CharacterBase> Summons = new();
    // 디펜스 레이드 수호석 : 탐지 거리 안에 상대가 없으면 몬스터가 향함 (레이드 밖에서는 null)
    public CharacterBase Stone = null;

    // 개별 캐릭터 이벤트를 모아서 전달 (InGameController 가 구독)
    public Action<CharacterBase> OnDeadEnter = null;
    public Action<CharacterBase> OnDeadComplete = null;
    public Action<CharacterBase, BigDouble> OnChangeHp = null;
    // 배치·프리셋이 바뀌면
    public Action OnChangeSummon = null;

    // 꺼져 있으면 새로 소환하지 않음 (이미 있는 소환수는 유지)
    public bool IsAutoSummon = true;
    // 다음 소환까지 남은 시간 (하단 소환수 슬롯 표시)
    public float SummonCoolTime { get; private set; } = 0f;
    public float SummonCoolTimeLength => (float)(MainCharacter.Status.GetValue(StatType.Summon_CoolTime) * (1 - MainCharacter.Status.GetValue(StatType.Summon_CoolTime_Reduce_Per)));

    // 현재 프리셋의 슬롯별 소환수 Id (0 = 빈 슬롯)
    public int[] EquipSummons => UserManager.Instance.UserSummonData.EquipSummons[UserManager.Instance.UserSummonData.PresetNum];

    void Awake()
    {
        Instance = this;
    }

    public void Setup()
    {
        Register(MainCharacter);
        MainCharacter.Setup();
    }

    // 몬스터·소환수 자동 스폰 중지
    public void StopAutoSpawn()
    {
        StopAllCoroutines();
    }

    public void StopAndRespawnMonsters()
    {
        StopAutoSpawn();
        StartCoroutine(CoSpawnMonsters());
    }

    // 프리팹 키 (Resources/Prefabs/Character/Summon). 풀에서 꺼낸 오브젝트의 이름도 같음
    public static string GetSummonKey(int _summonId) => $"summon_character_{_summonId:000}";

    // 프리셋 변경. 이미 있는 소환수는 그대로 두고 다음 소환부터 적용
    public void ChangeSummonPreset(int _presetNum)
    {
        UserManager.Instance.UserSummonData.PresetNum = _presetNum;
        SaveSummon();
    }

    public int GetSummonOpenJob(int _summonId) => DataManager.Instance.JobData.Datas.Values.FirstOrDefault(x => x.Summon_Id == _summonId)?.Data_Id ?? 0;
    public bool IsOpenSummon(int _summonId) => GetSummonOpenJob(_summonId) <= UserManager.Instance.UserProfileData.JobTier;

    // 다른 슬롯에 있던 소환수면 두 슬롯을 맞바꿈
    public void EquipSummon(int _slot, int _summonId)
    {
        int[] summonIds = EquipSummons;
        int prevSlot = Array.IndexOf(summonIds, _summonId);
        if (prevSlot >= 0)
            summonIds[prevSlot] = summonIds[_slot];
        summonIds[_slot] = _summonId;
        SaveSummon();
    }

    public void UnequipSummon(int _slot)
    {
        EquipSummons[_slot] = 0;
        SaveSummon();
    }

    // 쓸 수 있는 소환수를 방어 → 근접 → 원거리 순으로 1열부터
    public void RecommendSummons()
    {
        int[] summonIds = DataManager.Instance.SummonCharacterData.Datas.Values.Where(x => IsOpenSummon(x.Data_Id))
            .OrderBy(x => Array.IndexOf(RecommendRoles, x.Role)).ThenBy(x => x.Data_Id).Select(x => x.Data_Id).ToArray();
        for (int slot = 0; slot < UserSummonData.SlotCount; slot++)
            EquipSummons[slot] = slot < summonIds.Length ? summonIds[slot] : 0;
        SaveSummon();
    }

    void SaveSummon()
    {
        UserManager.Instance.AddSaveUserData(UserManager.Instance.UserSummonData);
        OnChangeSummon?.Invoke();
    }

    // StopAutoSpawn 이후 (몬스터 스폰은 멈추지 않음)
    public void StartAutoSummon()
    {
        StartCoroutine(CoSpawnSummons());
    }

    // 쿨타임마다 모자란 소환수를 채움 (스탯 변경은 다음 주기부터 반영). PVP 는 처음 대열 그대로 싸움 (채우지 않음)
    IEnumerator CoSpawnSummons()
    {
        while (true)
        {
            SummonCoolTime = SummonCoolTimeLength;
            while (SummonCoolTime > 0f)
            {
                yield return null;
                SummonCoolTime -= Time.deltaTime;
            }
            if (IsAutoSummon && InGameManager.Instance.CurInGameType != InGameType.Pvp)
                SpawnAllSummons();
        }
    }

    // 슬롯별 최대 수(Summon_Count_N)까지 모자란 만큼 메인 캐릭터 주변에 소환
    public void SpawnAllSummons()
    {
        Status status = MainCharacter.Status;
        int[] summonIds = EquipSummons;
        for (int slot = 0; slot < summonIds.Length; slot++)
        {
            if (summonIds[slot] <= 0)
                continue;

            int count = (int)status.GetValue(StatType.Summon_Count_1 + slot) - GetSummonCount(GetSummonKey(summonIds[slot]));
            for (int i = 0; i < count; i++)
                SpawnSummon(summonIds[slot]);
        }
    }

    // 소환수를 전부 소환해 _center(없으면 _enemyPosition 맞은편 = 맵 가운데 기준 반대쪽)에 4열로 배치 : 적 쪽부터 1열, 2열, 3열 슬롯의 소환수, 메인 캐릭터
    public void SpawnArmy(Vector3 _enemyPosition, Vector3? _center = null)
    {
        SpawnAllSummons();
        List<CharacterBase>[] rows = { new(), new(), new(), new() { MainCharacter } };
        int[] summonIds = EquipSummons;
        foreach (CharacterBase character in Summons)
        {
            // 프리셋을 바꾸기 전에 소환된 소환수는 맨 뒤 소환수 줄
            int slot = Array.IndexOf(summonIds, ((Character_Summon)character).SummonId);
            rows[slot >= 0 ? slot : UserSummonData.SlotCount - 1].Add(character);
        }

        ArrangeArmy(rows, _center ?? -_enemyPosition, _enemyPosition);
    }

    // 스냅샷(PvpData)의 기사(전직 외형·오라·스킬) + 슬롯별 소환수를 _center 에 _enemyPosition 을 향한 대열로 (PVP 상대, 레이드 파티원)
    public Character_Summon SpawnSnapshotArmy(PvpData _data, Team _team, Vector3 _center, Vector3 _enemyPosition)
    {
        Character_Summon knight = SpawnSummon(SnapshotKnightKey, _center);
        knight.SetJob(_data.JobTier);
        knight.Setup(null, _team, _data.Hp, _data.Attack, _data.MoveSpeed, _data.AttackSpeed);
        knight.Status.Cri_Per = _data.CriPer;
        knight.Status.Cri_Dmg_Per = _data.CriDmgPer;

        InGameSkillManager skillManager = InGameSkillManager.Instance;
        for (int slot = 0; slot < _data.Skills.Length; slot++)
        {
            int skillId = _data.Skills[slot];
            if (skillId > 0)
                skillManager.EquipSkill(new InGameSkillData(skillManager.GetSkillData(skillId, _data.SkillLevels[slot]), slot, knight) { DamageRate = skillManager.GetSkillDamageRate(skillId, _data.SkillLevels[slot]) });
        }

        List<CharacterBase>[] rows = { new(), new(), new(), new() { knight } };
        for (int slot = 0; slot < _data.Summons.Length; slot++)
        {
            int summonId = _data.Summons[slot];
            if (summonId <= 0)
                continue;

            for (int i = 0; i < _data.SummonCounts[slot]; i++)
            {
                Character_Summon summon = SpawnSummon(GetSummonKey(summonId), _center);
                summon.Setup(knight, _team, _data.Hp * _data.SummonHpPer, _data.Attack * _data.SummonAttackPer, _data.MoveSpeed * (1 + _data.SummonMoveSpeedPer),
                    _data.AttackSpeed * (1 + _data.SummonAttackSpeedPer), DataManager.Instance.SummonCharacterData.GetData(summonId));
                rows[slot].Add(summon);
            }
        }
        ArrangeArmy(rows, _center, _enemyPosition);
        return knight;
    }

    // _rows (적 쪽 줄부터) 를 _center 를 가운데로 _enemyPosition 을 향해 줄 세움 (PVP 상대 진영도 같은 대열)
    public void ArrangeArmy(List<CharacterBase>[] _rows, Vector3 _center, Vector3 _enemyPosition)
    {
        Vector3 toEnemy = (_enemyPosition - _center).normalized;
        Vector3 side = new Vector3(toEnemy.y, -toEnemy.x, 0f);
        for (int row = 0; row < _rows.Length; row++)
        {
            for (int i = 0; i < _rows[row].Count; i++)
            {
                CharacterBase character = _rows[row][i];
                Vector3 position = _center + toEnemy * (((_rows.Length - 1) * 0.5f - row) * ArmySpacing) + side * ((i - (_rows[row].Count - 1) * 0.5f) * ArmySpacing);
                character.transform.position = InGameMapManager.Instance.ClampPosition(position);
                character.LookAt(_enemyPosition);
                character.UpdateSortingOrder();
            }
        }
    }

    // 메인 캐릭터가 소환한 종류별 살아 있는 소환수 수 (풀에서 꺼낸 오브젝트의 이름 = 프리팹 키, 레이드 파티원 소환수 제외)
    public int GetSummonCount(string _key)
    {
        int count = 0;
        foreach (CharacterBase summon in Summons)
        {
            if (summon.name == _key && ((Character_Summon)summon).Owner == MainCharacter)
                count++;
        }
        return count;
    }

    public Character_Summon SpawnSummon(int _summonId)
    {
        Character_Summon summon = SpawnSummon(GetSummonKey(_summonId), MainCharacter.transform.position + (Vector3)(UnityEngine.Random.insideUnitCircle * SummonRadius));
        summon.Setup(MainCharacter, DataManager.Instance.SummonCharacterData.GetData(_summonId));
        return summon;
    }

    // 스탯·팀은 꺼낸 쪽에서 Setup (공성전은 길드원 스냅샷)
    public Character_Summon SpawnSummon(string _key, Vector3 _position)
    {
        Character_Summon summon = ObjectPoolManager.Instance.GetObject<Character_Summon>("Character/Summon", _key);
        summon.transform.SetParent(transform);
        summon.transform.position = InGameMapManager.Instance.ClampPosition(_position);
        summon.OnDeadComplete += ReleaseSummon;
        Summons.Add(summon);
        return summon;
    }

    // 공성전 성문(수비 팀)·레이드 수호석(우리 팀) : 판정만 있는 구조물. 몬스터 목록에 넣어 함께 정리
    public CharacterBase SpawnGate(BigDouble _hp, Vector3 _position, Team _team)
    {
        CharacterBase gate = ObjectPoolManager.Instance.GetObject<CharacterBase>("Character/Monster", "siege_gate");
        gate.transform.SetParent(transform);
        gate.transform.position = _position;
        gate.Team = _team;
        gate.MaxHp = gate.Hp = _hp;
        Register(gate);
        Monsters.Add(gate);
        return gate;
    }

    // 메인 캐릭터에서 먼 스폰 위치 SpawnAreaCount 곳에 종류별 Monster_Spawn_Count 마리를 번갈아 나눠 곳마다 마름모 대형으로 스폰, 전부 처치하면 다시 고름
    IEnumerator CoSpawnMonsters()
    {
        StageData stageData = InGameMapManager.Instance.StageData;
        int totalCount = 0;
        foreach (int count in stageData.Monster_Spawn_Count)
            totalCount += count;
        // 사망 연출이 끝나기를 기다리지 않고, 마지막 몬스터가 죽는 순간 다음 웨이브
        WaitUntil waitClear = new WaitUntil(() => Monsters.TrueForAll(x => x.State == State.Dead));
        while (true)
        {
            int[] pointIdxs = InGameMapManager.Instance.GetFarSpawnPointIdxs(MainCharacter.transform.position, SpawnAreaCount);
            int index = 0;
            for (int i = 0; i < stageData.Monster_Id.Length; i++)
            {
                MonsterData monsterData = DataManager.Instance.MonsterData.GetData(stageData.Monster_Id[i]);
                for (int spawn = 0; spawn < stageData.Monster_Spawn_Count[i]; spawn++, index++)
                {
                    int area = index % SpawnAreaCount;
                    int areaCount = (totalCount - area + SpawnAreaCount - 1) / SpawnAreaCount;
                    SpawnMonster(monsterData, stageData.Monster_Attack[i], stageData.Monster_Hp[i], InGameMapManager.Instance.GetSpawnPosition(pointIdxs[area], index / SpawnAreaCount, areaCount));
                }
            }
            yield return waitClear;
        }
    }

    public MonsterBase SpawnMonster(MonsterData _monsterData, BigDouble _attack, BigDouble _hp, Vector3 _position)
    {
        MonsterBase monster = ObjectPoolManager.Instance.GetObject<MonsterBase>("Character/Monster", _monsterData.Resource);
        monster.Setup(_monsterData, _attack, _hp);
        monster.transform.SetParent(transform);
        monster.transform.position = _position;
        monster.UpdateSortingOrder();
        monster.Target = MainCharacter;
        Register(monster);
        Monsters.Add(monster);
        return monster;
    }

    void Register(CharacterBase _character)
    {
        _character.OnDeadEnter += HandleDeadEnter;
        _character.OnDeadComplete += HandleDeadComplete;
        _character.OnChangeHp += HandleChangeHp;
    }

    // 메인 캐릭터가 죽으면 그 소환수도 전부 죽음 (PVP 는 소환수가 남아서 계속 싸움)
    void HandleDeadEnter(CharacterBase _character)
    {
        if (_character == MainCharacter && InGameManager.Instance.CurInGameType != InGameType.Pvp)
        {
            foreach (CharacterBase summon in Summons)
            {
                if (summon.State != State.Dead && ((Character_Summon)summon).Owner == MainCharacter)
                    summon.ChangeState(State.Dead);
            }
        }
        OnDeadEnter?.Invoke(_character);
    }
    void HandleDeadComplete(CharacterBase _character) => OnDeadComplete?.Invoke(_character);
    void HandleChangeHp(CharacterBase _character, BigDouble _changedValue) => OnChangeHp?.Invoke(_character, _changedValue);

    // _eventInstigator 의 상대 팀 중 _pivot 에서 _radius 안의 캐릭터를 _results 에 담음 (호출하는 쪽 리스트 재사용)
    // 전체 캐릭터를 팀으로 가르므로 PVP 상대는 Team 만 맞춰 등록하면 됨
    public void FindTargets(CharacterBase _eventInstigator, Vector2 _pivot, float _radius, List<CharacterBase> _results)
    {
        _results.Clear();
        float sqrRadius = _radius * _radius;

        void Check(CharacterBase _character)
        {
            if (_character.Team == _eventInstigator.Team || _character.State == State.Dead || _character.State == State.Pause)
                return;

            if (((Vector2)_character.transform.position - _pivot).sqrMagnitude < sqrRadius)
                _results.Add(_character);
        }

        Check(MainCharacter);
        foreach (CharacterBase summon in Summons)
            Check(summon);
        foreach (CharacterBase monster in Monsters)
            Check(monster);
    }

    // _finder 의 상대 팀 중 _pivot 에서 가장 가까운 캐릭터 (없으면 null)
    public CharacterBase FindNearestTarget(CharacterBase _finder, Vector2 _pivot)
    {
        CharacterBase find = null;
        float minSqrDistance = float.MaxValue;

        void Check(CharacterBase _character)
        {
            if (_character.Team == _finder.Team || _character.State == State.Dead || _character.State == State.Pause)
                return;

            float sqrDistance = ((Vector2)_character.transform.position - _pivot).sqrMagnitude;
            if (sqrDistance < minSqrDistance)
            {
                minSqrDistance = sqrDistance;
                find = _character;
            }
        }

        Check(MainCharacter);
        foreach (CharacterBase summon in Summons)
            Check(summon);
        foreach (CharacterBase monster in Monsters)
            Check(monster);
        return find;
    }

    public void ReleaseMonster(CharacterBase _monster)
    {
        _monster.Release();
        Monsters.Remove(_monster);
        ObjectPoolManager.Instance.ReturnObject(_monster.gameObject);
    }

    public void ReleaseSummon(CharacterBase _summon)
    {
        _summon.Release();
        Summons.Remove(_summon);
        ObjectPoolManager.Instance.ReturnObject(_summon.gameObject);
    }

    public void ReleaseAllSummons()
    {
        foreach (CharacterBase summon in Summons)
        {
            summon.Release();
            ObjectPoolManager.Instance.ReturnObject(summon.gameObject);
        }
        Summons.Clear();
    }

    public void ReleaseAllMonsters()
    {
        foreach (CharacterBase monster in Monsters)
        {
            monster.Release();
            ObjectPoolManager.Instance.ReturnObject(monster.gameObject);
        }
        Monsters.Clear();
    }
}
