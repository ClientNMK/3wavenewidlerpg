using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Spine.Unity;
using GameUtils;

// 컨텐츠 › 대전 탭 (시안 Entry_PX) : 내 카드(아바타·이름·전투력, 점수·순위·남은 도전), 랭킹 1~3위 성탑 단상 위 기사(전직 외형·오라), 입장 = 대전 팝업.
// 열 때마다 내 행(주간 초기화 반영)과 랭킹을 다시 읽음. 정산 시간(일 23:55 ~ 월 01:00)에는 부르지 않고 내 카드만 (점수·순위 비움, 1~3위 끔)
public class UIInGameContentsPopup_PvpPanel : UIPanel
{
    const int PodiumCount = 3;

    // 전직 단계(JobTier) 순서
    [SerializeField] Sprite[] avatarSprites = null;
    [SerializeField] Sprite[] frameSprites = null;
    [SerializeField] SkeletonDataAsset[] jobSkeletonDatas = null;
    [SerializeField] Image avatarImage = null;
    [SerializeField] Image frameImage = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] TMP_Text powerText = null;
    [SerializeField] TMP_Text scoreText = null;
    [SerializeField] TMP_Text rankText = null;
    [SerializeField] TMP_Text triesText = null;
    // 1, 2, 3위 기사·이름·점수 (순위에 없으면 끔, 단상은 그대로)
    [SerializeField] GameObject[] podiumObjects = null;
    [SerializeField] SkeletonGraphic[] podiumSpines = null;
    [SerializeField] UICharacterAura[] podiumAuras = null;
    [SerializeField] TMP_Text[] podiumNameTexts = null;
    [SerializeField] TMP_Text[] podiumScoreTexts = null;
    [SerializeField] Button enterButton = null;

    static BackendPvp Pvp => BackendManager.Instance.BackendPvp;

    // 입장·결과의 다시 도전 : 정산 시간이면 안내만
    public static void ShowPvpPopup()
    {
        if (Pvp.IsSettling)
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_PvpSettling"));
        else
            PopupManager.Instance.ShowPopup<UIInGamePvpPopup>();
    }

    public override void Init()
    {
        base.Init();
        enterButton.onClick.AddListener(ShowPvpPopup);
    }

    public override void Setup()
    {
        base.Setup();
        if (Pvp.IsSettling)
        {
            RefreshMine();
            scoreText.text = rankText.text = "-";
            foreach (GameObject podiumObject in podiumObjects)
                podiumObject.SetActive(false);
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_PvpSettling"));
            return;
        }

        GameManager.Instance.UISystemScene.ShowSmallLoadingPanel();
        Pvp.Setup(() =>
        {
            RefreshMine();
            BackendManager.Instance.BackendRank.GetRankList(RankType.Pvp, (entries, mine) =>
            {
                GameManager.Instance.UISystemScene.CloseSmallLoadingPanel();
                Refresh(entries, mine);
            });
        });
    }

    void RefreshMine()
    {
        SystemData systemData = DataManager.Instance.SystemData;
        PvpData myData = Pvp.MyData;
        myData.TakeSnapshot();
        avatarImage.sprite = avatarSprites[myData.JobTier];
        frameImage.sprite = frameSprites[myData.JobTier];
        nameText.text = myData.Nickname;
        powerText.text = StringManager.Instance.GetStringText("Msg_GuildPower", ((BigDouble)myData.Power).ToCurrencyString());
        scoreText.text = myData.DisplayScore.ToString("N0");
        triesText.text = StringManager.Instance.GetStringText("Msg_PvpCount", Pvp.TriesLeft, systemData.Pvp_Daily);
    }

    void Refresh(List<RankEntry> _entries, RankEntry _mine)
    {
        StringManager stringManager = StringManager.Instance;
        rankText.text = _mine != null ? stringManager.GetStringText("Msg_RankOne", _mine.Rank) : stringManager.GetStringText("Msg_RankNone");
        for (int i = 0; i < PodiumCount; i++)
        {
            podiumObjects[i].SetActive(i < _entries.Count);
            if (i >= _entries.Count)
                continue;

            RankEntry entry = _entries[i];
            podiumSpines[i].skeletonDataAsset = jobSkeletonDatas[entry.JobTier];
            podiumSpines[i].Initialize(true);
            MainCharacter.SetDefaultSkin(podiumSpines[i].Skeleton);
            podiumAuras[i].Setup(entry.JobTier);
            podiumNameTexts[i].text = entry.Nickname;
            podiumScoreTexts[i].text = UIInGameRankItem.ToValueString(RankType.Pvp, entry.Score);
        }
    }
}
