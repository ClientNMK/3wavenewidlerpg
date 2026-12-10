using System.Collections.Generic;
using UnityEngine;

// 길드 공성전 (비실시간) : 우리 길드원(공격)과 상대 길드원(수비)의 공개 행으로 길드원마다 기사 + 장착 소환수 종류별 1마리, 스킬 없이 평타만.
// 제한 시간 안에 성문을 부수면 승리, 공격 병력이 전멸하거나 시간이 끝나면 패배 → 결과 → 일반 스테이지. 메인 캐릭터는 숨기고 카메라는 내 기사를 따라감
public class InGameController_GuildSiege : InGameController
{
    const string KnightKey = "siege_knight";
    // InGameMapManager 공성전 위치
    const int AttackPoint = 0;
    const int DefencePoint = 1;
    const int GatePoint = 2;
    // 대열 : 진영 위치가 맨 앞 줄, 한 줄 최대 LineCount
    const float Spacing = 0.6f;
    const int LineCount = 20;

    UIInGameMainStagePanel stagePanel = null;
    CharacterBase gate = null;
    CharacterBase cameraTarget = null;

    BackendGuild Guild => BackendManager.Instance.BackendGuild;
    static string GateName => StringManager.Instance.GetStringText("Name_SiegeGate");

    // 화면이 가려진 동안 맵·병력·성문 배치
    public override void Setup()
    {
        base.Setup();
        gameTimeLength = DataManager.Instance.SystemData.Guild_Siege_Time;
        Guild.UseSiegeTry();

        InGameMapManager mapManager = InGameMapManager.Instance;
        InGameCharacterManager characterManager = InGameCharacterManager.Instance;
        mapManager.SetupSiege();
        CharacterBase mainCharacter = characterManager.MainCharacter;
        mainCharacter.ChangeState(State.Pause);
        mainCharacter.gameObject.SetActive(false);

        Vector3 attackPosition = mapManager.GetSiegePointPosition(AttackPoint);
        Vector3 defencePosition = mapManager.GetSiegePointPosition(DefencePoint);
        cameraTarget = Deploy(Guild.SiegeMembers, Team.Player, attackPosition, defencePosition);
        Deploy(Guild.SiegeEnemyMembers, Team.Enemy, defencePosition, attackPosition);

        double hp = 0;
        foreach (GuildMemberData data in Guild.SiegeEnemyMembers)
            hp += data.Hp;
        gate = characterManager.SpawnGate(hp * DataManager.Instance.SystemData.Guild_Siege_Gate_Hp_Per, mapManager.GetSiegePointPosition(GatePoint), Team.Enemy);

        stagePanel = InGameManager.Instance.UIInGameScene.StagePanel;
        stagePanel.SetActiveBossPanel(true);
        stagePanel.SetGaugePanel(GateName, gate);
        stagePanel.SetTimePanel(gameTimeLength, gameTimeLength);
        InGameManager.Instance.CameraManager.Setup(cameraTarget.transform, mapManager.MapBounds);
    }

    public override void StartBattle()
    {
        base.StartBattle();
        StringManager stringManager = StringManager.Instance;
        InGameManager.Instance.UIInGameScene.StageNoticePanel.Show(stringManager.GetStringText("Name_GuildSiege"), Guild.SiegeEnemy.Name,
            stringManager.GetStringText("Msg_GuildSiegeStart", gameTimeLength));
    }

    public override void Release()
    {
        base.Release();
        stagePanel.SetActiveBossPanel(false);
        CharacterBase mainCharacter = InGameCharacterManager.Instance.MainCharacter;
        mainCharacter.gameObject.SetActive(true);
        InGameManager.Instance.CameraManager.Setup(mainCharacter.transform, InGameMapManager.Instance.MapBounds);
    }

