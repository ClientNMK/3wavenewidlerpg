using System;
using UnityEngine;
#if !UNITY_SERVER
using GoogleMobileAds.Api;
using UnityEngine.Advertisements;
#endif

// AdMob 보상형 광고, 로드 실패 시 Unity Ads로 대체. 월드 서버 빌드(UNITY_SERVER)에는 광고 SDK 가 없어 빈 껍데기 (NightmareIdle 과 같음)
#if UNITY_SERVER
public class AdsManager : Singleton<AdsManager>
{
    public void Init() { }
    public void ShowRewardedAd(Action _onReward) { }
}
#else
public class AdsManager : Singleton<AdsManager>, IUnityAdsInitializationListener, IUnityAdsLoadListener, IUnityAdsShowListener
{
    // TODO : 출시 전 실제 ID로 교체 (현재 AdMob 테스트 ID)
#if UNITY_IOS
    const string AdMobUnitId = "ca-app-pub-3940256099942544/1712485313";
    const string UnityGameId = "";
    const string UnityPlacementId = "Rewarded_iOS";
#else
    const string AdMobUnitId = "ca-app-pub-3940256099942544/5224354917";
    const string UnityGameId = "";
    const string UnityPlacementId = "Rewarded_Android";
#endif

    RewardedAd rewardedAd = null;
    Action onReward = null;
    bool isEarned = false;

    public void Init()
    {
        MobileAds.RaiseAdEventsOnUnityMainThread = true;
        MobileAds.Initialize(_ => LoadRewardedAd());

        if (!string.IsNullOrEmpty(UnityGameId))
            Advertisement.Initialize(UnityGameId, GameManager.Instance.IsDevelopBuild, this);
    }

    public void ShowRewardedAd(Action _onReward)
    {
        onReward = _onReward;
        isEarned = false;

        if (rewardedAd != null && rewardedAd.CanShowAd())
        {
            rewardedAd.Show(_ => isEarned = true);
            return;
        }

        LoadRewardedAd();
        Advertisement.Show(UnityPlacementId, this);
    }

    void LoadRewardedAd()
    {
        rewardedAd?.Destroy();
        rewardedAd = null;

        RewardedAd.Load(AdMobUnitId, new AdRequest(), (ad, error) =>
        {
            if (error != null)
            {
                Debug.LogError("[Ads] AdMob load failed : " + error);
                return;
            }

            rewardedAd = ad;
            // 보상은 광고 종료 시점에 지급
            ad.OnAdFullScreenContentClosed += () =>
            {
                if (isEarned)
                    GiveReward();
                LoadRewardedAd();
            };
        });
    }

    void GiveReward()
    {
        Action action = onReward;
        onReward = null;
        action?.Invoke();
    }

    #region Unity Ads
    public void OnInitializationComplete() { Advertisement.Load(UnityPlacementId, this); }
    public void OnInitializationFailed(UnityAdsInitializationError error, string message) { Debug.LogError($"[Ads] Unity init failed : {error} {message}"); }
    public void OnUnityAdsAdLoaded(string placementId) { }
    public void OnUnityAdsFailedToLoad(string placementId, UnityAdsLoadError error, string message) { Debug.LogError($"[Ads] Unity load failed : {error} {message}"); }
    public void OnUnityAdsShowFailure(string placementId, UnityAdsShowError error, string message) { Debug.LogError($"[Ads] Unity show failed : {error} {message}"); }
    public void OnUnityAdsShowStart(string placementId) { }
    public void OnUnityAdsShowClick(string placementId) { }
    public void OnUnityAdsShowComplete(string placementId, UnityAdsShowCompletionState state)
    {
        if (state == UnityAdsShowCompletionState.COMPLETED)
            GiveReward();
        Advertisement.Load(UnityPlacementId, this);
    }
    #endregion
}
#endif
