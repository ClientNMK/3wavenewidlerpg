using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Spine.Unity;
using TMPro;

// 화면 전환용 전체 로딩. 닫을 때 마지막 0.5초 페이드
public class UISystemLoadingPanel : UIPanel
{
    [SerializeField] Image bgImage = null;
    [SerializeField] SkeletonGraphic spine = null;
    // 색을 스프라이트에 넣은 이미지들 (알파만 바꿈)
    [SerializeField] Image[] lineImages = null;
    [SerializeField] TMP_Text loadingText = null;

    public void CloseLoadingPanel(System.Action _start, float _delayTime, System.Action _complete = null)
    {
        if (gameObject.activeSelf == false)
            ShowPanel();

        SetResourcesAlpha(1.0f);
        _start?.Invoke();

        if (_delayTime > 0)
        {
            StopAllCoroutines();
            StartCoroutine(CoClosePanel(_delayTime, _complete));
        }
        else
        {
            ClosePanel();
            _complete?.Invoke();
        }
    }

    public void SetResourcesAlpha(float _alpha)
    {
        bgImage.color = new Color(0f, 0f, 0f, _alpha);
        spine.color = new Color(1f, 1f, 1f, _alpha);
        foreach (Image lineImage in lineImages)
            lineImage.color = new Color(1f, 1f, 1f, _alpha);
        loadingText.alpha = _alpha;
    }

    // TODO : 장비/외형 연동 시 장착 스킨으로 교체
    public override void ShowPanel()
    {
        spine.Initialize(false);
        MainCharacter.SetDefaultSkin(spine.Skeleton);
        base.ShowPanel();
    }

    IEnumerator CoClosePanel(float _delayTime, System.Action _complete = null)
    {
        float timer = 0f;
        while (timer < _delayTime)
        {
            timer += Time.deltaTime;
            if (_delayTime - timer <= 0.5f)
                SetResourcesAlpha(Mathf.Max(0f, (_delayTime - timer) / 0.5f));

            // 페이드가 끝나기 직전에 완료 처리
            if (_delayTime - timer <= 0.1f)
            {
                _complete?.Invoke();
                _complete = null;
            }
            yield return null;
        }

        SetResourcesAlpha(0f);
        _complete?.Invoke();
        ClosePanel();
    }
}
