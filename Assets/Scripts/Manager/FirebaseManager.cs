using UnityEngine;
using Firebase;
using Firebase.Analytics;
using Firebase.Extensions;
using Firebase.Messaging;

public class FirebaseManager : Singleton<FirebaseManager>
{
    public bool IsInitialized { get; private set; } = false;

    void Start()
    {
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            if (task.Result != DependencyStatus.Available)
            {
                Debug.LogError("[FB] Could not resolve: " + task.Result);
                return;
            }

            FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
            IsInitialized = true;

            FirebaseMessaging.RequestPermissionAsync();
#if UNITY_ANDROID
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission("android.permission.POST_NOTIFICATIONS"))
                UnityEngine.Android.Permission.RequestUserPermission("android.permission.POST_NOTIFICATIONS");
#endif
        });
    }

    public void LogEvent(string _eventName)
    {
        if (IsInitialized)
            FirebaseAnalytics.LogEvent(_eventName);
    }
}
