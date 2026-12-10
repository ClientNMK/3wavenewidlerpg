using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 우편 카드 : 제목, 보낸 이, 남은 시간(하루 안이면 빨강), 보상, 받기
public class UIInGamePostItem : MonoBehaviour
{
    static readonly Color TimeColor = new Color(0.82f, 0.8f, 0.86f);
    static readonly Color UrgentColor = new Color(1f, 0.55f, 0.47f);

    [SerializeField] TMP_Text titleText = null;
    [SerializeField] TMP_Text fromText = null;
    [SerializeField] Image clockImage = null;
    [SerializeField] TMP_Text timeText = null;
    [SerializeField] UIInGameRewardItem rewardOrigin = null;
    [SerializeField] Button receiveButton = null;

    public Button ReceiveButton => receiveButton;
    public PostData PostData { get; private set; } = null;

    public void Setup(PostData _post)
    {
        PostData = _post;
        StringManager stringManager = StringManager.Instance;
        titleText.text = _post.Title;
        string from = _post.PostType == BackEnd.PostType.Rank ? stringManager.GetStringText("Name_Ranking")
            : string.IsNullOrEmpty(_post.Author) ? stringManager.GetStringText("Name_Operator") : _post.Author;
        fromText.text = stringManager.GetStringText("Msg_PostFrom", from);

        TimeSpan left = _post.ExpirationDate - TimeManager.Instance.GetCurrentDateTime();
        timeText.text = left.TotalDays >= 1 ? stringManager.GetStringText("Msg_DaysLeft", (int)left.TotalDays)
            : left.TotalHours >= 1 ? stringManager.GetStringText("Msg_HoursLeft", (int)left.TotalHours)
            : stringManager.GetStringText("Msg_MinutesLeft", Mathf.Max(1, (int)left.TotalMinutes));
        timeText.color = clockImage.color = left.TotalDays < 1 ? UrgentColor : TimeColor;

        // 보상 칸 : 첫 칸을 복제
        Transform parent = rewardOrigin.transform.parent;
        for (int i = 0; i < Mathf.Max(_post.Rewards.Count, parent.childCount); i++)
        {
            if (i >= parent.childCount)
                Instantiate(rewardOrigin, parent);
            GameObject slot = parent.GetChild(i).gameObject;
            slot.SetActive(i < _post.Rewards.Count);
            if (i < _post.Rewards.Count)
                slot.GetComponent<UIInGameRewardItem>().Setup(_post.Rewards[i]);
        }
    }
}
