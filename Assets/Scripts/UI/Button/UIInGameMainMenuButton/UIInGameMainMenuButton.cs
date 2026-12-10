using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum MenuId
{
    Character = 1,
    Equipment,
    Summon,
    Mission,
    Contents,
    Shop,
    Skill,
    Craft,
}

// 하단 메인 메뉴 버튼 1개. 메뉴별 레드닷 조건은 하위 클래스에서 처리. 그 메뉴 팝업이 열려 있으면 표시
public class UIInGameMainMenuButton : MonoBehaviour
{
    [SerializeField] protected Button button = null;
    public Button Button => button;
    [SerializeField] protected UIRedDot redDot = null;
    [SerializeField] protected UIContentLockPanel contentLockPanel = null;
    [SerializeField] protected MenuId menuId = MenuId.Character;
    public MenuId MenuId => menuId;
    // 아이콘은 아래 기준(pivot y 0)이라 커지면 위로 솟음
    [SerializeField] RectTransform iconTransform = null;
    [SerializeField] TMP_Text nameText = null;
    // 후광·밑줄·마름모
    [SerializeField] GameObject openedObject = null;

    const float OpenedIconScale = 1.25f;
    static readonly Color OpenedNameColor = new(1f, 0.85f, 0.45f);
    Color nameColor;

    void Awake()
    {
        nameColor = nameText.color;
    }

    virtual public void Setup()
    {
        contentLockPanel.Setup();
        redDot.SetActiveRedDot(false);
    }

    virtual public void SetOpened(bool _opened)
    {
        openedObject.SetActive(_opened);
        iconTransform.localScale = Vector3.one * (_opened ? OpenedIconScale : 1f);
        nameText.color = _opened ? OpenedNameColor : nameColor;
    }
}
