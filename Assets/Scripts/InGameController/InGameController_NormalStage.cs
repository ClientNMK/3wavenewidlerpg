// 일반 스테이지 : 시간 제한 없음, 몬스터 처치 시 킬 카운트 누적
public class InGameController_NormalStage : InGameController
{
    // 화면이 가려진 동안 소환수를 전부 소환, StartBattle 은 밝아진 뒤
    public override void Setup()
    {
        base.Setup();
        InGameCharacterManager.Instance.SpawnAllSummons();
    }

    public override void StartBattle()
    {
        isStartGame = true;
        InGameCharacterManager.Instance.StopAndRespawnMonsters();
        InGameCharacterManager.Instance.StartAutoSummon();
    }

    public override void StopBattle()
    {
        base.StopBattle();
        InGameCharacterManager.Instance.StopAutoSpawn();
    }

    public override void HandleCharacterDeadEnter(CharacterBase _character)
    {
        if (_character.CharacterType == CharacterType.MainCharacter)
        {
            StopBattle();
            return;
        }

        AddKillCount();
        ItemManager.Instance.DropStageItems(InGameMapManager.Instance.StageData);
    }

    public override void HandleCharacterDeadComplete(CharacterBase _character)
    {
        if (_character.CharacterType == CharacterType.Monster)
        {
            InGameCharacterManager.Instance.ReleaseMonster(_character);
            return;
        }

        // 메인 캐릭터 사망 : 같은 스테이지에서 재시작 (암전 중 캐릭터 재세팅, 밝아진 뒤 몬스터 재스폰)
        InGameManager.Instance.UIInGameScene.ShowDefeat(() =>
        {
            InGameCharacterManager.Instance.ReleaseAllMonsters();
            InGameCharacterManager.Instance.ReleaseAllSummons();
            InGameSkillManager.Instance.ReleaseAllActiveSkills();
            ((MainCharacter)_character).Revive();
            InGameCharacterManager.Instance.SpawnAllSummons();
            InGameManager.Instance.ReadyBattle();
        });
    }
}
