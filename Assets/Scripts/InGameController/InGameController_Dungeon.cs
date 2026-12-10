using System.Collections.Generic;
using UnityEngine;

// 던전 (InGameMapManager.DungeonData) : 입장 문구, 몬스터 1마리(Monster_Id[0])를 제한 시간 안에 처치하면 클리어 → 보상(첫 클리어 보상 따로), 입장권 1장 소모, 단계 기록,
// 클리어 문구 뒤 결과 팝업. 실패(제한 시간 초과 = 메인 캐릭터 사망)하면 실패 결과 팝업 (다음 단계 / 재도전 / 나가기는 팝업에서)
// 시련 던전(DungeonType.Job)은 소환수 없이 메인 캐릭터만 싸움
public class InGameController_Dungeon : InGameController
{
    // 시련 던전 몬스터 자리 (시련의 문 앞), 메인 캐릭터 자리
    static readonly Vector3 TrialPosition = new(1.2f, 1.85f, 0f);
    static readonly Vector3 TrialCharacterPosition = new(-3.63f, -3.75f, 0f);

    UIInGameMainStagePanel stagePanel = null;
    DungeonData dungeonData = null;
    MonsterBase monster = null;
    List<RewardData> rewards = new();
    List<RewardData> firstClearRewards = new();
    bool isClear = false;

    bool IsTrial => dungeonData.Dungeon_Type == DungeonType.Job;

    // 화면이 가려진 동안 몬스터와 우리 진영 배치 (전투 전에는 모두 대기), StartBattle 은 밝아진 뒤
    public override void Setup()
    {
        base.Setup();
        dungeonData = InGameMapManager.Instance.DungeonData;
        InGameMapManager mapManager = InGameMapManager.Instance;
        InGameCharacterManager characterManager = InGameCharacterManager.Instance;
        // 시련 던전은 시련의 문 앞, 나머지는 메인 캐릭터에서 먼 스폰 위치
        Vector3 position = IsTrial ? TrialPosition : mapManager.GetSpawnPointPosition(mapManager.GetFarSpawnPointIdxs(characterManager.MainCharacter.transform.position, 1)[0]);
        monster = characterManager.SpawnMonster(DataManager.Instance.MonsterData.GetData(dungeonData.Monster_Id[0]), dungeonData.Monster_Attack[0], dungeonData.Monster_Hp[0], position);
        if (IsTrial)
        {
            CharacterBase mainCharacter = characterManager.MainCharacter;
            mainCharacter.transform.position = TrialCharacterPosition;
            mainCharacter.LookAt(position);
            mainCharacter.UpdateSortingOrder();
        }
        else
            characterManager.SpawnArmy(position);
        InGameManager.Instance.UIInGameScene.SkillPanel.SetActiveSummon(!IsTrial);
    }

    public override void StartBattle()
    {
        gameTimeLength = dungeonData.Limit_Time;
        base.StartBattle();
        isClear = false;
        stagePanel = InGameManager.Instance.UIInGameScene.StagePanel;
        stagePanel.SetActiveBossPanel(true);
        stagePanel.SetGaugePanel(monster);
        if (!IsTrial)
            InGameCharacterManager.Instance.StartAutoSummon();

        InGameMapManager mapManager = InGameMapManager.Instance;
        StringManager stringManager = StringManager.Instance;
        InGameManager.Instance.UIInGameScene.StageNoticePanel.Show(stringManager.GetStringText("Name_DungeonLabel"), stringManager.GetStringText(mapManager.WorldData.TextCode_Name),
            stringManager.GetStringText("Msg_TimeLimitDesc", stringManager.GetStringText("Msg_DungeonStep", dungeonData.Step), gameTimeLength));
    }

    public override void StopBattle()
    {
        base.StopBattle();
        InGameCharacterManager.Instance.StopAutoSpawn();
    }

    public override void Release()
    {
        base.Release();
        stagePanel.SetActiveBossPanel(false);
        InGameManager.Instance.UIInGameScene.SkillPanel.SetActiveSummon(true);
    }

    public override void UpdateController()
    {
        base.UpdateController();
        stagePanel.SetTimePanel(gameTimer, gameTimeLength);
    }

    // 몬스터/메인 캐릭터 중 먼저 죽은 쪽으로 결과 결정
    public override void HandleCharacterDeadEnter(CharacterBase _character)
    {
        if (!isStartGame || (_character != monster && _character.CharacterType != CharacterType.MainCharacter))
            return;

        StopBattle();
        isClear = _character == monster;
        if (isClear)
            Clear();
    }

    void Clear()
    {
        UserDungeonData userDungeonData = UserManager.Instance.UserDungeonData;
        bool isFirstClear = dungeonData.Step > userDungeonData.GetStep(dungeonData.Dungeon_Type);
        if (isFirstClear)
        {
            userDungeonData.Steps[(int)dungeonData.Dungeon_Type] = dungeonData.Step;
            UserManager.Instance.AddSaveUserData(userDungeonData);
        }

        rewards.Clear();
        firstClearRewards.Clear();
        ItemManager.Instance.AddItems(dungeonData.GetRewards(), rewards);
        ItemManager.Instance.DropDungeonItems(dungeonData, 1, rewards);
        if (isFirstClear)
            ItemManager.Instance.AddItems(dungeonData.GetFirstClearRewards(), firstClearRewards);
        int ticketId = InGameMapManager.Instance.WorldData.Goods_Id;
        if (ticketId > 0)
            ItemManager.Instance.UseItem(ticketId, 1);
    }

    public override void HandleCharacterDeadComplete(CharacterBase _character)
    {
        if (_character.CharacterType == CharacterType.Monster)
        {
            InGameCharacterManager.Instance.ReleaseMonster(_character);
            if (_character == monster && isClear)
            {
                StringManager stringManager = StringManager.Instance;
                InGameManager.Instance.UIInGameScene.StageNoticePanel.Show(stringManager.GetStringText("Name_DungeonClearLabel"), stringManager.GetStringText("Name_DungeonClear"),
                    $"{stringManager.GetStringText(InGameMapManager.Instance.WorldData.TextCode_Name)}  {stringManager.GetStringText("Msg_DungeonStep", dungeonData.Step)}", () => ShowResult(true));
            }
            return;
        }

        if (!isClear)
            ShowResult(false);
    }

    void ShowResult(bool _isClear) => PopupManager.Instance.ShowPopup<UIInGameDungeonResultPopup>().ShowResult(_isClear, dungeonData, rewards, firstClearRewards);

    public override void HandleCharacterChangeHp(CharacterBase _character, BigDouble _changedValue)
    {
        if (_character == monster)
            stagePanel.SetGaugePanel(monster);
    }
}
