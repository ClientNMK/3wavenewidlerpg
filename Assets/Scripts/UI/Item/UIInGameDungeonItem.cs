using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 던전 1종 : 배너(던전 맵 + 그 단계 몬스터), 이름, 도전할 단계(최고 클리어 다음, 끝까지 깼으면 마지막), 그 단계 보상, 입장권(없는 던전은 숨김), 입장, 소탕(입장권 던전만)
public class UIInGameDungeonItem : MonoBehaviour
{
    [SerializeField] Image bannerImage = null;
    [SerializeField] Image monsterImage = null;
    [SerializeField] TMP_Text monsterNameText = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] TMP_Text stepText = null;
    [SerializeField] UIInGameRewardItem rewardItem = null;
    [SerializeField] GameObject ticketObject = null;
    [SerializeField] Image ticketIconImage = null;
    [SerializeField] TMP_Text ticketText = null;
    [SerializeField] Button enterButton = null;
    [SerializeField] Button sweepButton = null;

    public WorldData WorldData { get; private set; }
    public DungeonData DungeonData { get; private set; }
    // 소탕할 단계 (최고 클리어 단계, 없으면 null)
    public DungeonData SweepData { get; private set; }
    // 입장권이 없는 던전은 항상 true
    public bool HasTicket { get; private set; }
    public Button EnterButton => enterButton;
    public Button SweepButton => sweepButton;

    public void Setup(WorldData _worldData)
    {
        WorldData = _worldData;
        bannerImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Bg, WorldData.World_Resource);
        nameText.text = StringManager.Instance.GetStringText(WorldData.TextCode_Name);
        ticketObject.SetActive(WorldData.Goods_Id > 0);
        sweepButton.gameObject.SetActive(WorldData.Goods_Id > 0);
        if (WorldData.Goods_Id > 0)
            ticketIconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, ItemManager.Instance.GetItemData(WorldData.Goods_Id).Icon);
    }

    public void Refresh()
    {
        SerializableChartData<DungeonData> dungeonDatas = DataManager.Instance.DungeonData;
        int clearStep = UserManager.Instance.UserDungeonData.GetStep(WorldData.Dungeon_Type);
        SweepData = dungeonDatas.GetData(DungeonData.GetId(WorldData.Dungeon_Type, clearStep));
        DungeonData = dungeonDatas.GetData(DungeonData.GetId(WorldData.Dungeon_Type, clearStep + 1)) ?? SweepData;
        stepText.text = StringManager.Instance.GetStringText("Msg_DungeonStep", DungeonData.Step);
        rewardItem.Setup(new RewardData(DungeonData.Reward_Item_Id[0], DungeonData.Reward_Item_Value[0]));
        MonsterData monsterData = DataManager.Instance.MonsterData.GetData(DungeonData.Monster_Id[0]);
        monsterImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, monsterData.Resource);
        monsterNameText.text = StringManager.Instance.GetStringText(monsterData.TextCode_Name);

        HasTicket = true;
        if (WorldData.Goods_Id > 0)
        {
            double count = ItemManager.Instance.GetItemCount(WorldData.Goods_Id);
            ticketText.text = count.ToCurrencyString();
            HasTicket = count >= 1;
        }
    }
}
