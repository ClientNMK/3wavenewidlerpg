public enum State
{
    Idle,
    Move,
    Dash,
    Attack,
    Skill,
    Hit,
    Victory,

    Pause,
    Dead,
}

// 상태별 행동. CharacterBase.fsms 에 State 별로 등록
public class FSM
{
    protected CharacterBase parent = null;
    public FSM(CharacterBase _parent)
    {
        parent = _parent;
    }

    public virtual void Enter() { }
    public virtual void Update() { }
    public virtual void Exit() { }
}
