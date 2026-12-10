using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// PVP 결과 (시안 UI_PVP_Result·Defeat, 보상 연출 G 방식) : 뒤 전투 화면은 팝업 블러. 금선이 가운데서 그려지고 → 승리/패배 → 점수·순위(숫자가 올라감)
// → 전투 요약 → 보상이 차례로 떠오름 → 빛이 한 번 지나감(승리) → 버튼. 패배는 회색 제목·옅은 금선, 점수 변동 없음, 보상은 입장 때 받은 패배 보상.
// 확인 = 일반 스테이지, 다시 도전 = 일반 스테이지 + 대전 팝업. 연출이 끝나야 닫힘
public class UIInGamePvpResultPopup : UIPopup
{
    const float Duration = 2.2f;
    // 떠오르는 거리
    const float Rise = 20f;
    static readonly Color UpColor = new(0.6f, 0.9f, 0.6f), DownColor = new(1f, 0.55f, 0.5f), MutedColor = new(0.77f, 0.75f, 0.81f);

    // 위·요약 위·보상 위 금선 (가로 0 → 1)
    [SerializeField] RectTransform[] lineTransforms = null;
    [SerializeField] CanvasGroup lineGroup = null;
    [SerializeField] CanvasGroup titleGroup = null;
    [SerializeField] GameObject winTitleObject = null;
    [SerializeField] GameObject loseTitleObject = null;
    [SerializeField] CanvasGroup scoreGroup = null;
    [SerializeField] TMP_Text scoreFromText = null;
    [SerializeField] TMP_Text scoreToText = null;
    [SerializeField] TMP_Text scoreDeltaText = null;
    [SerializeField] TMP_Text rankFromText = null;
    [SerializeField] TMP_Text rankToText = null;
    [SerializeField] TMP_Text rankDeltaText = null;
    [SerializeField] CanvasGroup summaryGroup = null;
    [SerializeField] TMP_Text dealtText = null;
    [SerializeField] TMP_Text takenText = null;
    [SerializeField] TMP_Text knightText = null;
    [SerializeField] TMP_Text summonText = null;
    [SerializeField] CanvasGroup rewardTitleGroup = null;
    // 보상 칸 (CanvasGroup 래퍼 안에 UIInGameRewardItem, 첫 칸을 복제)
    [SerializeField] CanvasGroup rewardOrigin = null;
    [SerializeField] RectTransform shineTransform = null;
    [SerializeField] CanvasGroup buttonGroup = null;
    [SerializeField] Button retryButton = null;
    [SerializeField] TMP_Text retryText = null;
    [SerializeField] Button confirmButton = null;

    readonly List<UIInGameRewardItem> rewardItems = new();
    readonly List<CanvasGroup> rewardGroups = new();
    CanvasGroup[] groups = null;
    Vector2[] groupPositions = null;
    float curTime = 0f;
    bool isWin = false;
    int scoreFrom = 0, scoreTo = 0;
    float shineFrom = 0f, shineTo = 0f;

    public override void Init()
    {
        base.Init();
        retryButton.onClick.AddListener(() => Close(true));
        confirmButton.onClick.AddListener(() => Close(false));
        rewardGroups.Add(rewardOrigin);
        rewardItems.Add(rewardOrigin.GetComponentInChildren<UIInGameRewardItem>());
        groups = new[] { titleGroup, scoreGroup, summaryGroup, rewardTitleGroup, buttonGroup };
        groupPositions = groups.Select(x => ((RectTransform)x.transform).anchoredPosition).ToArray();
        RectTransform row = (RectTransform)rewardOrigin.transform.parent;
        shineFrom = -row.rect.width * 0.5f;
        shineTo = row.rect.width * 0.5f;
    }

