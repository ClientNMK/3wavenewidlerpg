using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

// 절전 모드 : 월드(카메라 컬링)·메인 UI·소리를 끄고 전투는 그대로. 시계·배터리·절전 시간·스테이지·처치 수, 절전 중 얻은 아이템 목록(처음 얻는 아이템마다 줄 추가).
// 달 버튼을 길게 눌러 해제(뒤로 가기로는 안 닫힘), 화면 끄기는 끄기 버튼만 남김
public class UIInGameSleepModePopup : UIPopup
{
    // 절전 중 열리는 팝업(보스 보상 등)보다 위
    const int SortingOrder = 1000;
    const float HoldTime = 1f;

    [SerializeField] TMP_Text clockText = null;
    [SerializeField] TMP_Text dateText = null;
    [SerializeField] TMP_Text batteryText = null;
    [SerializeField] TMP_Text sleepTimeText = null;
    [SerializeField] TMP_Text stageText = null;
    [SerializeField] TMP_Text killCountText = null;
    [SerializeField] UIInGameSleepModeItem itemOrigin = null;
    [SerializeField] EventTrigger holdButton = null;
    [SerializeField] Image holdGaugeImage = null;
    [SerializeField] GameObject contentPanel = null;
    [SerializeField] Button hideButton = null;
    [SerializeField] GameObject hideOnObject = null;

    Dictionary<int, UIInGameSleepModeItem> items = new();
    float startTime = 0f;
    int startStage = 0;
    int killCount = 0;
    int cullingMask = 0;
    float holdTime = 0f;
    bool isHold = false;

    public override void Init()
    {
        base.Init();
        AddHoldEvent(EventTriggerType.PointerDown, true);
        AddHoldEvent(EventTriggerType.PointerUp, false);
        AddHoldEvent(EventTriggerType.PointerExit, false);
        hideButton.onClick.AddListener(() =>
        {
            bool hide = contentPanel.activeSelf;
            contentPanel.SetActive(!hide);
            hideOnObject.SetActive(hide);
        });
        ItemManager.Instance.OnAddItem += HandleAddItem;
        InGameCharacterManager.Instance.OnDeadEnter += HandleDeadEnter;
    }

    public override void Setup()
    {
        base.Setup();
        startTime = Time.realtimeSinceStartup;
        startStage = UserManager.Instance.UserProfileData.CurStage;
        killCount = 0;
        foreach (UIInGameSleepModeItem item in items.Values)
        {
            if (item != itemOrigin)
                Destroy(item.gameObject);
        }
        items.Clear();
        itemOrigin.gameObject.SetActive(false);
        holdTime = 0f;
        isHold = false;
        contentPanel.SetActive(true);
        hideOnObject.SetActive(false);
        SetActiveRender(false);
        InvokeRepeating(nameof(Refresh), 0f, 1f);
    }

    public override void ShowPopup()
    {
        base.ShowPopup();
        GetComponent<Canvas>().sortingOrder = SortingOrder;
    }

    public override void ClosePopup()
    {
        CancelInvoke(nameof(Refresh));
        SetActiveRender(true);
        base.ClosePopup();
    }

    public override void OnClickBackButton() { }

    void AddHoldEvent(EventTriggerType _type, bool _isHold)
    {
        EventTrigger.Entry entry = new() { eventID = _type };
        entry.callback.AddListener(_ => isHold = _isHold);
        holdButton.triggers.Add(entry);
    }

    // HoldTime 동안 누르고 있으면 해제. 손을 떼면 고리가 빠르게 줄어듦
    void Update()
    {
        holdTime = Mathf.Clamp(holdTime + (isHold ? 1f : -4f) * Time.unscaledDeltaTime, 0f, HoldTime);
        holdGaugeImage.fillAmount = holdTime / HoldTime;
        if (holdTime >= HoldTime)
            PopupManager.Instance.ClosePopup(this);
    }

    // 월드·메인 UI 렌더링과 소리. 전투·UI 코루틴은 그대로 돎
    void SetActiveRender(bool _active)
    {
        Camera mainCamera = Camera.main;
        if (!_active)
            cullingMask = mainCamera.cullingMask;
        mainCamera.cullingMask = _active ? cullingMask : 0;
        InGameManager.Instance.UIInGameScene.GetComponentInParent<Canvas>().enabled = _active;
        AudioListener.pause = !_active;
    }

    void Refresh()
    {
        StringManager stringManager = StringManager.Instance;
        DateTime now = DateTime.Now;
        int time = (int)(Time.realtimeSinceStartup - startTime);
        StageData stageData = InGameMapManager.Instance.StageData;
        int progress = UserManager.Instance.UserProfileData.CurStage - startStage;

        clockText.text = now.ToString("HH:mm");
        dateText.text = stringManager.GetStringText("Msg_SleepDate", now.Month, now.Day);
        batteryText.text = $"{Mathf.RoundToInt(SystemInfo.batteryLevel * 100)}%";
        sleepTimeText.text = stringManager.GetStringText("Msg_SleepTime", $"{time / 3600:00}:{time / 60 % 60:00}:{time % 60:00}");
        stageText.text = $"{stringManager.GetStringText(DataManager.Instance.WorldData.GetData(stageData.World_Id).TextCode_Name)}  {stageData.World_Id}-{stageData.Stage_Number}"
            + (progress > 0 ? $"  (+{progress})" : "");
        killCountText.text = stringManager.GetStringText("Msg_KillCount", killCount.ToString("N0"));
    }

    void HandleAddItem(ItemData _itemData, double _addValue)
    {
        if (!gameObject.activeSelf)
            return;

        if (!items.TryGetValue(_itemData.Data_Id, out UIInGameSleepModeItem item))
        {
            item = items.Count == 0 ? itemOrigin : Instantiate(itemOrigin, itemOrigin.transform.parent);
            item.Setup(_itemData);
            items.Add(_itemData.Data_Id, item);
        }
        item.AddCount(_addValue);
    }

    void HandleDeadEnter(CharacterBase _character)
    {
        if (gameObject.activeSelf && _character is MonsterBase)
            killCount++;
    }

    void OnDestroy()
    {
        // 절전 중 씬이 바뀌면(오류로 타이틀 등) 소리가 멈춘 채 남지 않게
        AudioListener.pause = false;
        if (!ItemManager.IsDestroyed)
            ItemManager.Instance.OnAddItem -= HandleAddItem;
        InGameCharacterManager.Instance.OnDeadEnter -= HandleDeadEnter;
    }
}
