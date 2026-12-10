using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 장비 소환 : 종류 탭, 그 종류의 최고 등급 장비 배너, 소환 레벨·게이지, 지금 레벨의 등급별 확률,
// 1/10/100회 (SystemChart, 소환권이 충분하면 소환권 아니면 보석), 소환권·보석. 결과는 UIInGameSummonResultPopup, 확률 정보는 UIInGameSummonRatePopup
public class UIInGameSummonPopup : UIPopup
{
    [SerializeField] Button closeButton = null;
    [SerializeField] Button[] tabButtons = null;
    [SerializeField] GameObject[] tabOnObjects = null;
    // 최고 등급 장비 4종
    [SerializeField] Image[] bannerImages = null;
    [SerializeField] TMP_Text titleText = null;
    [SerializeField] TMP_Text levelText = null;
    [SerializeField] Image gaugeImage = null;
    [SerializeField] TMP_Text gaugeText = null;
    [SerializeField] Button rateButton = null;
    // 등급 순 (일반 ~ 초월)
    [SerializeField] TMP_Text[] rateTexts = null;
    [SerializeField] UIInGameSummonCostButton[] costButtons = null;
    [SerializeField] Image ticketImage = null;
    [SerializeField] TMP_Text ticketText = null;
    [SerializeField] TMP_Text jewelText = null;

    SummonType summonType = SummonType.Weapon;

    public override void Init()
    {
        base.Init();
        closeButton.onClick.AddListener(OnClickBackButton);
        rateButton.onClick.AddListener(() => PopupManager.Instance.ShowPopup<UIInGameSummonRatePopup>().Show(summonType));
        for (int i = 0; i < tabButtons.Length; i++)
        {
            SummonType type = (SummonType)(i + 1);
            tabButtons[i].onClick.AddListener(() =>
            {
                summonType = type;
                Refresh();
            });
        }
        for (int i = 0; i < costButtons.Length; i++)
        {
            int idx = i;
            costButtons[i].Button.onClick.AddListener(() => OnClickCostButton(idx));
        }
        ItemManager.Instance.OnAddItem += HandleAddItem;
        ItemManager.Instance.OnChangeEquipment += Refresh;
    }

    public override void Setup()
    {
        base.Setup();
        Refresh();
    }

    void Refresh()
    {
        if (!gameObject.activeInHierarchy)
            return;

        ItemManager itemManager = ItemManager.Instance;
        StringManager stringManager = StringManager.Instance;
        for (int i = 0; i < tabOnObjects.Length; i++)
            tabOnObjects[i].SetActive(i == (int)summonType - 1);

        List<EquipmentData> datas = itemManager.GetEquipmentDatas((EquipType)summonType);
        List<EquipmentData> bests = datas.FindAll(x => x.Grade == datas[datas.Count - 1].Grade);
        for (int i = 0; i < bannerImages.Length; i++)
            bannerImages[i].sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, bests[i].Icon);
        titleText.text = stringManager.GetStringText("Msg_SummonTitle", stringManager.GetStringText($"Name_EquipType_{(int)summonType}"));

        SummonData levelData = itemManager.GetSummonLevelData(summonType);
        double max = levelData.Exp_End - levelData.Exp_Start;
        double cur = System.Math.Min(itemManager.GetSummonCount(summonType) - levelData.Exp_Start, max);
        levelText.text = stringManager.GetStringText("Msg_SummonLevel", levelData.Summon_Level);
        gaugeText.text = $"{cur:N0} / {max:N0}";
        gaugeImage.fillAmount = (float)(cur / max);

        float[] rates = new float[rateTexts.Length];
        foreach (SummonRateData rate in itemManager.GetSummonRates(summonType))
            rates[DataManager.Instance.EquipmentData.GetData(rate.Item_Id).Grade - 1] += rate.Rate;
        for (int i = 0; i < rateTexts.Length; i++)
            rateTexts[i].text = $"{rates[i]:0.##}%";
        RefreshCost();
    }

    void RefreshCost()
    {
        for (int i = 0; i < costButtons.Length; i++)
            costButtons[i].Setup(summonType, i, 1);
        int ticketId = DataManager.Instance.SystemData.Summon_Ticket[summonType];
        ticketImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, ItemManager.Instance.GetItemData(ticketId).Icon);
        ticketText.text = ItemManager.Instance.GetItemCount(ticketId).ToCurrencyString();
        jewelText.text = ItemManager.Instance.GetItemCount((int)DataId.Jewel).ToCurrencyString();
    }

    // 소환권·보석이 바뀌면
    void HandleAddItem(ItemData _itemData, double _addValue)
    {
        if (gameObject.activeInHierarchy && _itemData.Item_Type == ItemType.Goods)
            RefreshCost();
    }

    void OnClickCostButton(int _idx)
    {
        if (!costButtons[_idx].CheckCost())
            return;

        List<int> results = ItemManager.Instance.SummonItems(summonType, _idx, 1);
        PopupManager.Instance.ShowPopup<UIInGameSummonResultPopup>().ShowResult(summonType, _idx, results);
    }

    void OnDestroy()
    {
        if (!ItemManager.IsDestroyed)
        {
            ItemManager.Instance.OnAddItem -= HandleAddItem;
            ItemManager.Instance.OnChangeEquipment -= Refresh;
        }
    }
}
