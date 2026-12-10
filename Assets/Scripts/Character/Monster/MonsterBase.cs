using UnityEngine;

// 몬스터 공용. 상태 등록은 하위 클래스에서
public class MonsterBase : CharacterBase
{
    public MonsterData MonsterData { get; private set; }
    // 이 거리 안의 메인 캐릭터를 추적(또는 도망)
    public float DetectionRange => MonsterData.Monster_Detection_Range;

    public override void Init()
    {
        base.Init();
        CharacterType = CharacterType.Monster;
    }

    // 풀에서 꺼낼 때마다. 체력/공격력은 스테이지별 값
    public void Setup(MonsterData _monsterData, BigDouble _attack, BigDouble _hp)
    {
        MonsterData = _monsterData;
        Setup();

        MaxHp = Hp = _hp;
        AttackRange = _monsterData.Monster_Attack_Range;
        Status.Attack = _attack.ToDouble();
        Status.MoveSpeed = _monsterData.Monster_Move_Speed;
        Status.AttackSpeed = _monsterData.Monster_Attack_Speed;
        transform.localScale = Vector3.one * _monsterData.Monster_Scale;

        // 스킨이 여러 개면 랜덤
        string[] skinNames = _monsterData.Skin_Names;
        if (skinNames.Length > 0)
        {
            SkeletonAnim.Skeleton.SetSkin(skinNames[Random.Range(0, skinNames.Length)]);
            SkeletonAnim.Skeleton.SetSlotsToSetupPose();
        }
    }

    // 보스는 머리 위 체력바 없음
    protected override void SetHpBar()
    {
        if (MonsterData.Monster_Type == MonsterType.NormalMonster)
            base.SetHpBar();
    }

    // 탐지 거리 안의 가장 가까운 메인 캐릭터/소환수 (없으면 레이드 수호석, 그것도 없으면 null)
    public CharacterBase FindTarget()
    {
        CharacterBase find = null;
        float minDistance = DetectionRange;

        void Check(CharacterBase _character)
        {
            if (_character.State == State.Dead)
                return;

            float distance = Vector2.Distance(transform.position, _character.transform.position);
            if (distance <= minDistance)
            {
                minDistance = distance;
                find = _character;
            }
        }

        Check(InGameCharacterManager.Instance.MainCharacter);
        foreach (CharacterBase summon in InGameCharacterManager.Instance.Summons)
            Check(summon);
        return find ?? InGameCharacterManager.Instance.Stone;
    }
}
