using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 패스 : 스테이지 / 레벨 / 일일 접속 탭. 위 카드 (패스 이름, 진행 값, 프리미엄 구매), 아래 단계 줄 (받기는 그 단계의 무료·프리미엄 보상 함께).
// 프리미엄은 현금 상품 : 결제 연동 전이라 개발 빌드에서만 바로 구매
public class UIInGamePassPopup : UIPopup
{
    [SerializeField] Button closeButton = null;
    [SerializeField] Button[] tabButtons = null;
    [SerializeField] GameObject[] tabOnObjects = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] TMP_Text progressText = null;
    [SerializeField] Button premiumButton = null;
    [SerializeField] TMP_Text premiumPriceText = null;
    // 구매했으면 버튼 대신
    [SerializeField] GameObject premiumOnObject = null;
    [SerializeField] ScrollRect scrollRect = null;
    [SerializeField] UIInGamePassItem itemOrigin = null;

    List<UIInGamePassItem> items = new();
    PassType passType = PassType.Stage;

    public override void Init()
    {
        base.Init();
        closeButton.onClick.AddListener(OnClickBackButton);
        for (int i = 0; i < tabButtons.Length; i++)
        {
            PassType type = (PassType)(i + 1);
            tabButtons[i].onClick.AddListener(() =>
            {
                passType = type;
                scrollRect.verticalNormalizedPosition = 1f;
                Refresh();
            });
        }
        premiumButton.onClick.AddListener(OnClickPremiumButton);
        AddItem(itemOrigin);
        InGameMissionManager.Instance.OnChangeMission += Refresh;
    }

    public override void Setup()
    {
        base.Setup();
        Refresh();
    }

    void AddItem(UIInGamePassItem _item)
    {
        _item.ClaimButton.onClick.AddListener(() => PopupManager.Instance.ShowPopup<UIInGameRewardPopup>().ShowResult(InGameMissionManager.Instance.ClaimPass(_item.PassData)));
        items.Add(_item);
    }

    void Refresh()
    {
        if (!gameObject.activeInHierarchy)
            return;

        InGameMissionManager missionManager = InGameMissionManager.Instance;
        StringManager stringManager = StringManager.Instance;
        for (int i = 0; i < tabOnObjects.Length; i++)
            tabOnObjects[i].SetActive(i == (int)passType - 1);
        nameText.text = stringManager.GetStringText($"Name_Pass_{(int)passType}");
        int progress = missionManager.GetPassProgress(passType);
        string value = passType == PassType.Stage ? $"{DataManager.Instance.StageData.GetData(progress).World_Id}-{DataManager.Instance.StageData.GetData(progress).Stage_Number}"
            : passType == PassType.Level ? $"Lv.{progress}" : stringManager.GetStringText("Msg_LoginDay", progress);
        progressText.text = stringManager.GetStringText($"Msg_PassProgress_{(int)passType}", value);
        bool isPremium = missionManager.IsPremium(passType);
        premiumButton.gameObject.SetActive(!isPremium);
        premiumOnObject.SetActive(isPremium);
        premiumPriceText.text = stringManager.GetStringText("Msg_CashPrice", DataManager.Instance.SystemData.Pass_Price[passType].ToString("N0"));

        List<PassData> passes = missionManager.GetPasses(passType);
        while (items.Count < passes.Count)
            AddItem(Instantiate(itemOrigin, itemOrigin.transform.parent));
        for (int i = 0; i < items.Count; i++)
        {
            items[i].gameObject.SetActive(i < passes.Count);
            if (i < passes.Count)
                items[i].Setup(passes[i]);
        }
    }

    void OnClickPremiumButton()
    {
        if (!GameManager.Instance.IsDevelopBuild)
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_ComingSoon"));
            return;
        }
        InGameMissionManager.Instance.BuyPremium(passType);
    }

    void OnDestroy()
    {
        InGameMissionManager.Instance.OnChangeMission -= Refresh;
    }
}
