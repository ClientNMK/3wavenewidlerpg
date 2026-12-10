using UnityEngine;

// 씬과 무관하게 항상 최상단에 표시 (GameManager 하위, 씬 전환 시 유지)
public class UISystemScene : UIScene
{
    [SerializeField] UISystemLoadingPanel loadingPanel = null;
    [SerializeField] UISystemSmallLoadingPanel smallLoadingPanel = null;
    [SerializeField] UIToastMessagePanel toastPanel = null;
    [SerializeField] UICombatPowerMessagePanel combatPowerPanel = null;
    [SerializeField] UITopNoticeMessagePanel topNoticePanel = null;

    void Awake()
    {
        loadingPanel.gameObject.SetActive(false);
        smallLoadingPanel.gameObject.SetActive(false);
        toastPanel.gameObject.SetActive(false);
        combatPowerPanel.gameObject.SetActive(false);
        topNoticePanel.gameObject.SetActive(false);
    }

    public bool IsShowLoadingPanel => loadingPanel.gameObject.activeSelf;

    public void ShowLoadingPanel()
    {
        GameManager.Instance.InputManager.bCantClose = true;
        loadingPanel.ShowPanel();
        // 이전 CloseLoadingPanel 에서 알파가 0으로 남아 있으므로 복구
        loadingPanel.SetResourcesAlpha(1f);
    }
    public void CloseLoadingPanel(float _delayTime, System.Action _start = null, System.Action _complete = null)
    {
        loadingPanel.CloseLoadingPanel(_start, _delayTime, () =>
        {
            _complete?.Invoke();
            GameManager.Instance.InputManager.bCantClose = false;
        });
    }

    // 서버 요청 대기 등 짧은 대기
    public void ShowSmallLoadingPanel()
    {
        GameManager.Instance.InputManager.bCantClose = true;
        smallLoadingPanel.ShowPanel();
    }
    public void CloseSmallLoadingPanel()
    {
        GameManager.Instance.InputManager.bCantClose = false;
        smallLoadingPanel.ClosePanel();
    }

    // _isLock : 잠긴 콘텐츠 안내 (자물쇠 아이콘)
    public void ShowToastMessagePanel(string _message, bool _isLock = false)
    {
        toastPanel.ShowPanel();
        toastPanel.ShowMessage(_message, _isLock);
    }
    public void CloseToastMessagePanel()
    {
        toastPanel.ClosePanel();
    }

    // 상단 알림 : 제목 + 안내 (안내는 생략 가능)
    public void ShowTopNoticeMessagePanel(string _title, string _desc = null)
    {
        topNoticePanel.ShowPanel();
        topNoticePanel.ShowMessage(_title, _desc);
    }

    public void ShowCombatPowerMsgPanel(BigDouble _combatPower, BigDouble _changedValue)
    {
        if (_changedValue == BigDouble.Zero)
            return;

        combatPowerPanel.ShowPanel();
        combatPowerPanel.ShowMessage(_combatPower, _changedValue);
    }
    public void CloseCombatPowerMsgPanel()
    {
        combatPowerPanel.ClosePanel();
    }
}
