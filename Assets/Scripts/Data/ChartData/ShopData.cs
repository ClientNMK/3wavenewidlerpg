using System;
using LitJson;

// 상점 하위 메뉴. 상점 탭마다 둘 (패키지 : 한정·주간, 재화 : 유료 재화·보석, 일반 : 마일리지·광고)
public enum ShopTab
{
    Limited = 1,
    Weekly,
    Cash,
    Jewel,
    Mileage,
    Ads,
    // 길드 코인으로 사는 상품 (길드 팝업의 길드 상점)
    Guild,
}

public enum ShopLimitType
{
    None = 0,
    Once,
    // KST 0시 초기화
    Daily,
    // 월요일 0시 초기화
    Weekly,
}

// 상점 상품. Price_Id 0 = 현금 (Price_Value 원), 광고 상품은 광고를 보면 지급, 아니면 그 재화 Price_Value 개. Limit_Type 마다 Limit_Count 번까지
[Serializable]
public class ShopData : ChartDataBase
{
    public ShopTab Shop_Tab;
    public string TextCode_Name;
    // Icon 아틀라스 (패키지는 Bg 아틀라스의 배너 그림)
    public string Icon;
    public int[] Reward_Id;
    public double[] Reward_Value;
    public int Price_Id;
    public double Price_Value;
    public ShopLimitType Limit_Type;
    public int Limit_Count;
    // 보석 추가 지급 표시 (%)
    public int Bonus_Per;
    public int Sort;

    public bool IsAds => Shop_Tab == ShopTab.Ads;
    public bool IsCash => !IsAds && Price_Id == 0;

    public override void SetData(JsonData _jsonData)
    {
        base.SetData(_jsonData);
        Shop_Tab = (ShopTab)GameUtils.GameUtils.TryParse<int>("Shop_Tab", _jsonData);
        TextCode_Name = GameUtils.GameUtils.TryParse<string>("TextCode_Name", _jsonData);
        Icon = GameUtils.GameUtils.TryParse<string>("Icon", _jsonData);
        Reward_Id = TryParseArray<int>("Reward_Id", _jsonData);
        Reward_Value = TryParseArray<double>("Reward_Value", _jsonData);
        Price_Id = GameUtils.GameUtils.TryParse<int>("Price_Id", _jsonData);
        Price_Value = GameUtils.GameUtils.TryParse<double>("Price_Value", _jsonData);
        Limit_Type = (ShopLimitType)GameUtils.GameUtils.TryParse<int>("Limit_Type", _jsonData);
        Limit_Count = GameUtils.GameUtils.TryParse<int>("Limit_Count", _jsonData);
        Bonus_Per = GameUtils.GameUtils.TryParse<int>("Bonus_Per", _jsonData);
        Sort = GameUtils.GameUtils.TryParse<int>("Sort", _jsonData);
    }
}
