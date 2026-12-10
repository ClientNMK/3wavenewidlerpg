using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 길드 만들기 : 이름(2~12자), 깃발·상징·색 고르기(깃발 미리보기), 가입 방식(자유/승인), 비용(Guild_Create_Cost 재화)
public class UIInGameGuildCreatePopup : UIPopup
{
    const int NameMin = 2;
    const int NameMax = 12;

    [SerializeField] Button closeButton = null;
    [SerializeField] TMP_InputField nameInput = null;
    [SerializeField] UIInGameGuildEmblem preview = null;
    [SerializeField] Button[] flagButtons = null;
    [SerializeField] GameObject[] flagOnObjects = null;
    [SerializeField] Button[] symbolButtons = null;
    [SerializeField] GameObject[] symbolOnObjects = null;
    [SerializeField] Button[] colorButtons = null;
    [SerializeField] GameObject[] colorOnObjects = null;
    // 자유 가입, 승인 가입
    [SerializeField] Button[] joinTypeButtons = null;
    [SerializeField] GameObject[] joinTypeOnObjects = null;
    [SerializeField] Button createButton = null;
    [SerializeField] Image costIconImage = null;
    [SerializeField] TMP_Text costText = null;

    int flag = 0;
    int symbol = 0;
    int color = 0;
    bool isAutoJoin = true;
    bool isCreating = false;

    public override void Init()
    {
        base.Init();
        closeButton.onClick.AddListener(OnClickBackButton);
        for (int i = 0; i < flagButtons.Length; i++)
        {
            int idx = i;
            flagButtons[i].onClick.AddListener(() => { flag = idx; Refresh(); });
        }
        for (int i = 0; i < symbolButtons.Length; i++)
        {
            int idx = i;
            symbolButtons[i].onClick.AddListener(() => { symbol = idx; Refresh(); });
        }
        for (int i = 0; i < colorButtons.Length; i++)
        {
            int idx = i;
            colorButtons[i].onClick.AddListener(() => { color = idx; Refresh(); });
        }
        for (int i = 0; i < joinTypeButtons.Length; i++)
        {
            bool auto = i == 0;
            joinTypeButtons[i].onClick.AddListener(() => { isAutoJoin = auto; Refresh(); });
        }
        createButton.onClick.AddListener(OnClickCreateButton);
    }

    public override void Setup()
    {
        base.Setup();
        nameInput.text = string.Empty;
        RewardData cost = DataManager.Instance.SystemData.Guild_Create_Cost;
        costIconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, ItemManager.Instance.GetItemData(cost.DataId).Icon);
        costText.text = cost.Count.ToString("N0");
        Refresh();
    }

    void Refresh()
    {
        preview.Setup(flag, symbol, color);
        for (int i = 0; i < flagOnObjects.Length; i++)
            flagOnObjects[i].SetActive(i == flag);
        for (int i = 0; i < symbolOnObjects.Length; i++)
            symbolOnObjects[i].SetActive(i == symbol);
        for (int i = 0; i < colorOnObjects.Length; i++)
            colorOnObjects[i].SetActive(i == color);
        joinTypeOnObjects[0].SetActive(isAutoJoin);
        joinTypeOnObjects[1].SetActive(!isAutoJoin);
    }

    void OnClickCreateButton()
    {
        string name = nameInput.text.Trim();
        RewardData cost = DataManager.Instance.SystemData.Guild_Create_Cost;
        string errorKey = isCreating ? null : name.Length < NameMin || name.Length > NameMax ? "Msg_GuildNameLength"
            : ItemManager.Instance.GetItemCount(cost.DataId) < cost.Count ? "Msg_NotEnoughCost" : null;
        if (isCreating)
            return;
        if (errorKey != null)
        {
            Toast(errorKey);
            return;
        }

        isCreating = true;
        BackendManager.Instance.BackendGuild.Create(name, flag, symbol, color, isAutoJoin, _error =>
        {
            isCreating = false;
            if (_error != null)
            {
                Toast(_error == "DuplicatedParameterException" ? "Msg_GuildNameDuplicate" : "Msg_GuildCreateFail");
                return;
            }
            Toast("Msg_GuildCreated");
            PopupManager.Instance.ClosePopup(this);
        });
    }

    static void Toast(string _key) => GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText(_key));
}
