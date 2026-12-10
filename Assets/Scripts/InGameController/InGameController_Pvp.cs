using UnityEngine;

// PVP (비실시간) : 상대의 공개 행(스탯·편성·스킬 스냅샷)으로 상대 진영을 세우고 내 기기에서 전투. BackendPvp.StartBattle 저장 뒤 암전 중 MoveInGameStage 로 시작.
// 양쪽 모두 적 쪽부터 1·2·3열 소환수, 맨 뒤 기사 (나 왼쪽 아래 · 상대 오른쪽 위). 제한 시간 없음, 한쪽 기사와 소환수가 모두 쓰러지면 끝
// (메인 캐릭터가 죽어도 소환수는 계속 싸움), 기권하면 패배 → 결과 → 일반 스테이지. 카메라는 맵 가운데 고정
public class InGameController_Pvp : InGameController
{
    // 상대 진영 가운데 (맵 가운데 기준, 내 진영은 반대쪽)
    static readonly Vector3 EnemyPosition = new Vector3(3.2f, 2.6f);

    Character_Summon enemyKnight = null;
    bool isFinished = false;
    // 결과 화면의 가한·받은 피해
    BigDouble dealt = BigDouble.Zero;
    BigDouble taken = BigDouble.Zero;

    BackendPvp Pvp => BackendManager.Instance.BackendPvp;

    // 화면이 가려진 동안 양쪽 진영 배치 (전투 전에는 모두 대기), StartBattle 은 밝아진 뒤
    public override void Setup()
    {
        base.Setup();
        InGameMapManager.Instance.SetupPvp();
        isFinished = false;
        dealt = taken = BigDouble.Zero;
        InGameCharacterManager.Instance.SpawnArmy(EnemyPosition);
        // 상대 기사(전직 외형·오라·스킬) + 슬롯별 소환수를 내 진영 맞은편에 같은 대열로
        enemyKnight = InGameCharacterManager.Instance.SpawnSnapshotArmy(Pvp.Enemy, Team.Enemy, EnemyPosition, -EnemyPosition);
        // 공·체 보정 : 성장할수록 체력이 공격을 못 따라가 금방 끝나므로, 두 기사의 평균 체력/공격 비가 Pvp_Hp_Scale[0] 이 되게
        // 양쪽 모든 체력에 같은 배율 (Pvp_Hp_Scale[1] ~ [2]). 끝나고 일반 스테이지로 갈 때 소환수 정리·메인 부활로 원래대로
        double[] hpScale = DataManager.Instance.SystemData.Pvp_Hp_Scale;
        double scale = System.Math.Clamp(hpScale[0] * 2 / (Pvp.MyData.Hp / Pvp.MyData.Attack + Pvp.Enemy.Hp / Pvp.Enemy.Attack), hpScale[1], hpScale[2]);
        CharacterBase mainCharacter = InGameCharacterManager.Instance.MainCharacter;
        mainCharacter.MaxHp = mainCharacter.Hp = mainCharacter.MaxHp * scale;
        // 소환수(양쪽 소환수·상대 기사)는 매니저에 등록되지 않아 사망·체력 변화를 PVP 동안 직접 받음
        foreach (CharacterBase summon in InGameCharacterManager.Instance.Summons)
        {
            summon.MaxHp = summon.Hp = summon.MaxHp * scale;
            summon.OnDeadEnter += HandleCharacterDeadEnter;
            summon.OnChangeHp += HandleCharacterChangeHp;
        }
        InGameManager.Instance.CameraManager.Setup(InGameMapManager.Instance.transform, InGameMapManager.Instance.MapBounds);
        UIInGameScene uiInGameScene = InGameManager.Instance.UIInGameScene;
        uiInGameScene.SetPvpMode(true);
        uiInGameScene.PvpPanel.Setup(enemyKnight);
    }

    // 제한 시간 없음 (base 는 타이머를 켬)
    public override void StartBattle()
    {
        isStartGame = true;
    }

    public override void Release()
    {
        base.Release();
        foreach (CharacterBase summon in InGameCharacterManager.Instance.Summons)
        {
            summon.OnDeadEnter -= HandleCharacterDeadEnter;
            summon.OnChangeHp -= HandleCharacterChangeHp;
        }
        for (int slot = 0; slot < UserSkillData.SlotCount; slot++)
            InGameSkillManager.Instance.UnequipSkill(enemyKnight, slot);
        InGameManager.Instance.CameraManager.Setup(InGameCharacterManager.Instance.MainCharacter.transform, InGameMapManager.Instance.MapBounds);
        InGameManager.Instance.UIInGameScene.SetPvpMode(false);
    }

    public override void HandleCharacterChangeHp(CharacterBase _character, BigDouble _changedValue)
    {
        if (_changedValue >= BigDouble.Zero)
            return;
        if (_character.Team == Team.Enemy)
            dealt += -_changedValue;
        else
            taken += -_changedValue;
    }

    public override void HandleCharacterDeadEnter(CharacterBase _character)
    {
        if (!isStartGame || isFinished)
            return;

        if (IsWiped(Team.Enemy))
            Finish(true);
        else if (IsWiped(Team.Player))
            Finish(false);
    }

    // 기사와 소환수가 모두 쓰러짐 (죽는 연출이 끝난 소환수는 목록에서 빠짐)
    static bool IsWiped(Team _team)
    {
        InGameCharacterManager characterManager = InGameCharacterManager.Instance;
        return (_team == Team.Enemy || characterManager.MainCharacter.State == State.Dead)
            && characterManager.Summons.TrueForAll(x => x.Team != _team || x.State == State.Dead);
    }

    // 전투 화면의 기권 버튼
    public void Forfeit()
    {
        if (!isFinished)
            Finish(false);
    }

    // 결과 저장 뒤 결과 팝업 (뒤 전투 화면은 팝업 블러)
    void Finish(bool _isWin)
    {
        isFinished = true;
        StopBattle();
        Pvp.FinishBattle(_isWin, _rewards => PopupManager.Instance.ShowPopup<UIInGamePvpResultPopup>().Show(_isWin, _rewards, dealt, taken));
    }
}
