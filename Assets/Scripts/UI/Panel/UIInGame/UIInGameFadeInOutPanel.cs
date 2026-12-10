using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.UI;

// 장면 전환 먹 번짐 (UIInkFade 셰이더) : 가장자리부터 덮고 가운데부터 걷힘. UI(SafeArea) 아래라 게임 화면만 가림
public class UIInGameFadeInOutPanel : MonoBehaviour
{
    static readonly int ProgressId = Shader.PropertyToID("_Progress");
    static readonly int RevealId = Shader.PropertyToID("_Reveal");
    static readonly int RimColorId = Shader.PropertyToID("_RimColor");

    [SerializeField] Image fadeInOutImage = null;
    //[SerializeField] SkeletonGraphic spine = null;

    // 경계 빛 : 보스 도전 / 그 외
    [SerializeField] Color bossRimColor = new Color(0.84f, 0.2f, 0.16f);
    [SerializeField] Color rimColor = new Color(0.59f, 0.35f, 1f);

    Material material = null;

    // 화면이 조금이라도 가려져 있으면 true
    public bool IsPlaying => fadeInOutImage.enabled;

    private void Awake()
    {
        // 머티리얼 에셋이 바뀌지 않게 복사본에 값 설정
        material = Instantiate(fadeInOutImage.material);
        fadeInOutImage.material = material;
        fadeInOutImage.enabled = false;

        //spine.AnimationState.Event += this.HandleSpineAnimEvent;
        //spine.AnimationState.Complete += this.HandleSpineAnimComplete;
    }

    //public void StartFade(Action complete = null, Action complete2 = null)
    //{
    //    IsProgress = true;
    //    startAction = null;
    //    startAction = complete;
    //    endAction = null;
    //    endAction = complete2;
    //    spine.gameObject.SetActive(true);
    //    spine.AnimationState.ClearTracks();
    //    spine.Skeleton.SetToSetupPose();
    //    spine.AnimationState.SetAnimation(0, "animation", false).TrackTime = 0f;
    //    spine.AnimationState.TimeScale = 1f;
    //}
    [ContextMenu("FadeIn")]
    public void FadeIn(float duration, float delayTime, Action complete = null)
    {
        StopAllCoroutines();
        StartCoroutine(CoFadeIn(duration, delayTime, complete));
    }

    // isBoss : 경계 빛을 붉게 (걷힐 때도 같은 색)
    [ContextMenu("FadeOut")]
    public void FadeOut(float duration, float delayTime, Action complete = null, Action complete2 = null, bool isBoss = false)
    {
        StopAllCoroutines();
        material.SetColor(RimColorId, isBoss ? bossRimColor : rimColor);
        StartCoroutine(CoFadeOut(duration, delayTime, complete, complete2));
    }

    public void StopFadeInOut()
    {
        StopAllCoroutines();
        fadeInOutImage.enabled = false;
    }
    //void HandleSpineAnimEvent(TrackEntry trackEntry, Spine.Event e)
    //{
    //    if (e.Data.Name.Equals("event") && trackEntry.Animation.Name.Equals("animation"))
    //    {
    //        startAction?.Invoke();
    //        startAction = null;
    //        //SoundManager.Instance.PlaySFX(SFXPlayType.InGame, SFXType.Skill_Reaper);
    //    }
    //}
    //void HandleSpineAnimComplete(TrackEntry trackEntry)
    //{
    //    if (trackEntry.Animation.Name.Equals("animation"))
    //    {
    //        endAction?.Invoke();
    //        endAction = null;
    //        IsProgress = false;
    //    }
    //}
    // 가운데부터 걷힘
    IEnumerator CoFadeIn(float duration, float delayTime, Action complete = null)
    {
        fadeInOutImage.enabled = true;
        material.SetFloat(RevealId, 1f);
        for (float time = 0f; time < duration; time += Time.deltaTime)
        {
            float t = time / duration;
            material.SetFloat(ProgressId, t * t * (3f - 2f * t));
            yield return null;
        }
        fadeInOutImage.enabled = false;

        yield return new WaitForSeconds(delayTime);
        complete?.Invoke();
    }

    // 가장자리부터 덮음
    IEnumerator CoFadeOut(float duration, float delayTime, Action complete = null, Action complete2 = null)
    {
        fadeInOutImage.enabled = true;
        material.SetFloat(RevealId, 0f);
        for (float time = 0f; time < duration; time += Time.deltaTime)
        {
            float t = time / duration;
            material.SetFloat(ProgressId, t * t);
            yield return null;
        }
        material.SetFloat(ProgressId, 1f);
        complete?.Invoke();

        yield return new WaitForSeconds(delayTime);
        complete2?.Invoke();
    }
}
