using UnityEngine;

// 하단 메인 메뉴 (성장, 장비, 소환, 가운데 대장간, 편성, 컨텐츠, 상점). 메뉴 팝업이 열려 있는 동안 그 버튼을 표시
public class UIInGameMainMenuButtonPanel : UIPanel
{
    [SerializeField] UIInGameMainMenuButton[] mainMenuButtons = null;

    public override void Init()
    {
        base.Init();
        foreach (UIInGameMainMenuButton menuButton in mainMenuButtons)
            menuButton.Button.onClick.AddListener(() => OnClickMenuButton(menuButton.MenuId));
    }

    public override void Setup()
    {
        base.Setup();
        foreach (UIInGameMainMenuButton menuButton in mainMenuButtons)
            menuButton.Setup();
    }

    public void OnClickMenuButton(MenuId _menuId)
    {
        switch (_menuId)
        {
            case MenuId.Character:
                TogglePopup<UIInGameGrowthPopup>(_menuId);
                break;
            case MenuId.Equipment:
                TogglePopup<UIInGameEquipmentPopup>(_menuId);
                break;
            case MenuId.Summon:
                TogglePopup<UIInGameSummonPopup>(_menuId);
                break;
            case MenuId.Skill:
                TogglePopup<UIInGameFormationPopup>(_menuId);
                break;
            case MenuId.Contents:
                TogglePopup<UIInGameContentsPopup>(_menuId);
                break;
            case MenuId.Shop:
                TogglePopup<UIInGameShopPopup>(_menuId);
                break;
            case MenuId.Craft:
                TogglePopup<UIInGameCraftPopup>(_menuId);
                break;
            // TODO : 나머지 메뉴 팝업 연동
        }
    }

    // 열려 있는 팝업을 모두 닫고, 다른 메뉴면 그 팝업을 엶 (같은 메뉴를 다시 누르면 닫기만)
    void TogglePopup<T>(MenuId _menuId) where T : UIPopup
    {
        bool isOpened = PopupManager.Instance.GetOpenedPopup<T>() != null;
        PopupManager.Instance.CloseAllPopup();
        if (isOpened)
            return;

        PopupManager.Instance.ShowPopup<T>().OnCloseOnce += () => SetOpenedMenu(default);
        SetOpenedMenu(_menuId);
    }

    // default : 열린 메뉴 없음
    void SetOpenedMenu(MenuId _menuId)
    {
        foreach (UIInGameMainMenuButton menuButton in mainMenuButtons)
            menuButton.SetOpened(menuButton.MenuId == _menuId);
    }
}
