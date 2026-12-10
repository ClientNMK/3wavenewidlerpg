using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 길드 (시안 A). 길드가 없으면 이름 검색·추천 길드·만들기, 있으면 정보 / 멤버 / 랭킹 탭.
// 정보 : 문장·이름·레벨·경험치·공지(관리자만 고침), 오늘 할 것(길드 보스, 공성전, 출석, 기부), 길드 상점·채팅
// 멤버 : 주간 기여 순, 관리 메뉴(부길드장 임명/해제·길드장 위임·추방), 가입 신청(관리자), 탈퇴
// 랭킹 : 공성 점수 길드 순위, 내 길드 (탭을 열 때 불러옴)
public class UIInGameGuildPopup : UIPopup
{
    const int InfoTab = 0;
    const int RankTab = 2;

    [SerializeField] Button closeButton = null;
    [Header("Join")]
    [SerializeField] GameObject joinObject = null;
    [SerializeField] TMP_InputField searchInput = null;
    [SerializeField] Button searchButton = null;
    [SerializeField] Button refreshButton = null;
    [SerializeField] UIInGameGuildListItem listOrigin = null;
    [SerializeField] TMP_Text emptyText = null;
    [SerializeField] Button createButton = null;
    [SerializeField] Image createCostIconImage = null;
    [SerializeField] TMP_Text createCostText = null;
    [Header("Guild")]
    [SerializeField] GameObject guildObject = null;
    // 정보, 멤버, 랭킹
    [SerializeField] Button[] tabButtons = null;
    [SerializeField] GameObject[] tabOnObjects = null;
    [SerializeField] GameObject[] panelObjects = null;
    [SerializeField] UIInGameGuildEmblem emblem = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] Image expGaugeImage = null;
    [SerializeField] TMP_Text expText = null;
    [SerializeField] TMP_Text infoText = null;
    [SerializeField] TMP_InputField noticeInput = null;
    [SerializeField] Button bossButton = null;
    [SerializeField] Button siegeButton = null;
    [SerializeField] Button attendButton = null;
    [SerializeField] TMP_Text attendInfoText = null;
    [SerializeField] UIRedDot attendRedDot = null;
    [SerializeField] Button donateButton = null;
    [SerializeField] TMP_Text donateInfoText = null;
    [SerializeField] Button shopButton = null;
    [SerializeField] Button chatButton = null;
    [SerializeField] TMP_Text memberCountText = null;
    [SerializeField] UIInGameGuildMemberItem memberOrigin = null;
    [SerializeField] Button requestButton = null;
    [SerializeField] UIRedDot requestRedDot = null;
    [SerializeField] Button leaveButton = null;
    [SerializeField] UIInGameGuildBossRankItem rankOrigin = null;
    [SerializeField] UIInGameGuildBossRankItem myRankItem = null;
    [SerializeField] TMP_Text rankEmptyText = null;
    [Header("Member menu")]
    // 뒤를 누르면 닫힘
    [SerializeField] Button menuCloseButton = null;
    [SerializeField] RectTransform menuRect = null;
    [SerializeField] Button viceButton = null;
    [SerializeField] TMP_Text viceText = null;
    [SerializeField] Button masterButton = null;
    [SerializeField] Button kickButton = null;

    List<UIInGameGuildListItem> listItems = new();
    List<UIInGameGuildMemberItem> memberItems = new();
    List<UIInGameGuildBossRankItem> rankItems = new();
    // 이번에 신청한 길드
    HashSet<string> appliedGuilds = new();
    int tab = InfoTab;
    GuildMember menuMember = null;

    BackendGuild Guild => BackendManager.Instance.BackendGuild;
    static StringManager Strings => StringManager.Instance;

    public override void Init()
    {
        base.Init();
        closeButton.onClick.AddListener(OnClickBackButton);
        listItems.Add(listOrigin);
        listOrigin.JoinButton.onClick.AddListener(() => Join(listOrigin.Guild));
        memberItems.Add(memberOrigin);
        rankItems.Add(rankOrigin);
        memberOrigin.ManageButton.onClick.AddListener(() => OpenMenu(memberOrigin));
        searchButton.onClick.AddListener(OnClickSearchButton);
        refreshButton.onClick.AddListener(LoadRecommends);
        createButton.onClick.AddListener(() => PopupManager.Instance.ShowPopup<UIInGameGuildCreatePopup>());
        for (int i = 0; i < tabButtons.Length; i++)
        {
            int idx = i;
            tabButtons[i].onClick.AddListener(() =>
            {
                tab = idx;
                RefreshGuild();
                if (idx == RankTab)
                    LoadRanks();
            });
        }
        noticeInput.onEndEdit.AddListener(_notice =>
        {
            if (_notice != Guild.MyGuild.Notice)
                Guild.SetNotice(_notice, () => Toast("Msg_GuildNoticeSaved"));
        });
        bossButton.onClick.AddListener(() => PopupManager.Instance.ShowPopup<UIInGameGuildBossPopup>());
        siegeButton.onClick.AddListener(() => PopupManager.Instance.ShowPopup<UIInGameGuildSiegePopup>());
        attendButton.onClick.AddListener(OnClickAttendButton);
        donateButton.onClick.AddListener(() => PopupManager.Instance.ShowPopup<UIInGameGuildDonatePopup>());
        shopButton.onClick.AddListener(() => PopupManager.Instance.ShowPopup<UIInGameShopPopup>().ShowGuildTab());
        chatButton.onClick.AddListener(() => PopupManager.Instance.ShowPopup<UIInGameChatPopup>());
        requestButton.onClick.AddListener(() => PopupManager.Instance.ShowPopup<UIInGameGuildRequestPopup>());
        leaveButton.onClick.AddListener(OnClickLeaveButton);
        menuCloseButton.onClick.AddListener(CloseMenu);
        viceButton.onClick.AddListener(() =>
        {
            CloseMenu();
            if (menuMember.Position == GuildPosition.ViceMaster)
                Guild.ReleaseViceMaster(menuMember.GamerInDate, null);
            else
                Guild.SetViceMaster(menuMember.GamerInDate, null);
        });
        masterButton.onClick.AddListener(() => Confirm("Msg_GuildMasterConfirm", () => Guild.SetMaster(menuMember.GamerInDate, null)));
        kickButton.onClick.AddListener(() => Confirm("Msg_GuildKickConfirm", () => Guild.Kick(menuMember.GamerInDate, null)));
        Guild.OnChangeGuild += Refresh;
    }

    public override void Setup()
    {
        base.Setup();
        tab = InfoTab;
        CloseMenu();
        RewardData cost = DataManager.Instance.SystemData.Guild_Create_Cost;
        createCostIconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, ItemManager.Instance.GetItemData(cost.DataId).Icon);
        createCostText.text = cost.Count.ToString("N0");
        Refresh();
        Guild.Refresh();
    }

    void Refresh()
    {
        if (!gameObject.activeInHierarchy)
            return;

        joinObject.SetActive(Guild.MyGuild == null);
        guildObject.SetActive(Guild.MyGuild != null);
        if (Guild.MyGuild == null)
            LoadRecommends();
        else
            RefreshGuild();
    }

    // ------------------------------------------------------------------ 가입 전
    void LoadRecommends() => Guild.GetRecommends(ShowList);

    void ShowList(List<GuildInfo> _guilds)
    {
        if (!gameObject.activeInHierarchy)
            return;

        while (listItems.Count < _guilds.Count)
        {
            UIInGameGuildListItem item = Instantiate(listOrigin, listOrigin.transform.parent);
            item.JoinButton.onClick.AddListener(() => Join(item.Guild));
            listItems.Add(item);
        }
        for (int i = 0; i < listItems.Count; i++)
        {
            listItems[i].gameObject.SetActive(i < _guilds.Count);
            if (i < _guilds.Count)
                listItems[i].Setup(_guilds[i], appliedGuilds.Contains(_guilds[i].InDate));
        }
        emptyText.gameObject.SetActive(_guilds.Count == 0);
    }

    void OnClickSearchButton()
    {
        string name = searchInput.text.Trim();
        if (name.Length == 0)
            return;
        Guild.Search(name, _guild =>
        {
            if (_guild == null)
                Toast("Msg_GuildNotFound");
            ShowList(_guild == null ? new() : new() { _guild });
        });
    }

    void Join(GuildInfo _guild)
    {
        if (_guild.MemberCount >= DataManager.Instance.SystemData.Guild_Max_Member)
        {
            Toast("Msg_GuildFull");
            return;
        }
        Guild.Join(_guild, _joined =>
        {
            if (_joined)
            {
                Toast("Msg_GuildJoined");
                return;
            }
            appliedGuilds.Add(_guild.InDate);
            Toast("Msg_GuildApplied");
            ShowList(listItems.FindAll(x => x.gameObject.activeSelf).ConvertAll(x => x.Guild));
        });
    }

    // ------------------------------------------------------------------ 내 길드
    void RefreshGuild()
    {
        for (int i = 0; i < tabOnObjects.Length; i++)
        {
            tabOnObjects[i].SetActive(i == tab);
            panelObjects[i].SetActive(i == tab);
        }

        GuildInfo guild = Guild.MyGuild;
        SystemData systemData = DataManager.Instance.SystemData;
        emblem.Setup(guild.Flag, guild.Symbol, guild.Color);
        nameText.text = $"{guild.Name}  <size=68%><color=#BAA0FF>Lv.{guild.Level}</color></size>";
        double[] exps = systemData.Guild_Level_Exp;
        bool isMax = guild.Level >= exps.Length;
        double from = exps[guild.Level - 1], to = isMax ? from : exps[guild.Level];
        expGaugeImage.fillAmount = isMax ? 1f : (float)((guild.Exp - from) / (to - from));
        expText.text = isMax ? "MAX" : $"{guild.Exp - from:N0} / {to - from:N0}";
        infoText.text = Strings.GetStringText("Msg_GuildInfo", guild.MemberCount, systemData.Guild_Max_Member, guild.MasterNickname, ((BigDouble)guild.Power).ToCurrencyString());
        noticeInput.SetTextWithoutNotify(guild.Notice);
        noticeInput.interactable = Guild.IsManager;
        attendInfoText.text = Strings.GetStringText("Msg_GuildAttendCount", Guild.AttendCount, guild.MemberCount);
        attendRedDot.SetActiveRedDot(!Guild.IsAttended);
        donateInfoText.text = Strings.GetStringText("Msg_GuildDonateLeft", systemData.Guild_Donate_Daily * 2 - Guild.GetDonateCount(BackendGuild.DonateGold) - Guild.GetDonateCount(BackendGuild.DonateJewel));

        List<GuildMember> members = new(Guild.Members);
        members.Sort((a, b) => Weekly(b).CompareTo(Weekly(a)));
        while (memberItems.Count < members.Count)
        {
            UIInGameGuildMemberItem item = Instantiate(memberOrigin, memberOrigin.transform.parent);
            item.ManageButton.onClick.AddListener(() => OpenMenu(item));
            memberItems.Add(item);
        }
        for (int i = 0; i < memberItems.Count; i++)
        {
            memberItems[i].gameObject.SetActive(i < members.Count);
            if (i < members.Count)
                memberItems[i].Setup(members[i], Guild.IsManager);
        }
        memberCountText.text = Strings.GetStringText("Msg_GuildMemberCount", members.Count, systemData.Guild_Max_Member);
        requestButton.gameObject.SetActive(Guild.IsManager);
        if (Guild.IsManager)
            Guild.GetRequests(_requests => requestRedDot.SetActiveRedDot(_requests.Count > 0));
    }

    void LoadRanks() => Guild.GetSiegeRanks((_entries, _mine) =>
    {
        if (!gameObject.activeInHierarchy)
            return;

        while (rankItems.Count < _entries.Count)
            rankItems.Add(Instantiate(rankOrigin, rankOrigin.transform.parent));
        double top = _entries.Count > 0 ? _entries[0].Score : 0;
        for (int i = 0; i < rankItems.Count; i++)
        {
            rankItems[i].gameObject.SetActive(i < _entries.Count);
            if (i < _entries.Count)
                rankItems[i].Setup(_entries[i].Rank, _entries[i].Name, _entries[i].Score, top, _entries[i].InDate == Guild.MyGuild.InDate);
        }
        rankEmptyText.gameObject.SetActive(_entries.Count == 0);
        myRankItem.gameObject.SetActive(_mine != null);
        if (_mine != null)
            myRankItem.Setup(_mine.Rank, _mine.Name, _mine.Score, top, true);
    });

    double Weekly(GuildMember _member) => _member.Data == null ? 0 : Guild.WeeklyExp(_member.Data);

    void OnClickAttendButton()
    {
        if (Guild.IsAttended)
        {
            Toast("Msg_GuildAttended");
            return;
        }
        Guild.Attend(_rewards => PopupManager.Instance.ShowPopup<UIInGameRewardPopup>().ShowResult(_rewards));
    }

    void OnClickLeaveButton() => Confirm("Msg_GuildLeaveConfirm", () => Guild.Leave(() => Toast("Msg_GuildLeft")));

    // 관리 : 길드장은 임명·위임·추방, 부길드장은 길드원 추방만
    void OpenMenu(UIInGameGuildMemberItem _item)
    {
        menuMember = _item.Member;
        bool isMaster = Guild.MyPosition == GuildPosition.Master;
        if (!isMaster && menuMember.Position != GuildPosition.Member)
        {
            Toast("Msg_GuildNoAuthority");
            return;
        }
        viceButton.gameObject.SetActive(isMaster);
        masterButton.gameObject.SetActive(isMaster);
        viceText.text = Strings.GetStringText(menuMember.Position == GuildPosition.ViceMaster ? "Name_GuildViceRelease" : "Name_GuildViceSet");
        menuCloseButton.gameObject.SetActive(true);
        menuRect.position = _item.ManageButton.transform.position;
    }

    void CloseMenu() => menuCloseButton.gameObject.SetActive(false);

    void Confirm(string _key, System.Action _onConfirm)
    {
        CloseMenu();
        PopupManager.Instance.ShowPopup<UIConfirmPopup>().Setup(Strings.GetStringText("Name_Guild"), Strings.GetStringText(_key, menuMember?.Nickname))
            .SetCancel(Strings.GetStringText("Name_Cancel")).SetConfirm(Strings.GetStringText("Name_Confirm"), _onConfirm);
    }

    static void Toast(string _key) => GameManager.Instance.UISystemScene.ShowToastMessagePanel(Strings.GetStringText(_key));

    void OnDestroy()
    {
        if (!BackendManager.IsDestroyed)
            Guild.OnChangeGuild -= Refresh;
    }
}
