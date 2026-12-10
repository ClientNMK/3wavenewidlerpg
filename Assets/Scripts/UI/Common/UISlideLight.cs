using System;
using UnityEngine;

// 켜진 표시(탭·하단 메뉴의 OnObject)를 따라 빛이 미끄러져 감 (조이스틱 빛처럼). 켜진 게 없으면 숨김
public class UISlideLight : MonoBehaviour
{
    // 켜진 것의 부모(탭·메뉴 버튼) x 로 감
    [SerializeField] GameObject[] onObjects = null;
    [SerializeField] CanvasGroup canvasGroup = null;

    const float SlideDuration = 0.36f;
    int onIdx = -1;
    float fromX = 0f;
    float toX = 0f;
    float time = 0f;

    // 열릴 때는 미끄러지지 않고 바로 그 자리
    void OnEnable()
    {
        onIdx = -1;
        canvasGroup.alpha = 0f;
    }

    void LateUpdate()
    {
        int idx = Array.FindIndex(onObjects, x => x.activeSelf);
        if (idx != onIdx)
        {
            canvasGroup.alpha = idx < 0 ? 0f : 1f;
            if (idx >= 0)
            {
                toX = onObjects[idx].transform.parent.position.x;
                fromX = onIdx < 0 ? toX : transform.position.x;
                time = 0f;
            }
            onIdx = idx;
        }
        if (onIdx < 0)
            return;

        time += Time.unscaledDeltaTime;
        float t = Mathf.Min(time / SlideDuration, 1f);
        Vector3 position = transform.position;
        position.x = Mathf.Lerp(fromX, toX, 1f - Mathf.Pow(1f - t, 3f));
        transform.position = position;
    }
}
