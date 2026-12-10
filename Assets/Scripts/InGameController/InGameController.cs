using UnityEngine;

// 인게임 모드(스테이지, 던전 등)별 규칙. InGameManager.ChangeController 로 전환
public class InGameController
{
    public bool isStartGame = false;

    // 제한 시간 (isCheckGameTime 일 때만 동작)
    public float gameTimer = 0f;
    public float gameTimeLength = 30f;
    public bool isCheckGameTime = false;

    protected double curKillCount = 0;

    protected bool bInitialized = false;
    virtual public void Init()
    {
        InGameCharacterManager characterManager = InGameCharacterManager.Instance;
        characterManager.OnDeadEnter += HandleCharacterDeadEnter;
        characterManager.OnDeadComplete += HandleCharacterDeadComplete;
        characterManager.OnChangeHp += HandleCharacterChangeHp;
        bInitialized = true;
    }

    virtual public void Setup()
    {
        if (!bInitialized)
            Init();

        curKillCount = 0;
        InGameManager.Instance.ReadyBattle();
    }

    virtual public void StartBattle()
    {
        gameTimer = gameTimeLength;
        isCheckGameTime = true;
        isStartGame = true;
    }

    virtual public void StopBattle()
    {
        isCheckGameTime = false;
        isStartGame = false;
        gameTimer = 0f;
    }

    virtual public void PauseBattle()
    {
        isCheckGameTime = false;
    }

    virtual public void ResultBattle() { }

    virtual public void AddKillCount(int _addCount = 1)
    {
        curKillCount += _addCount;
    }

    virtual public void Release()
    {
        StopBattle();

        InGameCharacterManager characterManager = InGameCharacterManager.Instance;
        characterManager.OnDeadEnter -= HandleCharacterDeadEnter;
        characterManager.OnDeadComplete -= HandleCharacterDeadComplete;
        characterManager.OnChangeHp -= HandleCharacterChangeHp;
        bInitialized = false;
    }

    // InGameManager.FixedUpdate 에서 호출
    virtual public void UpdateController()
    {
        if (!isCheckGameTime)
            return;

        gameTimer -= Time.fixedDeltaTime;
        if (gameTimer <= 0)
        {
            PauseBattle();
            InGameCharacterManager.Instance.MainCharacter.ChangeState(State.Dead);
        }
    }

    virtual public void HandleCharacterDeadEnter(CharacterBase _character) { }
    virtual public void HandleCharacterDeadComplete(CharacterBase _character) { }
    virtual public void HandleCharacterChangeHp(CharacterBase _character, BigDouble _changedValue) { }
}
