using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 상점 패키지 카드 : 배너 그림(Bg 아틀라스), 이름, 구성품 수, 구매 한도, 구성품 가로 목록, 가격, 매진 가림
public class UIInGameShopPackageItem : MonoBehaviour
{
    // 목록에 한 번에 보이는 구성품 수. 넘으면 더 있다는 표시
    const int VisibleRewardCount = 5;

    [SerializeField] Button buyButton = null;
    [SerializeField] Image bannerImage = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] TMP_Text kindText = null;
    [SerializeField] TMP_Text limitText = null;
    [SerializeField] ScrollRect rewardScrollRect = null;
    [SerializeField] UIInGameRewardItem rewardOrigin = null;
    [SerializeField] GameObject moreObject = null;
    [SerializeField] Image priceIconImage = null;
    [SerializeField] TMP_Text priceText = null;
    [SerializeField] GameObject paidObject = null;
    [SerializeField] GameObject soldOutObject = null;

    public Button BuyButton => buyButton;
    public ShopData ShopData { get; private set; }

    List<UIInGameRewardItem> rewardItems = new();

    public void Setup(ShopData _shopData, int _boughtCount)
    {
        ShopData = _shopData;
        bannerImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Bg, _shopData.Icon);
        nameText.text = StringManager.Instance.GetStringText(_shopData.TextCode_Name);
        kindText.text = StringManager.Instance.GetStringText("Msg_RewardKinds", _shopData.Reward_Id.Length);
        if (rewardItems.Count == 0)
            rewardItems.Add(rewardOrigin);
        while (rewardItems.Count < _shopData.Reward_Id.Length)
            rewardItems.Add(Instantiate(rewardOrigin, rewardOrigin.transform.parent));
        for (int i = 0; i < rewardItems.Count; i++)
        {
            rewardItems[i].gameObject.SetActive(i < _shopData.Reward_Id.Length);
            if (i < _shopData.Reward_Id.Length)
                rewardItems[i].Setup(new RewardData(_shopData.Reward_Id[i], _shopData.Reward_Value[i]));
        }
        // 다 보이면 스크롤을 꺼서 끌기가 상점 목록으로 가게
        bool isMore = _shopData.Reward_Id.Length > VisibleRewardCount;
        rewardScrollRect.enabled = isMore;
        rewardScrollRect.horizontalNormalizedPosition = 0f;
        moreObject.SetActive(isMore);
        UIInGameShopItem.SetLimit(limitText, soldOutObject, _shopData, _boughtCount);
        UIInGameShopItem.SetPrice(priceIconImage, priceText, paidObject, _shopData);
    }
}
