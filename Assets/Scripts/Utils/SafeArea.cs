using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class SafeArea : MonoBehaviour
{
    RectTransform _rectTransform;
    Rect _safeArea;

    Vector2 _minAnchor;
    Vector2 _maxAnchor;

    [SerializeField] bool bMatchWidth = true;
    [SerializeField] bool bMatchHeight = true;
    void Start()
    {
        _rectTransform = GetComponent<RectTransform>();
        _safeArea = Screen.safeArea;
        _minAnchor = _safeArea.position;
        _maxAnchor = _minAnchor + _safeArea.size;
        _minAnchor.x = bMatchWidth == true ? _minAnchor.x / Screen.width : _rectTransform.anchorMin.x;
        _minAnchor.y = bMatchHeight == true ? _minAnchor.y / Screen.height : _rectTransform.anchorMin.y;
        _maxAnchor.x = bMatchWidth == true ? _maxAnchor.x / Screen.width : _rectTransform.anchorMax.x;
        _maxAnchor.y = bMatchHeight == true ? _maxAnchor.y / Screen.height : _rectTransform.anchorMax.y;

        _rectTransform.anchorMin = _minAnchor;
        _rectTransform.anchorMax = _maxAnchor;
    }
    //RectTransform _rt;
    //Rect _lastApplied;

    //[SerializeField] bool useLeft = false;
    //[SerializeField] bool useRight = false;
    //[SerializeField] bool useTop = true;
    //[SerializeField] bool ignoreBottom = false;   // ✅ 하단 인셋 무시(기본값)

    //void Awake()
    //{
    //    _rt = GetComponent<RectTransform>();
    //    Apply();
    //}

    //void Update()
    //{
    //    if (_lastApplied != Screen.safeArea) Apply();
    //}

    //void Apply()
    //{
    //    var sa = Screen.safeArea;

    //    // ── 하단 인셋 무시: bottom을 0으로 펴고, top 인셋만 유지
    //    if (ignoreBottom)
    //    {
    //        float topInset = Screen.height - (sa.y + sa.height);
    //        sa.y = 0f;
    //        sa.height = Screen.height - topInset; // 결과적으로 bottom=0, top만 인셋 유지
    //    }

    //    // 좌/우/상 선택 적용 (선택적으로 끌 수 있도록)
    //    if (!useLeft) sa.x = 0f;
    //    if (!useRight) sa.width = Screen.width - sa.x;   // 오른쪽 인셋 제거
    //    if (!useTop) sa.height = sa.y + sa.height;     // 위 인셋 제거(=전체 높이)

    //    // 앵커 계산
    //    Vector2 min = sa.position;
    //    Vector2 max = sa.position + sa.size;
    //    min.x /= Screen.width;
    //    min.y /= Screen.height;
    //    max.x /= Screen.width;
    //    max.y /= Screen.height;

    //    _rt.anchorMin = min;
    //    _rt.anchorMax = max;

    //    _lastApplied = Screen.safeArea;
    //}
}
