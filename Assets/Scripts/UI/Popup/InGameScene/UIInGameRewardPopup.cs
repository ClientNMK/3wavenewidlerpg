using System.Collections.Generic;
using UnityEngine;

// 받은 보상 (소탕 등) : 첫 항목을 복제, 한 줄 5개씩 (줄이 늘면 띠·아래 금선이 같이 늘어나고 가운데 정렬).
// 연출 (시안 G) : 뒤가 어두워짐 → 위 금선이 그려짐 → 제목이 떠오름 → 보상이 하나씩 떠오름 → 아래 금선 → 광택 한 번 → 닫기 안내.
// 연출 중에 누르면 끝 장면으로, 끝난 뒤 누르면 닫힘
public class UIInGameRewardPopup : UIPopup
{
    const float Duration = 1.6f;
    const int PerRow = 5;
    const float ItemGap = 160f, RowHeight = 184f, BandHeight = 480f, Rise = 20f;

    [SerializeField] UIInGameRewardItem rewardOrigin = null;
    // 어두운 뒤·띠
    [SerializeField] CanvasGroup backGroup = null;
    [SerializeField] RectTransform bandTransform = null;
    // 제목·위 금선·보상 / 아래 금선·안내
    [SerializeField] RectTransform topPanel = null;
    [SerializeField] RectTransform bottomPanel = null;
    [SerializeField] RectTransform topLineTransform = null;
    [SerializeField] RectTransform bottomLineTransform = null;
    [SerializeField] CanvasGroup titleGroup = null;
    [SerializeField] RectTransform shineTransform = null;
    [SerializeField] CanvasGroup shineGroup = null;
    [SerializeField] CanvasGroup hintGroup = null;

    List<UIInGameRewardItem> rewardItems = new();
    List<CanvasGroup> itemGroups = new();
    float titleY = 0f;
    int count = 0;
    float width = 0f;
    float curTime = Duration;

    public override void Init()
    {
        base.Init();
        AddItem(rewardOrigin);
        titleY = titleGroup.transform.localPosition.y;
    }

    void AddItem(UIInGameRewardItem _item)
    {
        rewardItems.Add(_item);
        itemGroups.Add(_item.GetComponent<CanvasGroup>());
    }

    public void ShowResult(List<RewardData> _rewards)
    {
        while (rewardItems.Count < _rewards.Count)
            AddItem(Instantiate(rewardOrigin, rewardOrigin.transform.parent));
        count = _rewards.Count;
        int rows = (count + PerRow - 1) / PerRow;
        for (int i = 0; i < rewardItems.Count; i++)
        {
            rewardItems[i].gameObject.SetActive(i < count);
            if (i >= count)
                continue;

            rewardItems[i].Setup(_rewards[i]);
            int row = i / PerRow;
            int inRow = Mathf.Min(PerRow, count - row * PerRow);
            rewardItems[i].transform.localPosition = new Vector3((i % PerRow - (inRow - 1) / 2f) * ItemGap, -row * RowHeight, 0f);
        }

        float extra = (rows - 1) * RowHeight;
        bandTransform.sizeDelta = new Vector2(bandTransform.sizeDelta.x, BandHeight + extra);
        topPanel.anchoredPosition = new Vector2(0f, extra / 2f);
        bottomPanel.anchoredPosition = new Vector2(0f, -extra / 2f);
        width = Mathf.Min(count, PerRow) * ItemGap;
        // 복제한 보상 위에
        shineTransform.SetAsLastSibling();
        shineTransform.sizeDelta = new Vector2(shineTransform.sizeDelta.x, rows * RowHeight);
        shineTransform.anchoredPosition = new Vector2(0f, -extra / 2f);
        curTime = 0f;
        Apply(0f);
    }

    void Update()
    {
        if (curTime >= Duration)
            return;

        curTime = Mathf.Min(curTime + Time.unscaledDeltaTime, Duration);
        Apply(curTime / Duration);
    }

    public override void OnClickBackButton()
    {
        if (curTime < Duration)
        {
            curTime = Duration;
            Apply(1f);
            return;
        }
        base.OnClickBackButton();
    }

    // t : 0 ~ 1 (시안 staging_mock.py reward_g 의 시간표, 보상이 많으면 사이 간격을 줄여 0.8 안에 다 나옴)
    void Apply(float _t)
    {
        backGroup.alpha = Ease(Seg(_t, 0f, 0.2f));
        topLineTransform.localScale = new Vector3(Ease(Seg(_t, 0.08f, 0.35f)), 1f, 1f);
        float title = Ease(Seg(_t, 0.18f, 0.4f));
        titleGroup.alpha = title;
        titleGroup.transform.localPosition = new Vector3(0f, titleY - Rise * (1f - title), 0f);

        float step = count > 1 ? Mathf.Min(0.06f, 0.24f / (count - 1)) : 0f;
        for (int i = 0; i < count; i++)
        {
            float a = Ease(Seg(_t, 0.34f + i * step, 0.56f + i * step));
            itemGroups[i].alpha = a;
            Transform item = rewardItems[i].transform;
            item.localPosition = new Vector3(item.localPosition.x, -(i / PerRow) * RowHeight - Rise * (1f - a), 0f);
        }

        bottomLineTransform.localScale = new Vector3(Ease(Seg(_t, 0.55f, 0.8f)), 1f, 1f);
        float shine = Seg(_t, 0.8f, 0.95f);
        shineGroup.alpha = shine > 0f && shine < 1f ? 0.35f : 0f;
        shineTransform.anchoredPosition = new Vector2(Mathf.Lerp(-width / 2f - 60f, width / 2f + 60f, shine), shineTransform.anchoredPosition.y);
        hintGroup.alpha = Ease(Seg(_t, 0.85f, 1f));
    }

    static float Seg(float _t, float _from, float _to) => Mathf.Clamp01((_t - _from) / (_to - _from));
    static float Ease(float _x) => 1f - Mathf.Pow(1f - _x, 5f);
}
