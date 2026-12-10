using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Spine.Unity;

// 전직 연출 (시안 A 빛기둥 승천) : 어두워짐 → 발밑 룬 마법진이 그려지며 돌고 빛이 피어오름 → 빛기둥·섬광 → 새 기사(오라)와 광선·충격파·불꽃
// → 전직 완료 띠 → 결과 카드(단계, 이름, 능력치, 새 소환수). 연출이 끝나야 화면 터치·뒤로가기·확인으로 닫힘 (건너뛰기 없음)
public class UIInGameJobAdvancePopup : UIPopup
{
    const float Duration = 3.2f;
    const int SparkCount = 40;
    // 불꽃 앞 절반은 모일 때 피어오르고 뒤 절반은 섬광 때 터짐
    const float RiseSpread = 240f, RiseUp = 520f, BurstSpread = 600f;
    static readonly Color Gold = new(1f, 0.84f, 0.47f), WarmWhite = new(1f, 0.93f, 0.75f);

    [SerializeField] Button confirmButton = null;
    [SerializeField] Image dimImage = null;
    [SerializeField] Image runeImage = null;
    [SerializeField] Image glowImage = null;
    [SerializeField] Image pillarImage = null;
    [SerializeField] Image raysImage = null;
    [SerializeField] Image violetGlowImage = null;
    [SerializeField] Image ringImage = null;
    [SerializeField] Image flashImage = null;
    [SerializeField] Image sparkOrigin = null;
    [SerializeField] CanvasGroup oldKnightGroup = null;
    [SerializeField] SkeletonGraphic oldSpine = null;
    [SerializeField] UICharacterAura oldAura = null;
    [SerializeField] CanvasGroup newKnightGroup = null;
    [SerializeField] SkeletonGraphic newSpine = null;
    [SerializeField] UICharacterAura newAura = null;
    [SerializeField] CanvasGroup bannerGroup = null;
    [SerializeField] CanvasGroup cardGroup = null;
    [SerializeField] TMP_Text tierText = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] TMP_Text statText = null;
    // 전직 단계(JobTier) 순서
    [SerializeField] SkeletonDataAsset[] jobSkeletonDatas = null;

    readonly Image[] sparks = new Image[SparkCount];
    readonly Vector2[] sparkDirs = new Vector2[SparkCount];
    readonly float[] sparkLives = new float[SparkCount];
    float curTime = 0f;
    float newKnightY = 0f;

    public override void Init()
    {
        base.Init();
        confirmButton.onClick.AddListener(() => PopupManager.Instance.ClosePopup(this));
        sparks[0] = sparkOrigin;
        for (int i = 1; i < SparkCount; i++)
            sparks[i] = Instantiate(sparkOrigin, sparkOrigin.transform.parent);
        newKnightY = newKnightGroup.transform.localPosition.y;
    }

    // _jobTier : 전직한 단계 (JobAdvance 뒤)
    public void Show(int _jobTier)
    {
        SetKnight(oldSpine, oldAura, _jobTier - 1);
        SetKnight(newSpine, newAura, _jobTier);

        StringManager stringManager = StringManager.Instance;
        JobData jobData = DataManager.Instance.JobData.GetData(_jobTier);
        tierText.text = stringManager.GetStringText("Msg_JobAdvanceTier", _jobTier);
        nameText.text = stringManager.GetStringText(jobData.TextCode_Name);
        string stats = "";
        for (int i = 0; i < jobData.Reward_Stat_Id.Length; i++)
        {
            StatData statData = DataManager.Instance.StatData.GetData((int)jobData.Reward_Stat_Id[i]);
            stats += $"{stringManager.GetStringText(statData.TextCode_Name)}  <color=#96E68C>+{statData.ToValueString(jobData.Reward_Stat_Value[i])}</color>\n";
        }
        if (jobData.Summon_Id > 0)
            stats += $"{stringManager.GetStringText("Name_NewSummon")}  <color=#BE8CFF>{stringManager.GetStringText($"Summon_Name_{jobData.Summon_Id}")}</color>";
        statText.text = stats.TrimEnd('\n');

        for (int i = 0; i < SparkCount; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            sparkDirs[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(0.3f, 1f);
            sparkLives[i] = Random.Range(0.5f, 1f);
        }
        curTime = 0f;
        Apply(0f);
    }

    void SetKnight(SkeletonGraphic _spine, UICharacterAura _aura, int _jobTier)
    {
        _spine.skeletonDataAsset = jobSkeletonDatas[_jobTier];
        _spine.Initialize(true);
        MainCharacter.SetDefaultSkin(_spine.Skeleton);
        _aura.Setup(_jobTier);
    }

    void Update()
    {
        if (curTime >= Duration)
            return;

        curTime = Mathf.Min(curTime + Time.unscaledDeltaTime, Duration);
        Apply(curTime / Duration);
    }

    // 연출 중에는 무시
    public override void OnClickBackButton()
    {
        if (curTime >= Duration)
            base.OnClickBackButton();
    }

    // t : 0 ~ 1 (시안 staging_mock.py job_a 의 시간표)
    void Apply(float _t)
    {
        SetAlpha(dimImage, 0.8f * Seg(_t, 0f, 0.08f));

        // 모임 : 마법진이 그려지며 돌고 금빛이 피어오름, 옛 기사는 빛기둥 속으로
        float charge = 1f - Seg(_t, 0.5f, 0.62f);
        runeImage.fillAmount = Ease(Seg(_t, 0.04f, 0.22f));
        runeImage.transform.localRotation = Quaternion.Euler(0f, 0f, -_t * 340f);
        SetAlpha(runeImage, charge);
        SetAlpha(glowImage, 0.35f * Seg(_t, 0.15f, 0.5f) * charge);
        oldKnightGroup.alpha = 1f - Seg(_t, 0.45f, 0.58f);
        float pillar = Seg(_t, 0.38f, 0.55f) * charge;
        pillarImage.rectTransform.sizeDelta = new Vector2(80f + 320f * pillar, pillarImage.rectTransform.sizeDelta.y);
        SetAlpha(pillarImage, pillar);
        SetAlpha(flashImage, Mathf.Max(0f, 1f - Mathf.Abs(_t - 0.58f) / 0.06f));

        // 강림 : 광선·보랏빛·충격파, 새 기사가 빛에서 나와 살짝 떠오름
        float after = _t >= 0.58f ? 1f : 0f;
        raysImage.transform.localRotation = Quaternion.Euler(0f, 0f, -_t * 140f);
        SetAlpha(raysImage, 0.45f * (1f - 0.4f * Seg(_t, 0.58f, 1f)) * after);
        SetAlpha(violetGlowImage, 0.45f * after);
        float ring = Seg(_t, 0.58f, 0.8f);
        ringImage.transform.localScale = Vector3.one * (0.25f + 1.75f * Ease(ring));
        SetAlpha(ringImage, 0.8f * (1f - ring) * after);
        newKnightGroup.alpha = Seg(_t, 0.58f, 0.68f);
        Vector3 position = newKnightGroup.transform.localPosition;
        position.y = newKnightY + 80f * Ease(Seg(_t, 0.75f, 0.9f));
        newKnightGroup.transform.localPosition = position;

        for (int i = 0; i < SparkCount; i++)
        {
            bool isRise = i < SparkCount / 2;
            float life = isRise ? Seg(_t, 0.15f, 0.55f) : Seg(_t, 0.58f, 0.95f);
            float tt = life / sparkLives[i];
            sparks[i].enabled = life > 0f && tt < 1f;
            if (!sparks[i].enabled)
                continue;

            Vector2 offset = sparkDirs[i] * (isRise ? RiseSpread : BurstSpread) * Ease(tt);
            if (isRise)
                offset.y += RiseUp * tt * sparkDirs[i].magnitude;
            sparks[i].rectTransform.anchoredPosition = offset;
            sparks[i].color = new Color(isRise ? Gold.r : WarmWhite.r, isRise ? Gold.g : WarmWhite.g, isRise ? Gold.b : WarmWhite.b, 1f - tt);
        }

        bannerGroup.alpha = Ease(Seg(_t, 0.68f, 0.8f));
        cardGroup.alpha = Ease(Seg(_t, 0.78f, 0.92f));
        cardGroup.blocksRaycasts = _t >= 1f;
    }

    static float Seg(float _t, float _from, float _to) => Mathf.Clamp01((_t - _from) / (_to - _from));
    static float Ease(float _x) => 1f - Mathf.Pow(1f - Mathf.Clamp01(_x), 3f);

    static void SetAlpha(Graphic _graphic, float _alpha)
    {
        Color color = _graphic.color;
        color.a = _alpha;
        _graphic.color = color;
    }
}
