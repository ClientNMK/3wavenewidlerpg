using System.Collections.Generic;
using UnityEngine;

// 칭호 탭 : 전직 단계별 칭호 (JobChart TextCode_Title). JobTier 이하는 보유, 장착하면 UserProfileData.TitleTier
public class UIInGameUserInfoPopup_TitlePanel : UIPanel
{
    [SerializeField] UIInGameTitleItem itemOrigin = null;

    List<UIInGameTitleItem> items = new();

    public override void Init()
    {
        base.Init();
        for (int tier = 0; DataManager.Instance.JobData.GetData(tier) != null; tier++)
        {
            UIInGameTitleItem item = items.Count == 0 ? itemOrigin : Instantiate(itemOrigin, itemOrigin.transform.parent);
            item.Setup(DataManager.Instance.JobData.GetData(tier));
            item.EquipButton.onClick.AddListener(() => OnClickEquipButton(item.Tier));
            items.Add(item);
        }
    }

    public override void Setup()
    {
        base.Setup();
        Refresh();
    }

    void Refresh()
    {
        foreach (UIInGameTitleItem item in items)
            item.Refresh();
    }

    void OnClickEquipButton(int _tier)
    {
        UserProfileData profileData = UserManager.Instance.UserProfileData;
        if (_tier > profileData.JobTier)
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_NotOwnedTitle"));
            return;
        }

        profileData.TitleTier = _tier;
        UserManager.Instance.AddSaveUserData(profileData);
        Refresh();
    }
}
