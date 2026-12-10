using System;
using System.Collections.Generic;
using UnityEngine;

// 보스 스테이지 (암전 중 MoveInGameStage 로 시작) : 스폰 위치 0번 맨 뒤에 보스, 그 앞에 일반 몬스터 5x2 대열, 보스 맞은편에 우리 진영(InGameCharacterManager.SpawnArmy).
// 밝아지면 몬스터 쪽을 가까이 비춘 채 문구 → 우리 진영으로 카메라 이동 → 전투. 제한 시간 안에 보스와 몬스터 전부 처치 시 클리어
public class InGameController_BossStage : InGameController
{
    const int FormationColumn = 5;
    const int FormationRow = 2;
    const float FormationSpacing = 1f;
    // 보스와 첫 줄 사이 거리
    const float BossGap = 2.5f;

    UIInGameMainStagePanel stagePanel = null;
    MonsterBase boss = null;
    bool isClear = false;

    // 화면이 가려진 동안 배치 (전투 전에는 모두 대기), StartBattle 은 밝아진 뒤
    public override void Setup()
    {
        base.Setup();
        isClear = false;
        stagePanel = InGameManager.Instance.UIInGameScene.StagePanel;

        // 대열은 맵 중앙(Vector2.zero)을 바라봄
        StageData stageData = InGameMapManager.Instance.StageData;
        Vector3 bossPosition = InGameMapManager.Instance.GetSpawnPointPosition(0);
        Vector3 forward = (-(Vector2)bossPosition).normalized;
        Vector3 side = new Vector3(-forward.y, forward.x, 0f);

        boss = SpawnMonster(stageData.Boss_Monster_Id[0], stageData.Boss_Monster_Attack[0], stageData.Boss_Monster_Hp[0], bossPosition);

        for (int row = 0; row < FormationRow; row++)
        {
            for (int col = 0; col < FormationColumn; col++)
            {
                Vector3 position = bossPosition + forward * (BossGap + row * FormationSpacing) + side * ((col - (FormationColumn - 1) * 0.5f) * FormationSpacing);
                // 일반 몬스터가 여러 종이면 번갈아
                int type = (row * FormationColumn + col) % stageData.Monster_Id.Length;
                SpawnMonster(stageData.Monster_Id[type], stageData.Monster_Attack[type], stageData.Monster_Hp[type], InGameMapManager.Instance.ClampPosition(position));
            }
        }

        InGameCharacterManager.Instance.SpawnArmy(bossPosition);

        // 카메라는 몬스터 위치 평균에서 시작
        Vector3 sum = Vector3.zero;
        foreach (CharacterBase monster in InGameCharacterManager.Instance.Monsters)
            sum += monster.transform.position;
        InGameManager.Instance.CameraManager.HoldIntro(sum / InGameCharacterManager.Instance.Monsters.Count);
    }

    // 몬스터 쪽을 비춘 채 문구 → 우리 진영으로 카메라 이동 → 전투
    public override void StartBattle()
    {
        StringManager stringManager = StringManager.Instance;
        string bossName = stringManager.GetStringText(boss.MonsterData.TextCode_Name);
        InGameManager.Instance.UIInGameScene.StageNoticePanel.Show(stringManager.GetStringText("Name_BossChallengeLabel"), stringManager.GetStringText("Msg_BossChallenge"),
            stringManager.GetStringText("Msg_TimeLimitDesc", bossName, gameTimeLength), () => InGameManager.Instance.CameraManager.MoveIntro(BeginBattle));
    }

    void BeginBattle()
    {
        base.StartBattle();
        stagePanel.SetActiveBossPanel(true);
        stagePanel.SetGaugePanel(boss);
        InGameCharacterManager.Instance.StartAutoSummon();
    }

    // 타겟 없이 대기 (탐지 거리 안에 들어오면 추적)
    MonsterBase SpawnMonster(int _monsterId, BigDouble _attack, BigDouble _hp, Vector3 _position)
    {
        MonsterBase monster = InGameCharacterManager.Instance.SpawnMonster(DataManager.Instance.MonsterData.GetData(_monsterId), _attack, _hp, _position);
        monster.Target = null;
        monster.LookAt(Vector3.zero);
        return monster;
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
    }

