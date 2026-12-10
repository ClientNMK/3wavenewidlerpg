using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 유물 한 줄 : 레벨 따라 테 색(철·청동·은·금)과 눈금, 아이콘, 이름·레벨, 보유 효과·다음 효과, 조각 게이지, 강화.
// 만렙이면 MAX, 남은 조각이 있으면 다이아 반환. 미획득이면 가림
public class UIInGameRelicItem : MonoBehaviour
{
    // 눈금 0~2 철, 3~5 청동, 6~8 은, 9~ 금
    static readonly Color[] TierColors = { new(0.59f, 0.59f, 0.64f), new(0.84f, 0.57f, 0.36f), new(0.86f, 0.89f, 0.96f), new(1f, 0.81f, 0.38f) };
    static readonly Color PipOffColor = new(0.25f, 0.23f, 0.31f);

    [SerializeField] Image frameImage = null;
    [SerializeField] Image iconImage = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] TMP_Text levelText = null;
    // 최대 레벨을 개수만큼 나눈 단계마다 하나
    [SerializeField] Image[] pipImages = null;
    [SerializeField] TMP_Text effectText = null;
    [SerializeField] TMP_Text nextEffectText = null;
    [SerializeField] GameObject gaugeObject = null;
    [SerializeField] Image gaugeImage = null;
    [SerializeField] TMP_Text gaugeText = null;
    [SerializeField] Button enhanceButton = null;
    [SerializeField] Button returnButton = null;
    [SerializeField] TMP_Text returnText = null;
    [SerializeField] GameObject maxObject = null;
    [SerializeField] GameObject lockObject = null;

    public Button EnhanceButton => enhanceButton;
    public Button ReturnButton => returnButton;
    public int RelicId { get; private set; } = 0;
    StatData statData = null;
    int maxLevel = 0;

    public void Setup(int _relicId)
    {
        RelicId = _relicId;
        RelicData relicData = ItemManager.Instance.GetRelicData(_relicId, 0);
        statData = DataManager.Instance.StatData.GetData((int)relicData.Have_Stat_Id);
        maxLevel = relicData.Max_Level;
        iconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, relicData.Icon);
        nameText.text = StringManager.Instance.GetStringText(relicData.TextCode_Name);
    }

    public void Refresh()
    {
        ItemManager itemManager = ItemManager.Instance;
        StringManager stringManager = StringManager.Instance;
        int level = itemManager.GetRelicLevel(RelicId);
        int count = itemManager.GetRelicCount(RelicId);
        bool isMax = level >= maxLevel;
        int pip = level * pipImages.Length / maxLevel;
        Color color = TierColors[Mathf.Min(pip / 3, TierColors.Length - 1)];
        frameImage.color = color;
        for (int i = 0; i < pipImages.Length; i++)
            pipImages[i].color = i < pip ? color : PipOffColor;
        lockObject.SetActive(!itemManager.IsOwnedRelic(RelicId));
        levelText.text = $"Lv.{level}";
        effectText.text = $"{stringManager.GetStringText(statData.TextCode_Name)} +{statData.ToValueString(itemManager.GetRelicStat(RelicId, level))}";
        nextEffectText.text = isMax ? stringManager.GetStringText("Msg_MaxLevel") : stringManager.GetStringText("Msg_NextValue", statData.ToValueString(itemManager.GetRelicStat(RelicId, level + 1)));
        gaugeObject.SetActive(!isMax);
        enhanceButton.gameObject.SetActive(!isMax);
        returnButton.gameObject.SetActive(isMax && count > 0);
        maxObject.SetActive(isMax && count == 0);
        if (isMax)
        {
            returnText.text = itemManager.GetRelicReturnJewel(RelicId).ToCurrencyString();
            return;
        }

        int need = itemManager.GetRelicData(RelicId, level).Upgrade_Goods_Value;
        gaugeImage.fillAmount = Mathf.Min(1f, (float)count / need);
        gaugeText.text = $"{count} / {need}";
    }
}
