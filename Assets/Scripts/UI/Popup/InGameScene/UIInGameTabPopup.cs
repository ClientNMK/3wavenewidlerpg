using UnityEngine;
using UnityEngine.UI;

// 탭 팝업 : 탭 버튼마다 패널 1개. 하단 메뉴 위에 열리고 전투는 계속 진행
public class UIInGameTabPopup : UIPopup
{
    [SerializeField] Button closeButton = null;
    [SerializeField] Button[] tabButtons = null;
    // 탭별 켜짐 표시 (금색 글자, 밑줄)
    [SerializeField] GameObject[] tabOnObjects = null;
    [SerializeField] UIPanel[] panels = null;

    int tabIdx = 0;

    public override void Init()
    {
        base.Init();
        closeButton.onClick.AddListener(OnClickBackButton);
        for (int i = 0; i < tabButtons.Length; i++)
        {
            int idx = i;
            tabButtons[i].onClick.AddListener(() =>
            {
                tabIdx = idx;
                Setup();
            });
        }
    }

    public override void Setup()
    {
        base.Setup();
        for (int i = 0; i < panels.Length; i++)
        {
            tabOnObjects[i].SetActive(i == tabIdx);
            if (i == tabIdx)
                panels[i].ShowPanel();
            else
                panels[i].ClosePanel();
        }
    }
}
