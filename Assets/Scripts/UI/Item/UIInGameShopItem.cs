using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 상점 상품 카드 (재화·일반 탭) : 아이콘, 이름, 개수, 보너스, 구매 한도, 가격, 매진 가림
public class UIInGameShopItem : MonoBehaviour
{
    // 광고 상품 가격 자리 아이콘 (Icon 아틀라스)
    const string AdsIcon = "icon_shop_ad";

    [SerializeField] Button buyButton = null;
    [SerializeField] Image iconImage = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] TMP_Text countText = null;
    [SerializeField] GameObject bonusObject = null;
    [SerializeField] TMP_Text bonusText = null;
    [SerializeField] TMP_Text limitText = null;
    [SerializeField] Image priceIconImage = null;
    [SerializeField] TMP_Text priceText = null;
    [SerializeField] GameObject paidObject = null;
    [SerializeField] GameObject soldOutObject = null;

    public Button BuyButton => buyButton;
    public ShopData ShopData { get; private set; }

    public void Setup(ShopData _shopData, int _boughtCount)
    {
        ShopData = _shopData;
        iconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, _shopData.Icon);
        nameText.text = StringManager.Instance.GetStringText(_shopData.TextCode_Name);
        countText.text = _shopData.Reward_Value[0].ToCurrencyString();
        bonusObject.SetActive(_shopData.Bonus_Per > 0);
        bonusText.text = $"+{_shopData.Bonus_Per}%";
        SetLimit(limitText, soldOutObject, _shopData, _boughtCount);
        SetPrice(priceIconImage, priceText, paidObject, _shopData);
    }

    // 한도 : "매일 1/3" (없으면 빈칸), 다 사면 매진
    public static void SetLimit(TMP_Text _limitText, GameObject _soldOutObject, ShopData _shopData, int _boughtCount)
    {
        bool isLimited = _shopData.Limit_Type != ShopLimitType.None;
        _limitText.text = isLimited ? StringManager.Instance.GetStringText($"Msg_Limit{_shopData.Limit_Type}", _boughtCount, _shopData.Limit_Count) : string.Empty;
        _soldOutObject.SetActive(isLimited && _boughtCount >= _shopData.Limit_Count);
    }

    // 현금이면 "N원", 광고면 광고 아이콘과 "광고 보기", 아니면 재화 아이콘과 개수. 유료 재화로 사면 버튼 장식(보석 받침·진홍 빛)
    public static void SetPrice(Image _iconImage, TMP_Text _priceText, GameObject _paidObject, ShopData _shopData)
    {
        _iconImage.gameObject.SetActive(!_shopData.IsCash);
        if (!_shopData.IsCash)
            _iconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, _shopData.IsAds ? AdsIcon : ItemManager.Instance.GetItemData(_shopData.Price_Id).Icon);
        _priceText.text = _shopData.IsAds ? StringManager.Instance.GetStringText("Name_WatchAd")
            : _shopData.IsCash ? StringManager.Instance.GetStringText("Msg_CashPrice", _shopData.Price_Value.ToString("N0")) : _shopData.Price_Value.ToCurrencyString();
        _paidObject.SetActive(_shopData.Price_Id == (int)DataId.Cash);
    }
}
