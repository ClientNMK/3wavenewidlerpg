using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// 누르면 1번, 꾹 누르고 있으면 반복 (오래 누를수록 한 번에 여러 번, 반복마다 UIButtonScale.Punch). 콜백이 false(못 함)거나 버튼이 비활성화되거나 스크롤로 드래그하면 멈춤
[RequireComponent(typeof(Button))]
public class UIButtonCtrl : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] float downDelayTime = 0.5f;
    [SerializeField] float callbackTime = 0.05f;

    // 못 했으면 false
    public Func<bool> OnPointerDownCallback = null;

    Button button = null;
    UIButtonScale buttonScale = null;
    PointerEventData pointerData = null;
    float downTime = 0f;
    int callbackCount = 0;

    void Awake()
    {
        button = GetComponent<Button>();
        buttonScale = GetComponent<UIButtonScale>();
    }

    void OnDisable() => pointerData = null;

    public void OnPointerDown(PointerEventData _eventData)
    {
        if (!button.interactable || !OnPointerDownCallback())
            return;

        pointerData = _eventData;
        downTime = 0f;
        callbackCount = 0;
    }

    public void OnPointerUp(PointerEventData _eventData) => pointerData = null;

    void Update()
    {
        if (pointerData == null)
            return;

        if (!button.interactable || pointerData.dragging)
        {
            pointerData = null;
            return;
        }

        downTime += Time.unscaledDeltaTime;
        if (downTime < downDelayTime + callbackTime)
            return;

        downTime = downDelayTime;
        // 20번마다 1번씩 더 (최대 100)
        int count = 1 + Mathf.Min(++callbackCount / 20, 100);
        for (int i = 0; i < count; i++)
        {
            if (!OnPointerDownCallback())
            {
                pointerData = null;
                break;
            }
        }
        buttonScale.Punch();
    }
}