    // 전투가 끝난 뒤 (아직 PVP 화면) : 가한·받은 피해는 컨트롤러가 셈
    public void Show(bool _isWin, List<RewardData> _rewards, BigDouble _dealt, BigDouble _taken)
    {
        StringManager stringManager = StringManager.Instance;
        BackendPvp pvp = BackendManager.Instance.BackendPvp;
        InGameCharacterManager characterManager = InGameCharacterManager.Instance;
        isWin = _isWin;
        winTitleObject.SetActive(_isWin);
        loseTitleObject.SetActive(!_isWin);
        lineGroup.alpha = _isWin ? 1f : 0.6f;

        scoreFrom = pvp.ScoreBefore;
        scoreTo = pvp.MyData.Score;
        scoreFromText.text = scoreFrom.ToString("N0");
        int delta = scoreTo - scoreFrom;
        scoreDeltaText.text = delta > 0 ? $"+{delta}" : "±0";
        scoreDeltaText.color = delta > 0 ? UpColor : MutedColor;
        rankFromText.text = RankString(pvp.RankBefore);
        rankToText.text = RankString(pvp.Rank);
        int rankUp = pvp.RankBefore > 0 && pvp.Rank > 0 ? pvp.RankBefore - pvp.Rank : 0;
        rankDeltaText.text = rankUp > 0 ? stringManager.GetStringText("Msg_PvpRankUp", rankUp) : rankUp < 0 ? stringManager.GetStringText("Msg_PvpRankDown", -rankUp) : "-";
        rankDeltaText.color = rankUp > 0 ? UpColor : rankUp < 0 ? DownColor : MutedColor;

        CharacterBase knight = characterManager.MainCharacter;
        int summonTotal = 0;
        for (int i = 0; i < pvp.MyData.Summons.Length; i++)
            summonTotal += pvp.MyData.Summons[i] > 0 ? pvp.MyData.SummonCounts[i] : 0;
        dealtText.text = _dealt.ToCurrencyString();
        takenText.text = _taken.ToCurrencyString();
        // 큰 수 대비 : 가수/지수로 비율 계산 (상단 프로필과 같음)
        double rate = knight.MaxHp.Mantissa == 0 ? 0 : knight.Hp.Mantissa / knight.MaxHp.Mantissa * System.Math.Pow(10, knight.Hp.Exponent - knight.MaxHp.Exponent);
        knightText.text = $"{Mathf.CeilToInt((float)rate * 100)}%";
        summonText.text = stringManager.GetStringText("Msg_PvpCount", characterManager.Summons.Count(x => x.Team == Team.Player && x.State != State.Dead), summonTotal);

        for (int i = 0; i < Mathf.Max(_rewards.Count, rewardItems.Count); i++)
        {
            if (i >= rewardItems.Count)
            {
                rewardGroups.Add(Instantiate(rewardOrigin, rewardOrigin.transform.parent));
                rewardItems.Add(rewardGroups[i].GetComponentInChildren<UIInGameRewardItem>());
            }
            rewardGroups[i].gameObject.SetActive(i < _rewards.Count);
            if (i < _rewards.Count)
                rewardItems[i].Setup(_rewards[i]);
        }
        retryText.text = stringManager.GetStringText("Name_PvpRetry", pvp.TriesLeft, DataManager.Instance.SystemData.Pvp_Daily);
        curTime = 0f;
        Apply(0f);
    }

    static string RankString(int _rank) => _rank > 0 ? StringManager.Instance.GetStringText("Msg_RankOne", _rank) : "-";

    void Update()
    {
        if (curTime >= Duration)
            return;

        curTime = Mathf.Min(curTime + Time.unscaledDeltaTime, Duration);
        Apply(curTime / Duration);
    }

    // t : 0 ~ 1 (시안 pvpraid_ui_mock.py pvp_result_t 의 시간표)
    void Apply(float _t)
    {
        float[] lineStarts = { 0.08f, 0.44f, 0.56f };
        for (int i = 0; i < lineTransforms.Length; i++)
            lineTransforms[i].localScale = new Vector3(Ease(Seg(_t, lineStarts[i], lineStarts[i] + 0.2f)), 1f, 1f);

        float[] starts = { 0.16f, 0.3f, 0.46f, 0.58f, 0.86f };
        for (int i = 0; i < groups.Length; i++)
            Fade(groups[i], groupPositions[i], Ease(Seg(_t, starts[i], starts[i] + 0.16f)));
        buttonGroup.blocksRaycasts = _t >= 1f;

        // 점수가 올라감 (패배는 그대로)
        scoreToText.text = Mathf.RoundToInt(Mathf.Lerp(scoreFrom, scoreTo, Ease(Seg(_t, 0.4f, 0.62f)))).ToString("N0");

        for (int i = 0; i < rewardItems.Count; i++)
        {
            float a = Ease(Seg(_t, 0.62f + i * 0.06f, 0.78f + i * 0.06f));
            rewardGroups[i].alpha = a;
            rewardGroups[i].transform.localScale = Vector3.one * (0.9f + 0.1f * a);
        }

        float shine = Seg(_t, 0.84f, 0.96f);
        shineTransform.gameObject.SetActive(isWin && shine > 0f && shine < 1f);
        shineTransform.anchoredPosition = new Vector2(Mathf.Lerp(shineFrom, shineTo, shine), shineTransform.anchoredPosition.y);
    }

    static void Fade(CanvasGroup _group, Vector2 _position, float _a)
    {
        _group.alpha = _a;
        ((RectTransform)_group.transform).anchoredPosition = _position - new Vector2(0f, Rise * (1f - _a));
    }

    static float Seg(float _t, float _from, float _to) => Mathf.Clamp01((_t - _from) / (_to - _from));
    static float Ease(float _x) => 1f - Mathf.Pow(1f - Mathf.Clamp01(_x), 5f);

    // 연출 중에는 무시, 끝나면 확인과 같음
    public override void OnClickBackButton()
    {
        if (curTime >= Duration)
            Close(false);
    }

    // 암전 중 일반 스테이지로, 다시 도전이면 밝아진 뒤 대전 팝업 (정산 시간이면 안내만)
    void Close(bool _isRetry)
    {
        PopupManager.Instance.ClosePopup(this);
        InGameManager.Instance.UIInGameScene.FadeInOut(() => InGameMapManager.Instance.MoveInGameStage(InGameType.Stage_Normal),
            _isRetry ? UIInGameContentsPopup_PvpPanel.ShowPvpPopup : null);
    }
}