    // 길드원마다 기사 + 소환수. 적 쪽부터 방패, 근접(기사 포함), 원거리 줄로 세움. 내 기사를 돌려줌 (수비는 null)
    CharacterBase Deploy(List<GuildMemberData> _members, Team _team, Vector3 _position, Vector3 _enemyPosition)
    {
        InGameCharacterManager characterManager = InGameCharacterManager.Instance;
        List<CharacterBase>[] groups = { new(), new(), new() };
        CharacterBase myKnight = null;
        foreach (GuildMemberData data in _members)
        {
            Character_Summon knight = characterManager.SpawnSummon(KnightKey, _position);
            knight.Setup(null, _team, data.Hp, data.Attack, data.MoveSpeed, data.AttackSpeed);
            groups[1].Add(knight);
            if (data == Guild.MyData)
                myKnight = knight;

            foreach (int summonId in data.Summons)
            {
                if (summonId <= 0)
                    continue;

                Character_Summon summon = characterManager.SpawnSummon(InGameCharacterManager.GetSummonKey(summonId), _position);
                summon.Setup(knight, _team, data.Hp * data.SummonHpPer, data.Attack * data.SummonAttackPer, data.MoveSpeed, data.AttackSpeed, DataManager.Instance.SummonCharacterData.GetData(summonId));
                groups[summon.IsShield ? 0 : string.IsNullOrEmpty(summon.ProjectileKey) ? 1 : 2].Add(summon);
            }
        }

        Vector3 toEnemy = (_enemyPosition - _position).normalized;
        Vector3 side = new Vector3(-toEnemy.y, toEnemy.x);
        int line = 0;
        foreach (List<CharacterBase> group in groups)
        {
            for (int i = 0; i < group.Count; i++)
            {
                int count = Mathf.Min(LineCount, group.Count - i / LineCount * LineCount);
                Vector3 position = _position - toEnemy * ((line + i / LineCount) * Spacing) + side * ((i % LineCount - (count - 1) * 0.5f) * Spacing);
                CharacterBase character = group[i];
                character.transform.position = InGameMapManager.Instance.ClampPosition(position);
                character.LookAt(_enemyPosition);
                character.UpdateSortingOrder();
            }
            line += (group.Count + LineCount - 1) / LineCount;
        }
        return myKnight;
    }

    // 시간이 끝나도 메인 캐릭터를 죽이지 않고 패배. 내 기사가 죽으면 살아 있는 우리 병력을 따라감
    public override void UpdateController()
    {
        if (!isCheckGameTime)
            return;

        gameTimer -= Time.fixedDeltaTime;
        stagePanel.SetTimePanel(Mathf.Max(0f, gameTimer), gameTimeLength);
        List<CharacterBase> summons = InGameCharacterManager.Instance.Summons;
        if (gameTimer <= 0f || summons.TrueForAll(x => x.Team != Team.Player || x.State == State.Dead))
        {
            Finish(false);
            return;
        }

        if (cameraTarget.State == State.Dead || !cameraTarget.gameObject.activeSelf)
        {
            cameraTarget = summons.Find(x => x.Team == Team.Player && x.State != State.Dead);
            InGameManager.Instance.CameraManager.Setup(cameraTarget.transform, InGameMapManager.Instance.MapBounds);
        }
    }

    public override void HandleCharacterChangeHp(CharacterBase _character, BigDouble _changedValue)
    {
        if (_character == gate)
            stagePanel.SetGaugePanel(GateName, gate);
    }

    // 끝난 뒤(시간 초과)에 무너진 성문은 무시
    public override void HandleCharacterDeadEnter(CharacterBase _character)
    {
        if (_character != gate || !isStartGame)
            return;

        stagePanel.SetGaugePanel(GateName, gate);
        Finish(true);
    }

    void Finish(bool _isWin)
    {
        StopBattle();

        UIInGameScene uiInGameScene = InGameManager.Instance.UIInGameScene;
        StringManager stringManager = StringManager.Instance;
        string desc = _isWin ? stringManager.GetStringText("Msg_GuildSiegePoint", DataManager.Instance.SystemData.Guild_Siege_Point) : Guild.SiegeEnemy.Name;
        Guild.FinishSiege(_isWin, _rewards => uiInGameScene.StageNoticePanel.Show(stringManager.GetStringText("Name_GuildSiege"),
            stringManager.GetStringText(_isWin ? "Msg_GuildSiegeWin" : "Msg_GuildSiegeLose"), desc,
            () => uiInGameScene.FadeInOut(() => InGameMapManager.Instance.MoveInGameStage(InGameType.Stage_Normal),
                () => PopupManager.Instance.ShowPopup<UIInGameRewardPopup>().ShowResult(_rewards))));
    }
}
