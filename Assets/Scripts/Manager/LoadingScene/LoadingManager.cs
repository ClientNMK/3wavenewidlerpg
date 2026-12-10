using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using Spine.Unity;

public class LoadingManager : MonoBehaviour
{
    // 최소 로딩 연출 시간
    const float MinLoadingTime = 2f;

    [SerializeField] SkeletonGraphic characterSpine = null;
    // 전직 단계(JobTier) 순서의 외형
    [SerializeField] SkeletonDataAsset[] jobSkeletonDatas = null;
    [SerializeField] UICharacterAura aura = null;
    [SerializeField] Image gaugeImage = null;
    [SerializeField] TMP_Text percentText = null;
    // 게이지 끝을 따라가는 불씨 (타이틀과 같음, 앵커 x = 채운 비율)
    [SerializeField] RectTransform gaugeHead = null;

    static string nextScene;
    static Action onComplete = null;

    public static void LoadScene(string _sceneName, Action _onComplete = null)
    {
        nextScene = _sceneName;
        onComplete = _onComplete;
        SceneManager.LoadScene("LoadingScene");
    }

    IEnumerator Start()
    {
        // TODO : 장비/외형 연동 시 장착 스킨으로 교체
        characterSpine.skeletonDataAsset = jobSkeletonDatas[UserManager.Instance.UserProfileData.JobTier];
        characterSpine.Initialize(true);
        MainCharacter.SetDefaultSkin(characterSpine.Skeleton);
        aura.Setup(UserManager.Instance.UserProfileData.JobTier);

        PopupManager.Instance.ReleaseAllPopup();
        ObjectPoolManager.Instance.Release();

        AsyncOperation op = SceneManager.LoadSceneAsync(nextScene);
        op.allowSceneActivation = false;

        float timer = 0f;
        // 게이지 : 씬 로딩(0.9 에서 멈춤)과 최소 연출 시간 중 느린 쪽
        while (op.progress < 0.9f || timer < MinLoadingTime)
        {
            timer += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(Mathf.Min(op.progress / 0.9f, timer / MinLoadingTime));
            gaugeImage.fillAmount = progress;
            gaugeHead.anchorMin = gaugeHead.anchorMax = new Vector2(progress, 0.5f);
            percentText.SetText("{0:0}%", progress * 100f);
            yield return null;
        }

        Resources.UnloadUnusedAssets();
        GC.Collect();

        Action action = onComplete;
        onComplete = null;
        action?.Invoke();
        op.allowSceneActivation = true;
    }
}
