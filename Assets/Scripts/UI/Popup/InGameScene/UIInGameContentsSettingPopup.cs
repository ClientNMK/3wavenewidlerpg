using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 자동 도전 : 고른 던전(PlayerPrefs, 계정별)을 목록 순서대로, 입장권이 있는 동안 다음 단계(다 깼으면 마지막 단계)에 도전.
// 실패하거나 입장권이 없으면 다음 던전, 다 돌면 스테이지로. 던전 결과 팝업에서 나가기를 누르면 멈춤. 줄마다 도전 순서·상태, 아래에 도전 수·최대 입장권 요약
public class UIInGameContentsSettingPopup : UIPopup
{
    [SerializeField] Button closeButton = null;
    [SerializeField] UIInGameContentsSettingButton itemOrigin = null;
    [SerializeField] TMP_Text summaryText = null;
    [SerializeField] Button startButton = null;

    List<UIInGameContentsSettingButton> items = new();

    static readonly List<WorldData> autoWorlds = new();
    public static bool IsAutoChallenge => autoWorlds.Count > 0;
    static string SelectedKey => $"ContentsAutoChallenge_{UserManager.Instance.UserInfo.inDate}";

    public override void Init()
    {
        base.Init();
        closeButton.onClick.AddListener(OnClickBackButton);
        startButton.onClick.AddListener(OnClickStartButton);
        foreach (WorldData worldData in DataManager.Instance.WorldData.Datas.Values)
        {
            if (worldData.World_Type != WorldType.Dungeon)
                continue;

            UIInGameContentsSettingButton item = items.Count == 0 ? itemOrigin : Instantiate(itemOrigin, itemOrigin.transform.parent);
            item.Setup(worldData, false, 0, null);
            item.Button.onClick.AddListener(() => OnClickItem(item));
            items.Add(item);
        }
    }

    public override void Setup()
    {
        base.Setup();
        StringManager stringManager = StringManager.Instance;
        List<int> selectedIds = GetSelectedIds();
        int order = 0;
        double ticketCount = 0;
        foreach (UIInGameContentsSettingButton item in items)
        {
            WorldData worldData = item.WorldData;
            bool isCheck = selectedIds.Contains(worldData.Data_Id);
            DungeonData dungeonData = GetEnterDungeonData(worldData);
            bool isEnter = isCheck && dungeonData != null;
            string status = !isCheck ? stringManager.GetStringText("Msg_AutoChallengeOff")
                : isEnter ? stringManager.GetStringText("Msg_AutoChallengeFrom", dungeonData.Step)
                : stringManager.GetStringText(worldData.Goods_Id > 0 ? "Msg_AutoChallengeNoTicket" : "Msg_AutoChallengeNoStep");
            if (isEnter && worldData.Goods_Id > 0)
                ticketCount += ItemManager.Instance.GetItemCount(worldData.Goods_Id);
            item.Setup(worldData, isCheck, isEnter ? ++order : 0, status);
        }
        summaryText.text = stringManager.GetStringText("Msg_AutoChallengeSummary", order, ticketCount);
    }

    void OnClickItem(UIInGameContentsSettingButton _item)
    {
        List<int> selectedIds = GetSelectedIds();
        int worldId = _item.WorldData.Data_Id;
        if (!selectedIds.Remove(worldId))
            selectedIds.Add(worldId);
        PlayerPrefs.SetString(SelectedKey, string.Join(",", selectedIds));
        Setup();
    }

    // 보스 도전·던전 중에는 시작 불가
    void OnClickStartButton()
    {
        if (InGameManager.Instance.CurInGameType != InGameType.Stage_Normal)
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_CannotMoveStage"));
            return;
        }

        List<int> selectedIds = GetSelectedIds();
        autoWorlds.Clear();
        autoWorlds.AddRange(items.Select(x => x.WorldData).Where(x => selectedIds.Contains(x.Data_Id)));
        if (!EnterAutoChallenge())
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_NoAutoChallengeDungeon"));
    }

    // 결과 팝업 시간이 다 되면 : 실패한 던전은 빼고 이어서 도전. 더 없으면 false
    public static bool ContinueAutoChallenge(bool _isClear)
    {
        if (!_isClear)
            autoWorlds.RemoveAt(0);
        return EnterAutoChallenge();
    }

    public static void StopAutoChallenge() => autoWorlds.Clear();

    static bool EnterAutoChallenge()
    {
        while (autoWorlds.Count > 0)
        {
            DungeonData dungeonData = GetEnterDungeonData(autoWorlds[0]);
            if (dungeonData != null)
            {
                PopupManager.Instance.CloseAllPopup();
                InGameManager.Instance.UIInGameScene.FadeInOut(() => InGameMapManager.Instance.MoveInGameStage(InGameType.Dungeon, dungeonData));
                return true;
            }
            autoWorlds.RemoveAt(0);
        }
        return false;
    }

    // 입장권이 있으면 다음 단계, 다 깼으면 마지막 단계 반복 (입장권 없는 시련 던전은 다음 단계만)
    static DungeonData GetEnterDungeonData(WorldData _worldData)
    {
        bool useTicket = _worldData.Goods_Id > 0;
        if (useTicket && ItemManager.Instance.GetItemCount(_worldData.Goods_Id) < 1)
            return null;

        SerializableChartData<DungeonData> dungeonDatas = DataManager.Instance.DungeonData;
        int clearStep = UserManager.Instance.UserDungeonData.GetStep(_worldData.Dungeon_Type);
        DungeonData dungeonData = dungeonDatas.GetData(DungeonData.GetId(_worldData.Dungeon_Type, clearStep + 1));
        return dungeonData == null && useTicket ? dungeonDatas.GetData(DungeonData.GetId(_worldData.Dungeon_Type, clearStep)) : dungeonData;
    }

    static List<int> GetSelectedIds()
    {
        string saved = PlayerPrefs.GetString(SelectedKey, string.Empty);
        return string.IsNullOrEmpty(saved) ? new List<int>() : saved.Split(',').Select(int.Parse).ToList();
    }
}