    public override void UpdateController()
    {
        base.UpdateController();
        stagePanel.SetTimePanel(gameTimer, gameTimeLength);
    }

    // 몬스터 전멸/메인 캐릭터 사망 중 먼저 일어난 쪽으로 결과 결정 (제한 시간 초과 = 메인 캐릭터 사망)
    public override void HandleCharacterDeadEnter(CharacterBase _character)
    {
        if (!isStartGame)
            return;

        isClear = InGameCharacterManager.Instance.Monsters.TrueForAll(x => x.State == State.Dead);
        if (isClear || _character.CharacterType == CharacterType.MainCharacter)
            StopBattle();
    }

    // 마지막 몬스터의 사망 연출이 끝나면 클리어
    public override void HandleCharacterDeadComplete(CharacterBase _character)
    {
        if (_character.CharacterType == CharacterType.Monster)
        {
            InGameCharacterManager.Instance.ReleaseMonster(_character);
            if (isClear && InGameCharacterManager.Instance.Monsters.Count == 0)
                Clear();
            return;
        }

        if (!isClear)
            InGameManager.Instance.UIInGameScene.ShowDefeat(() => InGameMapManager.Instance.MoveInGameStage(InGameType.Stage_Normal));
    }

    // 다음 스테이지로 (마지막 스테이지는 그대로 반복, 최초 클리어 보상은 최고 스테이지를 넘어갈 때만) : 클리어 문구 → 보상 → 암전 중 일반 스테이지로 (연속 도전 중이면 다음 보스, 마지막 스테이지면 끝)
    void Clear()
    {
        InGameMissionManager.Instance.AddCount(MissionCondition.BossClear);
        UserProfileData profileData = UserManager.Instance.UserProfileData;
        StageData stageData = InGameMapManager.Instance.StageData;
        StageData nextStageData = DataManager.Instance.StageData.GetData(profileData.CurStage + 1) ?? stageData;
        List<RewardData> rewards = new();
        if (nextStageData != stageData)
        {
            if (profileData.CurStage == profileData.MaxStage)
            {
                profileData.MaxStage++;
                for (int i = 0; i < stageData.First_Clear_Goods_Id.Length; i++)
                    ItemManager.Instance.AddItem(ItemManager.Instance.GetItemData(stageData.First_Clear_Goods_Id[i]), stageData.First_Clear_Value[i], rewards);
            }
            profileData.CurStage++;
            UserManager.Instance.AddSaveUserData(profileData);
        }

        StringManager stringManager = StringManager.Instance;
        UIInGameScene uiInGameScene = InGameManager.Instance.UIInGameScene;
        string stage = $"{stageData.World_Id}-{stageData.Stage_Number}";
        string desc = nextStageData == stageData ? stage : stringManager.GetStringText("Msg_StageClearDesc", stage, $"{nextStageData.World_Id}-{nextStageData.Stage_Number}");
        Action moveStage = () =>
        {
            bool isBoss = InGameMapManager.Instance.IsAutoBossChallenge && nextStageData != stageData;
            uiInGameScene.FadeInOut(() => InGameMapManager.Instance.MoveInGameStage(isBoss ? InGameType.Stage_Boss : InGameType.Stage_Normal), null, isBoss);
        };
        uiInGameScene.StageNoticePanel.Show(stringManager.GetStringText("Name_StageClearLabel"), stringManager.GetStringText("Msg_StageClear"), desc, () =>
        {
            if (rewards.Count == 0)
            {
                moveStage();
                return;
            }
            UIInGameStageResultPopup popup = PopupManager.Instance.ShowPopup<UIInGameStageResultPopup>();
            popup.ShowResult(rewards);
            popup.OnCloseOnce = moveStage;
        });
    }

    public override void HandleCharacterChangeHp(CharacterBase _character, BigDouble _changedValue)
    {
        if (_character == boss)
            stagePanel.SetGaugePanel(boss);
    }
}
