using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 상점 : 패키지(한정·주간) / 재화(유료 재화·보석) / 일반(마일리지·광고) 탭, 탭마다 하위 메뉴 둘. 패키지는 배너 카드 목록, 나머지는 격자.
// 현금으로 사는 건 유료 재화뿐 (결제 연동 전이라 개발 빌드에서만 바로 지급), 광고 상품은 광고를 보면 지급. 구매 한도는 일간(KST 0시)·주간(월요일 0시)마다 초기화
public class UIInGameShopPopup : UIPopup
{
    // 탭 버튼 순서
    // Guild 는 탭 버튼 없이 길드 팝업에서만 (ShowGuildTab)
    enum Tab { Package, Goods, General, Guild }

    // 탭마다 하위 메뉴의 상품 종류와 이름
    static readonly ShopTab[][] SubShopTabs = { new[] { ShopTab.Limited, ShopTab.Weekly }, new[] { ShopTab.Cash, ShopTab.Jewel }, new[] { ShopTab.Mileage, ShopTab.Ads } };
    static readonly string[][] SubNameKeys = { new[] { "Name_Limited", "Name_Weekly" }, new[] { "Name_PaidGoods", "Goods_Name_3" }, new[] { "Goods_Name_5", "Name_Ads" } };

    [SerializeField] Button closeButton = null;
    [SerializeField] Button[] tabButtons = null;
    [SerializeField] GameObject[] tabOnObjects = null;
    [SerializeField] Button[] subButtons = null;
    [SerializeField] GameObject[] subOnObjects = null;
    [SerializeField] TMP_Text[] subTexts = null;
    // 하위 메뉴 줄 오른쪽 : 보유 재화 (아이콘·개수, 부모가 한 칸), 주간·광고는 초기화 시간
    [SerializeField] Image[] goodsIcons = null;
    [SerializeField] TMP_Text[] goodsTexts = null;
    [SerializeField] TMP_Text resetText = null;
    [SerializeField] ScrollRect scrollRect = null;
    [SerializeField] UIInGameShopPackageItem packageOrigin = null;
    [SerializeField] GameObject gridObject = null;
    [SerializeField] UIInGameShopItem itemOrigin = null;

    List<UIInGameShopPackageItem> packageItems = new();
    List<UIInGameShopItem> items = new();
    Tab tab = Tab.Package;
    int sub = 0;

    UserShopData UserShopData => UserManager.Instance.UserShopData;
    ShopTab CurShopTab => tab == Tab.Guild ? ShopTab.Guild : SubShopTabs[(int)tab][sub];

    public override void Init()
    {
        base.Init();
        closeButton.onClick.AddListener(OnClickBackButton);
        for (int i = 0; i < tabButtons.Length; i++)
        {
            Tab idx = (Tab)i;
            tabButtons[i].onClick.AddListener(() =>
            {
                tab = idx;
                sub = 0;
                scrollRect.verticalNormalizedPosition = 1f;
                Refresh();
            });
        }
        for (int i = 0; i < subButtons.Length; i++)
        {
            int idx = i;
            subButtons[i].onClick.AddListener(() =>
            {
                sub = idx;
                scrollRect.verticalNormalizedPosition = 1f;
                Refresh();
            });
        }
        AddPackageItem(packageOrigin);
        AddItem(itemOrigin);
    }

    public override void Setup()
    {
        base.Setup();
        ResetLimits();
        Refresh();
        InvokeRepeating(nameof(RefreshResetText), 0f, 1f);
    }

    public void ShowGuildTab()
    {
        tab = Tab.Guild;
        sub = 0;
        scrollRect.verticalNormalizedPosition = 1f;
        Refresh();
    }

    public override void ClosePopup()
    {
        if (tab == Tab.Guild)
            tab = Tab.Package;
        CancelInvoke(nameof(RefreshResetText));
        base.ClosePopup();
    }

    void AddPackageItem(UIInGameShopPackageItem _item)
    {
        _item.BuyButton.onClick.AddListener(() => Buy(_item.ShopData));
        packageItems.Add(_item);
    }

    void AddItem(UIInGameShopItem _item)
    {
        _item.BuyButton.onClick.AddListener(() => Buy(_item.ShopData));
        items.Add(_item);
    }

