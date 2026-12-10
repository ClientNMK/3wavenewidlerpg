using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Spine.Unity;

// 소환 결과 카드 : 등급색 빛·보석 글자, 영웅 이상 외곽 빛. 크게 떨어져 박히면 등급 충격 이펙트
public class UIInGameSummonResultCard : MonoBehaviour
{
    const float SlamTime = 0.08f;
    const float SlamScale = 1.8f;
    static readonly string[] GradeTexts = { "D", "C", "B", "A", "S", "SS" };
    // summons_effect 의 등급별 애니메이션 (SS 는 s)
    static readonly string[] GradeAnims = { "d", "c", "b", "a", "s", "s" };

    [SerializeField] RectTransform content = null;
    [SerializeField] CanvasGroup canvasGroup = null;
    [SerializeField] Image haloImage = null;
    [SerializeField] Image glowImage = null;
    [SerializeField] Image gemImage = null;
    [SerializeField] TMP_Text gradeText = null;
    [SerializeField] Image iconImage = null;
    [SerializeField] TMP_Text countText = null;
    [SerializeField] SkeletonGraphic effectSpine = null;

    int grade = 1;

    void Awake()
    {
        effectSpine.AnimationState.Complete += _ => effectSpine.gameObject.SetActive(false);
        effectSpine.gameObject.SetActive(false);
    }

    public void Setup(string _icon, int _grade, Color _color, int _count)
    {
        grade = _grade;
        haloImage.gameObject.SetActive(grade >= 4);
        haloImage.color = _color;
        glowImage.color = new Color(_color.r, _color.g, _color.b, glowImage.color.a);
        gemImage.color = _color;
        gradeText.text = GradeTexts[grade - 1];
        iconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, _icon);
        countText.text = $"x{_count}";
        content.localScale = Vector3.one;
        canvasGroup.alpha = 1f;
    }

    // 크게 → 제자리로 빨려 들어오듯 (가속), 닿으면 이펙트
    public IEnumerator CoSlam()
    {
        for (float time = 0f; time < SlamTime; time += Time.unscaledDeltaTime)
        {
            float rate = time / SlamTime;
            content.localScale = Vector3.one * Mathf.Lerp(SlamScale, 1f, rate * rate);
            canvasGroup.alpha = rate * 2f;
            yield return null;
        }
        content.localScale = Vector3.one;
        canvasGroup.alpha = 1f;
        PlayEffect();
    }

    public void PlayEffect()
    {
        effectSpine.gameObject.SetActive(true);
        effectSpine.AnimationState.ClearTracks();
        effectSpine.Skeleton.SetToSetupPose();
        effectSpine.AnimationState.SetAnimation(0, GradeAnims[grade - 1], false);
    }
}
