using UnityEngine;
using UnityEngine.UI;

// 우측 상단 펼침 메뉴 버튼 1개. 버튼별 레드닷 조건은 하위 클래스에서 처리
public class UIInGameExpandMenuButton : MonoBehaviour
{
    [SerializeField] protected Button button = null;
    public Button Button => button;
    [SerializeField] protected UIRedDot redDot = null;
    [SerializeField] protected UIContentLockPanel contentLockPanel = null;

    virtual public void Setup()
    {
        contentLockPanel.Setup();
        redDot.SetActiveRedDot(false);
    }
}
