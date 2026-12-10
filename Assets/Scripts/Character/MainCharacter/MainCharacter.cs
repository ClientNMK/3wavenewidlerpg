using UnityEngine;
using Spine;
using Spine.Unity;

public class MainCharacter : CharacterBase
{
    // TODO : 장비/외형 연동 전 기본 스킨 조합
    static readonly string[] DefaultSkinNames = { "default" };

    // 조작 중이면 자동 전투 대신 조이스틱 방향으로 이동
    public JoystickController Joystick => InGameManager.Instance.UIInGameScene.JoystickController;

    // 전직 단계(JobTier) 순서의 외형
    [SerializeField] SkeletonDataAsset[] jobSkeletonDatas = null;
    // PVP 상대 기사도 같은 외형
    public SkeletonDataAsset GetJobSkeleton(int _jobTier) => jobSkeletonDatas[_jobTier];

    public override void Init()
    {
        // 프리팹 외형은 0 단계. 자식 Spine 이 먼저 Awake 했을 수 있어 다시 초기화
        SkeletonAnim.skeletonDataAsset = jobSkeletonDatas[UserManager.Instance.UserProfileData.JobTier];
        SkeletonAnim.Initialize(true);
        base.Init();
        CharacterType = CharacterType.MainCharacter;
        Team = Team.Player;
        AttackRange = 1.2f;
        InGameBuffManager.Instance.OnChangeStatus += HandleChangeStatus;
        InGameGrowthManager.Instance.OnChangeGrowth += SetJobSkeleton;
        SetupFsm();
    }

    // 외형을 바꾸면 AnimationState 가 새로 만들어지므로 스킨과 FSM(애니메이션 이벤트 구독)도 다시
    void SetupFsm()
    {
        SetDefaultSkin(SkeletonAnim.Skeleton);
        fsms[State.Idle] = new MainCharacter_Idle(this);
        fsms[State.Move] = new MainCharacter_Move(this);
        fsms[State.Dash] = new MainCharacter_Dash(this);
        fsms[State.Attack] = new MainCharacter_Attack(this);
        fsms[State.Dead] = new MainCharacter_Dead(this);
    }

    // 전직하면 그 단계 외형으로 교체하고 하던 상태를 다시 시작. 죽는 중이면 부활(Revive) 때
    void SetJobSkeleton()
    {
        SkeletonDataAsset skeletonData = jobSkeletonDatas[UserManager.Instance.UserProfileData.JobTier];
        if (SkeletonAnim.skeletonDataAsset == skeletonData || State == State.Dead)
            return;

        SkeletonAnim.skeletonDataAsset = skeletonData;
        SkeletonAnim.Initialize(true);
        SetupFsm();
        ChangeState(State);
    }

    // 스탯 = 기본 스탯 + 콘텐츠 버프 (InGameBuffManager)
    protected override void SetupStatus()
    {
        Status = InGameBuffManager.Instance.BuffStatus.TotalStatus;
        MaxHp = Hp = Status.GetValue(StatType.Hp);
    }

    // 성장 등으로 최대 체력이 바뀌면 (현재 체력은 최대를 넘지 않게, HUD 갱신)
    void HandleChangeStatus()
    {
        MaxHp = Status.GetValue(StatType.Hp);
        AddHp(BigDouble.Zero);
    }

    // 사망 후 재시작 : 체력 회복, 시작 위치
    public void Revive()
    {
        Target = null;
        transform.position = Vector3.zero;
        Setup();
        SetJobSkeleton();
        // 체력 변경 이벤트로 HUD 갱신
        AddHp(MaxHp);
    }

    // 캐릭터 선택 UI(SkeletonGraphic)에서도 같은 외형 사용
    public static void SetDefaultSkin(Skeleton _skeleton)
    {
        Skin skin = new Skin("DefaultCharacter");
        foreach (string skinName in DefaultSkinNames)
            skin.AddSkin(_skeleton.Data.FindSkin(skinName));
        _skeleton.SetSkin(skin);
        _skeleton.SetSlotsToSetupPose();
    }
}
