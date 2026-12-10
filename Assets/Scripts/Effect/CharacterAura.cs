using UnityEngine;

// 전직 단계 오라. 프레임 : Resources/Textures/Aura/T{단계}/{back|front|dash}_{NN} (전직 단계 0 은 오라 없음, 1~6 = T1~T6)
// 뒤 레이어는 캐릭터 아래, 앞 레이어(같은 프레임의 다리 쪽)는 캐릭터 위에 그려 몸을 감싸 보이게 함
// 대쉬 중에는 뒤 레이어가 눕힌 오라(등 뒤로 끌리는 연기 꼬리)로 바뀌고 앞 레이어는 숨김
public class CharacterAura : MonoBehaviour
{
    const int MaxTier = 6;
    public const int FrameCount = 8;
    public const float FrameTime = 0.11f;

    [SerializeField] CharacterBase character = null;
    [SerializeField] SpriteRenderer backRenderer = null;
    [SerializeField] SpriteRenderer frontRenderer = null;

    readonly Sprite[] backSprites = new Sprite[FrameCount];
    readonly Sprite[] frontSprites = new Sprite[FrameCount];
    readonly Sprite[] dashSprites = new Sprite[FrameCount];
    int tier = 0;
    float curTime = 0f;

    // 대쉬 잔상(DashGhost)도 같은 단계 그림을 씀
    public static int Tier => GetTier(UserManager.Instance.UserProfileData.JobTier);
    public static int GetTier(int _jobTier) => Mathf.Min(_jobTier, MaxTier);
    // 캐릭터 선택창(UICharacterAura)이 쓰는 캐릭터별 전직 단계. 선택 전에는 다른 캐릭터의 게임 정보를 못 읽어 이 기기에 남김
    public static string JobTierKey(string _characterInDate) => $"JobTier_{_characterInDate}";
    // 타이틀이 쓰는, 이 기기에서 마지막으로 접속한 캐릭터의 전직 단계
    public const string LastJobTierKey = "JobTier_Last";

    // 메인 캐릭터만 내 전직 단계를 따라감 (PVP 상대 기사는 Setup)
    void Start()
    {
        if (character is not MainCharacter)
            return;
        InGameGrowthManager.Instance.OnChangeGrowth += SetTier;
        SetTier();
    }

    // 성장 변경마다 불려서 단계가 바뀔 때만 다시 읽음
    void SetTier()
    {
        // 0 단계 캐릭터로 접속해도 남아야 해서 단계 비교보다 먼저
        PlayerPrefs.SetInt(LastJobTierKey, UserManager.Instance.UserProfileData.JobTier);
        if (Tier == tier)
            return;

        PlayerPrefs.SetInt(JobTierKey(UserManager.Instance.UserInfo.inDate), UserManager.Instance.UserProfileData.JobTier);
        Setup(UserManager.Instance.UserProfileData.JobTier);
    }

    // 그 전직 단계의 그림 (0 단계는 비움)
    public void Setup(int _jobTier)
    {
        tier = GetTier(_jobTier);
        for (int i = 0; i < FrameCount; i++)
        {
            backSprites[i] = tier > 0 ? ResourceManager.Instance.Load<Sprite>($"Textures/Aura/T{tier}/back_{i:00}") : null;
            frontSprites[i] = tier > 0 ? ResourceManager.Instance.Load<Sprite>($"Textures/Aura/T{tier}/front_{i:00}") : null;
            dashSprites[i] = tier > 0 ? ResourceManager.Instance.Load<Sprite>($"Textures/Aura/T{tier}/dash_{i:00}") : null;
        }
    }

    // 캐릭터의 정렬·방향은 매 프레임 바뀌므로 그린 뒤에 맞춤
    void LateUpdate()
    {
        backRenderer.enabled = frontRenderer.enabled = character.State != State.Dead;

        curTime = (curTime + Time.deltaTime) % (FrameTime * FrameCount);
        int frame = (int)(curTime / FrameTime) % FrameCount;
        bool isDash = character.State == State.Dash;
        backRenderer.sprite = (isDash ? dashSprites : backSprites)[frame];
        frontRenderer.sprite = isDash ? null : frontSprites[frame];

        backRenderer.flipX = frontRenderer.flipX = character.SkeletonAnim.Skeleton.ScaleX < 0;
        int sortingOrder = character.SkeletonRenderer.sortingOrder;
        backRenderer.sortingOrder = sortingOrder - 2;   // 대쉬 잔상(-1) 아래
        frontRenderer.sortingOrder = sortingOrder + 1;
    }
}
