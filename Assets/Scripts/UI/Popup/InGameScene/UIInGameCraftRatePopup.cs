using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 대장간 확률 정보 : ◀ 제작 Lv ▶ (지금 레벨이면 현재 표시), 등급별 확률, 나오는 장비 레벨 범위
public class UIInGameCraftRatePopup : UIPopup
{
    [SerializeField] Button closeButton = null;
    [SerializeField] Button prevButton = null;
    [SerializeField] Button nextButton = null;
    [SerializeField] TMP_Text levelText = null;
    [SerializeField] GameObject currentObject = null;
    [SerializeField] TMP_Text itemLevelText = null;
    // 등급 순 (일반 ~ 초월)
    [SerializeField] TMP_Text[] rateTexts = null;

    int level = 1;

    public override void Init()
    {
        base.Init();
        closeButton.onClick.AddListener(OnClickBackButton);
        prevButton.onClick.AddListener(() => Move(-1));
        nextButton.onClick.AddListener(() => Move(1));
    }

    public void Show()
    {
        level = ItemManager.Instance.GetCraftLevelData().Craft_Level;
        Refresh();
    }

    void Move(int _step)
    {
        if (DataManager.Instance.CraftData.GetData(level + _step) == null)
            return;

        level += _step;
        Refresh();
    }

    void Refresh()
    {
        CraftData data = DataManager.Instance.CraftData.GetData(level);
        StringManager stringManager = StringManager.Instance;
        levelText.text = stringManager.GetStringText("Msg_CraftOpenLevel", level);
        currentObject.SetActive(level == ItemManager.Instance.GetCraftLevelData().Craft_Level);
        itemLevelText.text = stringManager.GetStringText("Msg_CraftItemLevel", data.Item_Level_Min, data.Item_Level_Max);
        for (int i = 0; i < rateTexts.Length; i++)
            rateTexts[i].text = $"{data.Grade_Rate[i]:0.##}%";
    }
}