    void Refresh()
    {
        ShopTab shopTab = CurShopTab;
        for (int i = 0; i < tabOnObjects.Length; i++)
            tabOnObjects[i].SetActive(i == (int)tab);
        // 길드 상점은 하위 메뉴 첫 칸에 이름만
        for (int i = 0; i < subButtons.Length; i++)
        {
            subButtons[i].gameObject.SetActive(tab != Tab.Guild || i == 0);
            subOnObjects[i].SetActive(i == sub);
            subTexts[i].text = StringManager.Instance.GetStringText(tab == Tab.Guild ? "Name_GuildShop" : SubNameKeys[(int)tab][i]);
        }

        List<ShopData> datas = new List<ShopData>(DataManager.Instance.ShopData.Datas.Values).FindAll(x => x.Shop_Tab == shopTab);
        datas.Sort((a, b) => a.Sort.CompareTo(b.Sort));
        bool isPackage = shopTab == ShopTab.Limited || shopTab == ShopTab.Weekly;
        List<ShopData> packages = isPackage ? datas : new();
        List<ShopData> grids = isPackage ? new() : datas;

        while (packageItems.Count < packages.Count)
            AddPackageItem(Instantiate(packageOrigin, packageOrigin.transform.parent));
        for (int i = 0; i < packageItems.Count; i++)
        {
            packageItems[i].gameObject.SetActive(i < packages.Count);
            if (i < packages.Count)
                packageItems[i].Setup(packages[i], UserShopData.Counts.GetValueOrDefault(packages[i].Data_Id));
        }
        while (items.Count < grids.Count)
            AddItem(Instantiate(itemOrigin, itemOrigin.transform.parent));
        for (int i = 0; i < items.Count; i++)
        {
            items[i].gameObject.SetActive(i < grids.Count);
            if (i < grids.Count)
                items[i].Setup(grids[i], UserShopData.Counts.GetValueOrDefault(grids[i].Data_Id));
        }
        gridObject.SetActive(grids.Count > 0);

        bool isReset = shopTab == ShopTab.Weekly || shopTab == ShopTab.Ads;
        resetText.gameObject.SetActive(isReset);
        DataId[] goods = isReset ? new DataId[0] : shopTab == ShopTab.Jewel ? new[] { DataId.Cash, DataId.Jewel }
            : shopTab == ShopTab.Mileage ? new[] { DataId.Mileage } : shopTab == ShopTab.Guild ? new[] { DataId.GuildCoin } : new[] { DataId.Cash };
        for (int i = 0; i < goodsIcons.Length; i++)
        {
            goodsIcons[i].transform.parent.gameObject.SetActive(i < goods.Length);
            if (i < goods.Length)
            {
                goodsIcons[i].sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, ItemManager.Instance.GetItemData((int)goods[i]).Icon);
                goodsTexts[i].text = ItemManager.Instance.GetItemCount((int)goods[i]).ToCurrencyString();
            }
        }
    }

    // 주간은 주간, 나머지는 일간 초기화까지 남은 시간. 일간 초기화 시각이 지나면 초기화 (월요일 0시도 일간과 같은 시각)
    void RefreshResetText()
    {
        long now = TimeManager.Instance.GetCurrentTimeStamp();
        if (UserShopData.DailyResetTimestamp <= now)
        {
            ResetLimits();
            Refresh();
            return;
        }
        long remain = (CurShopTab == ShopTab.Weekly ? UserShopData.WeeklyResetTimestamp : UserShopData.DailyResetTimestamp) - now;
        string time = $"{remain / 3600 % 24:00}:{remain / 60 % 60:00}:{remain % 60:00}";
        resetText.text = remain >= 86400 ? StringManager.Instance.GetStringText("Msg_ResetRemainDay", remain / 86400, time) : StringManager.Instance.GetStringText("Msg_ResetRemain", time);
    }

    // 초기화 시각이 지났으면 그 종류의 구매 횟수를 지우고 다음 시각으로
    void ResetLimits()
    {
        long now = TimeManager.Instance.GetCurrentTimeStamp();
        bool isDaily = now >= UserShopData.DailyResetTimestamp;
        bool isWeekly = now >= UserShopData.WeeklyResetTimestamp;
        if (!isDaily && !isWeekly)
            return;

        foreach (ShopData shopData in DataManager.Instance.ShopData.Datas.Values)
        {
            if ((isDaily && shopData.Limit_Type == ShopLimitType.Daily) || (isWeekly && shopData.Limit_Type == ShopLimitType.Weekly))
                UserShopData.Counts.Remove(shopData.Data_Id);
        }
        DateTime nowDateTime = TimeManager.Instance.GetCurrentDateTime();
        if (isDaily)
            UserShopData.DailyResetTimestamp = TimeManager.Instance.GetNextDailyResetTimeStamp(nowDateTime);
        if (isWeekly)
            UserShopData.WeeklyResetTimestamp = TimeManager.Instance.GetNextWeeklyResetTimeStamp(nowDateTime);
        UserManager.Instance.AddSaveUserData(UserShopData);
    }

    void Buy(ShopData _shopData)
    {
        int boughtCount = UserShopData.Counts.GetValueOrDefault(_shopData.Data_Id);
        string errorKey = _shopData.Limit_Type != ShopLimitType.None && boughtCount >= _shopData.Limit_Count ? "Msg_SoldOut"
            : _shopData.IsCash && !GameManager.Instance.IsDevelopBuild ? "Msg_ComingSoon"
            : !_shopData.IsCash && !_shopData.IsAds && ItemManager.Instance.GetItemCount(_shopData.Price_Id) < _shopData.Price_Value ? "Msg_NotEnoughCost" : null;
        if (errorKey != null)
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText(errorKey));
            return;
        }

        if (_shopData.IsAds)
        {
            AdsManager.Instance.ShowRewardedAd(() => Give(_shopData));
            return;
        }
        if (!_shopData.IsCash)
            ItemManager.Instance.UseItem(_shopData.Price_Id, _shopData.Price_Value);
        Give(_shopData);
    }

    // 구성품 지급, 한도 횟수 기록, 보상 팝업
    void Give(ShopData _shopData)
    {
        List<RewardData> results = new();
        for (int i = 0; i < _shopData.Reward_Id.Length; i++)
            ItemManager.Instance.AddItem(ItemManager.Instance.GetItemData(_shopData.Reward_Id[i]), _shopData.Reward_Value[i], results);
        if (_shopData.Limit_Type != ShopLimitType.None)
        {
            UserShopData.Counts[_shopData.Data_Id] = UserShopData.Counts.GetValueOrDefault(_shopData.Data_Id) + 1;
            UserManager.Instance.AddSaveUserData(UserShopData);
        }
        PopupManager.Instance.ShowPopup<UIInGameRewardPopup>().ShowResult(results);
        Refresh();
    }
}
