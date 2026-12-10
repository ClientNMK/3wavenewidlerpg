using UnityEngine;
using GameUtils;

// 길드 보스 (DPS 누적) : Guild_Boss_Time 초 동안 보스에게 준 피해를 길드 주간 누적에 더함.
// 보스는 죽지 않음 : 체력 줄 = 길드 단계 진행이라 단계를 넘기면 다음 단계 체력으로 채움. 시간이 끝나거나 메인 캐릭터가 죽으면 끝 → 피해 표시 → 일반 스테이지
public class InGameController_GuildBoss : InGameController
{
    UIInGameMainStagePanel stagePanel = null;
    MonsterBase boss = null;
    BigDouble damage = BigDouble.Zero;
    int stage = 0;
    bool isFinished = false;

    BackendGuild Guild => BackendManager.Instance.BackendGuild;

    // 화면이 가려진 동안 보스와 우리 진영 배치 (전투 전에는 모두 대기), StartBattle 은 밝아진 뒤
    public override void Setup()
    {
        base.Setup();
        SystemData systemData = DataManager.Instance.SystemData;
        InGameCharacterManager characterManager = InGameCharacterManager.Instance;
        stage = BackendGuild.GetBossStage(Guild.GuildBossDamage, out double remain, out double hp);
        Vector3 position = InGameMapManager.Instance.GetSpawnPointPosition(0);
        boss = characterManager.SpawnMonster(DataManager.Instance.MonsterData.GetData(systemData.Guild_Boss_Monster), characterManager.MainCharacter.MaxHp * systemData.Guild_Boss_Attack_Per, hp, position);
        boss.Hp = remain;
        characterManager.SpawnArmy(position);
    }

    public override void StartBattle()
    {
        gameTimeLength = DataManager.Instance.SystemData.Guild_Boss_Time;
        base.StartBattle();
        isFinished = false;
        damage = BigDouble.Zero;
        Guild.UseBossTry();

        stagePanel = InGameManager.Instance.UIInGameScene.StagePanel;
        stagePanel.SetActiveBossPanel(true);
        stagePanel.SetGaugePanel(boss);
        InGameCharacterManager.Instance.StartAutoSummon();

        StringManager stringManager = StringManager.Instance;
        InGameManager.Instance.UIInGameScene.StageNoticePanel.Show(stringManager.GetStringText("Name_GuildBoss"), stringManager.GetStringText(boss.MonsterData.TextCode_Name),
            stringManager.GetStringText("Msg_GuildBossStart", stage + 1, gameTimeLength));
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

    // 시간이 끝나면 메인 캐릭터를 죽이지 않고 종료
    public override void UpdateController()
    {
        if (!isCheckGameTime)
            return;

        gameTimer -= Time.fixedDeltaTime;
        stagePanel.SetTimePanel(Mathf.Max(0f, gameTimer), gameTimeLength);
        if (gameTimer <= 0f)
            Finish();
    }

    // 죽음 판정 전에 불림 : 단계를 넘기면 다음 단계 체력으로 채워서 죽지 않게
    public override void HandleCharacterChangeHp(CharacterBase _character, BigDouble _changedValue)
    {
        if (_character != boss || _changedValue >= BigDouble.Zero)
            return;

        damage += -_changedValue;
        if (boss.Hp <= BigDouble.Zero)
        {
            double[] hps = DataManager.Instance.SystemData.Guild_Boss_Hp;
            stage = Mathf.Min(stage + 1, hps.Length - 1);
            boss.MaxHp = boss.Hp = hps[stage];
        }
        stagePanel.SetGaugePanel(boss);
    }

    public override void HandleCharacterDeadEnter(CharacterBase _character)
    {
        if (_character.CharacterType == CharacterType.MainCharacter)
            Finish();
    }

    void Finish()
    {
        if (isFinished)
            return;
        isFinished = true;
        StopBattle();

        UIInGameScene uiInGameScene = InGameManager.Instance.UIInGameScene;
        StringManager stringManager = StringManager.Instance;
        Guild.AddBossDamage(damage.ToDouble(), () => uiInGameScene.StageNoticePanel.Show(stringManager.GetStringText("Name_GuildBoss"),
            stringManager.GetStringText("Msg_GuildBossDamage", damage.ToCurrencyString()), stringManager.GetStringText("Msg_GuildBossStage", stage + 1),
            () => uiInGameScene.FadeInOut(() => InGameMapManager.Instance.MoveInGameStage(InGameType.Stage_Normal))));
    }
}
