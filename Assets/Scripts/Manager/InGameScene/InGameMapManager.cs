using System;
using UnityEngine;

public class InGameMapManager : MonoBehaviour
{
    public static InGameMapManager Instance { get; private set; }

    // 맵 이미지 : Bg 아틀라스의 WorldData.World_Resource
    [SerializeField] SpriteRenderer mainGround = null;
    // 이동 범위 : 맵 바닥 모양 (벽 제외). 씬에서 편집
    [SerializeField] PolygonCollider2D moveArea = null;
    public Bounds MapBounds => mainGround.bounds;

    // 몬스터 스폰 위치 (맵 구조물). 씬에서 지정
    [SerializeField] Transform[] spawnPoints = null;

    // 공성전 맵 (Bg 아틀라스). 이동 범위·위치(공격 진영, 수비 진영, 성문)는 씬에서 편집
    const string SiegeMapResource = "bg_siege_001";
    [SerializeField] PolygonCollider2D siegeMoveArea = null;
    [SerializeField] Transform[] siegePoints = null;
    // PVP 맵 (Bg 아틀라스). 이동 범위는 스테이지와 같음
    const string PvpMapResource = "bg_pvp_001";
    PolygonCollider2D curMoveArea = null;
    // 스폰 대형의 줄 간격
    const float SpawnSpacing = 1f;
    const int FarPointCount = 3;

    // 현재 스테이지 (UserProfileData.CurStage)
    public StageData StageData { get; private set; }
    // 던전 중이면 던전의 월드
    public WorldData WorldData { get; private set; }
    // 던전 중에만
    public DungeonData DungeonData { get; private set; }

    // 보스 연속 도전 : 클리어하면 다음 스테이지 보스로 (보스 도전 중에만 의미)
    public bool IsAutoBossChallenge = false;

    void Awake()
    {
        Instance = this;
    }

    public void Setup()
    {
        StageData = DataManager.Instance.StageData.GetData(UserManager.Instance.UserProfileData.CurStage);
        WorldData = DataManager.Instance.WorldData.GetData(DungeonData != null ? (int)DungeonData.Dungeon_Type : StageData.World_Id);
        curMoveArea = moveArea;
        SetupMainGround();
    }

    // 공성전 : 맵 그림·이동 범위만 바꿈 (다음 MoveInGameStage 의 Setup 에서 원래대로)
    public void SetupSiege()
    {
        mainGround.sprite = ResourceManager.Instance.GetSprite(AtlasType.Bg, SiegeMapResource);
        curMoveArea = siegeMoveArea;
    }

    public Vector3 GetSiegePointPosition(int _pointIdx) => siegePoints[_pointIdx].position;

    // PVP : 맵 그림만 바꿈 (다음 MoveInGameStage 의 Setup 에서 원래대로)
    public void SetupPvp() => mainGround.sprite = ResourceManager.Instance.GetSprite(AtlasType.Bg, PvpMapResource);

    void SetupMainGround()
    {
        mainGround.sprite = ResourceManager.Instance.GetSprite(AtlasType.Bg, WorldData.World_Resource);
    }

    // 이동 범위 밖이면 가장 가까운 경계로 (벽을 따라 미끄러짐)
    public Vector3 ClampPosition(Vector3 _position) => curMoveArea.OverlapPoint(_position) ? _position : (Vector3)curMoveArea.ClosestPoint(_position);

    // 화면 암전 중 호출 : 전장 초기화(몬스터/소환수/스킬, 메인 캐릭터 부활), 현재 스테이지(CurStage) 또는 던전(_dungeonData) 다시 세팅 후 모드 전환
    public void MoveInGameStage(InGameType _inGameType, DungeonData _dungeonData = null)
    {
        DungeonData = _dungeonData;
        if (_inGameType == InGameType.Dungeon)
            InGameMissionManager.Instance.AddCount(MissionCondition.DungeonEnter);
        InGameCharacterManager characterManager = InGameCharacterManager.Instance;
        characterManager.ReleaseAllMonsters();
        characterManager.ReleaseAllSummons();
        InGameSkillManager.Instance.ReleaseAllActiveSkills();
        ((MainCharacter)characterManager.MainCharacter).Revive();
        Setup();
        InGameManager.Instance.UIInGameScene.StagePanel.Setup();
        InGameManager.Instance.ChangeController(_inGameType);
    }

    public Vector3 GetSpawnPointPosition(int _pointIdx) => spawnPoints[_pointIdx].position;

    // _position 에서 가장 먼 스폰 위치 FarPointCount 곳 중 서로 다른 _count 곳을 랜덤
    public int[] GetFarSpawnPointIdxs(Vector3 _position, int _count)
    {
        int[] indices = new int[spawnPoints.Length];
        for (int i = 0; i < indices.Length; i++)
            indices[i] = i;
        Array.Sort(indices, (a, b) => Vector2.Distance(spawnPoints[b].position, _position).CompareTo(Vector2.Distance(spawnPoints[a].position, _position)));
        for (int i = 0; i < _count; i++)
        {
            int pick = UnityEngine.Random.Range(i, Mathf.Min(FarPointCount, indices.Length));
            (indices[i], indices[pick]) = (indices[pick], indices[i]);
        }
        return indices[.._count];
    }

    // 스폰 위치를 중심으로 한 마름모 대형에서 _index 번째 자리 (전체 _count 마리). 줄은 맵의 쿼터뷰 방향(맵에 내접한 마름모의 변)
    public Vector3 GetSpawnPosition(int _pointIdx, int _index, int _count)
    {
        Vector2 half = MapBounds.extents;
        Vector2 toRight = new Vector2(half.x, -half.y).normalized;
        Vector2 toLeft = new Vector2(-half.x, -half.y).normalized;

        int side = Mathf.CeilToInt(Mathf.Sqrt(_count));
        float center = (side - 1) * 0.5f;
        Vector2 offset = (toRight * (_index % side - center) + toLeft * (_index / side - center)) * SpawnSpacing;
        return spawnPoints[_pointIdx].position + (Vector3)offset;
    }
}
