using System;
using System.Collections.Generic;
using BackEnd;
using LitJson;

// 우편 1통. 보상은 GoodsChart Data_Id + 수량
public class PostData
{
    public PostType PostType;
    public string InDate;
    public string Title;
    public string Author;
    public DateTime ExpirationDate;
    public List<RewardData> Rewards = new();
}

// 뒤끝 우편 : 운영자(Admin)·랭킹(Rank) 우편 조회, 받기
public class BackendPost
{
    public void GetPostList(PostType _postType, Action<BackendReturnObject, List<PostData>> _onComplete)
    {
        Backend.UPost.GetPostList(_postType, 100, callback =>
        {
            List<PostData> posts = new();
            if (callback.IsSuccess())
            {
                JsonData list = callback.GetReturnValuetoJSON()["postList"];
                for (int i = 0; i < list.Count; i++)
                    posts.Add(ParsePost(_postType, list[i]));
            }
            _onComplete?.Invoke(callback, posts);
        });
    }

    public void ReceivePost(PostData _post, Action<BackendReturnObject> _onComplete)
    {
        Backend.UPost.ReceivePostItem(_post.PostType, _post.InDate, callback => _onComplete?.Invoke(callback));
    }

    public void ReceiveAll(PostType _postType, Action<BackendReturnObject> _onComplete)
    {
        Backend.UPost.ReceivePostItemAll(_postType, callback => _onComplete?.Invoke(callback));
    }

    static PostData ParsePost(PostType _postType, JsonData _json)
    {
        PostData post = new()
        {
            PostType = _postType,
            InDate = _json["inDate"].ToString(),
            Title = _json["title"].ToString(),
            Author = _json.ContainsKey("author") ? _json["author"].ToString() : string.Empty,
            ExpirationDate = TimeManager.Instance.ParseToDateTimeKST(_json["expirationDate"].ToString()),
        };
        JsonData items = _json["items"];
        for (int i = 0; i < items.Count; i++)
            post.Rewards.Add(new RewardData(GameUtils.GameUtils.TryParse<int>("Data_Id", items[i]["item"]), GameUtils.GameUtils.TryParse<double>("itemCount", items[i])));
        return post;
    }
}
