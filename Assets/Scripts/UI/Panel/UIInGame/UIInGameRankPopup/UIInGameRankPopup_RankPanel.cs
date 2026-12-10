using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 랭킹 탭 : 1~3위는 시상대, 4위부터 목록(첫 줄을 복제), 내 순위는 아래 고정. 열 때마다 내 점수 갱신 후 조회
public class UIInGameRankPopup_RankPanel : UIPanel
{
    const int PodiumCount = 3;

    [SerializeField] RankType rankType = RankType.Stage;
    // 1, 2, 3위 시상대
    [SerializeField] GameObject[] podiumObjects = null;
    // 전직 단계 그림 (JobChart Icon)
    [SerializeField] Image[] podiumCharacterImages = null;
    [SerializeField] TMP_Text[] podiumNameTexts = null;
    [SerializeField] TMP_Text[] podiumValueTexts = null;
    [SerializeField] TMP_Text resetText = null;
    [SerializeField] UIInGameRankItem itemOrigin = null;
    [SerializeField] UIInGameRankItem myItem = null;

    List<UIInGameRankItem> items = new();

    public override void Init()
    {
        base.Init();
        items.Add(itemOrigin);
    }

    public override void Setup()
    {
        base.Setup();
        UIInGameRankPopup.CurRankType = rankType;
        GameManager.Instance.UISystemScene.ShowSmallLoadingPanel();
        BackendRank backendRank = BackendManager.Instance.BackendRank;
        backendRank.GetRankList(rankType, (entries, mine) =>
        {
            GameManager.Instance.UISystemScene.CloseSmallLoadingPanel();
            resetText.text = StringManager.Instance.GetStringText($"Msg_RankReset_{backendRank.GetResetType(rankType)}");
            Refresh(entries, mine);
        });
    }

    void Refresh(List<RankEntry> _entries, RankEntry _mine)
    {
        for (int i = 0; i < PodiumCount; i++)
        {
            podiumObjects[i].SetActive(i < _entries.Count);
            if (i < _entries.Count)
            {
                podiumCharacterImages[i].sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, DataManager.Instance.JobData.GetData(_entries[i].JobTier).Icon);
                podiumNameTexts[i].text = _entries[i].Nickname;
                podiumValueTexts[i].text = UIInGameRankItem.ToValueString(rankType, _entries[i].Score);
            }
        }

        int listCount = Mathf.Max(0, _entries.Count - PodiumCount);
        for (int i = 0; i < Mathf.Max(listCount, items.Count); i++)
        {
            if (i >= items.Count)
                items.Add(Instantiate(itemOrigin, itemOrigin.transform.parent));
            items[i].gameObject.SetActive(i < listCount);
            if (i < listCount)
                items[i].Setup(_entries[PodiumCount + i], rankType);
        }

        if (_mine != null)
            myItem.Setup(_mine, rankType);
        else
            myItem.SetupNone();
    }
}
