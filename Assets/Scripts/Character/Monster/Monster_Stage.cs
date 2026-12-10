public class Monster_Stage : MonsterBase
{
    public override void Init()
    {
        base.Init();
        fsms[State.Idle] = new Monster_Idle(this);
        fsms[State.Move] = new Monster_Move(this);
        fsms[State.Attack] = new Monster_Stage_Attack(this);
        fsms[State.Dead] = new Monster_Stage_Dead(this);
    }
}
