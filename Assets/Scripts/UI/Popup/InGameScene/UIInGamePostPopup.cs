using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BackEnd;

// 우편 : 열 때 운영자·랭킹 우편을 불러와 만료 빠른 순으로 카드 표시 (첫 카드를 복제). 받기 / 모두 받기 → 보상 지급
public class UIInGamePostPopup : UIPopup
{
    static readonly PostType[] PostTypes = { PostType.Admin, PostType.Rank };

    [SerializeField] Button closeButton = null;
    [SerializeField] UIInGamePostItem itemOrigin = null;
    [SerializeField] GameObject emptyObject = null;
    [SerializeField] TMP_Text countText = null;
    [SerializeField] Button receiveAllButton = null;
    [SerializeField] TMP_Text receiveAllText = null;

    List<UIInGamePostItem> items = new();
    List<PostData> posts = new();

    public override void Init()
    {
        base.Init();
        closeButton.onClick.AddListener(OnClickBackButton);
        receiveAllButton.onClick.AddListener(OnClickReceiveAllButton);
        items.Add(itemOrigin);
        itemOrigin.ReceiveButton.onClick.AddListener(() => OnClickReceiveButton(itemOrigin.PostData));
    }

    public override void Setup()
    {
        base.Setup();
        posts.Clear();
        Refresh();
        LoadPosts(0);
    }

    // 종류별로 차례로 불러옴
    void LoadPosts(int _typeIdx)
    {
        if (_typeIdx >= PostTypes.Length)
        {
            GameManager.Instance.UISystemScene.CloseSmallLoadingPanel();
            posts.Sort((a, b) => a.ExpirationDate.CompareTo(b.ExpirationDate));
            Refresh();
            return;
        }

        GameManager.Instance.UISystemScene.ShowSmallLoadingPanel();
        BackendManager.Instance.BackendPost.GetPostList(PostTypes[_typeIdx], (callback, list) =>
        {
            if (!callback.IsSuccess())
            {
                GameManager.Instance.UISystemScene.CloseSmallLoadingPanel();
                BackendManager.Instance.BackendError.ShowErrPopup(callback);
                return;
            }
            posts.AddRange(list);
            LoadPosts(_typeIdx + 1);
        });
    }

    void Refresh()
    {
        for (int i = 0; i < Mathf.Max(posts.Count, items.Count); i++)
        {
            if (i >= items.Count)
            {
                UIInGamePostItem item = Instantiate(itemOrigin, itemOrigin.transform.parent);
                item.ReceiveButton.onClick.AddListener(() => OnClickReceiveButton(item.PostData));
                items.Add(item);
            }
            items[i].gameObject.SetActive(i < posts.Count);
            if (i < posts.Count)
                items[i].Setup(posts[i]);
        }
        emptyObject.SetActive(posts.Count == 0);
        countText.text = StringManager.Instance.GetStringText("Msg_PostCount", posts.Count);
        receiveAllText.text = StringManager.Instance.GetStringText("Msg_ReceiveAll", posts.Count);
    }

    void OnClickReceiveButton(PostData _post)
    {
        GameManager.Instance.UISystemScene.ShowSmallLoadingPanel();
        BackendManager.Instance.BackendPost.ReceivePost(_post, callback => HandleReceived(callback, new List<PostData> { _post }));
    }

    // 우편이 있는 종류만 차례로 모두 받기
    void OnClickReceiveAllButton()
    {
        if (posts.Count == 0)
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_PostEmpty"));
            return;
        }

        ReceiveAll(0);
    }

    void ReceiveAll(int _typeIdx)
    {
        if (_typeIdx >= PostTypes.Length)
            return;

        List<PostData> received = posts.FindAll(x => x.PostType == PostTypes[_typeIdx]);
        if (received.Count == 0)
        {
            ReceiveAll(_typeIdx + 1);
            return;
        }

        GameManager.Instance.UISystemScene.ShowSmallLoadingPanel();
        BackendManager.Instance.BackendPost.ReceiveAll(PostTypes[_typeIdx], callback =>
        {
            HandleReceived(callback, received);
            if (callback.IsSuccess())
                ReceiveAll(_typeIdx + 1);
        });
    }

    void HandleReceived(BackendReturnObject _callback, List<PostData> _received)
    {
        GameManager.Instance.UISystemScene.CloseSmallLoadingPanel();
        if (!_callback.IsSuccess())
        {
            BackendManager.Instance.BackendError.ShowErrPopup(_callback);
            return;
        }

        foreach (PostData post in _received)
        {
            ItemManager.Instance.AddItems(post.Rewards);
            posts.Remove(post);
        }
        UserManager.Instance.SaveUserDatasImmediately();
        Refresh();
        GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_PostReceived"));
    }
}
