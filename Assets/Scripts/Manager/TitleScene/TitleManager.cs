using System;
using System.Collections.Generic;
using UnityEngine;
using BackEnd;
using LitJson;
using Spine.Unity;

// 흐름 : 뒤끝 초기화 → 로그인 → 멀티캐릭터 계정 전환 → 캐릭터 선택 → 버전 체크 → 서버 시간 → 차트 → 캐릭터 유저 데이터 → 인게임
// 새로 로그인하면 캐릭터 선택 전까지 다른 뒤끝 기능이 403 characterNotSelected (토큰 로그인은 마지막 캐릭터로 접속돼 있음)
public class TitleManager : MonoBehaviour
{
    // TODO : 출시 후 iOS 앱스토어 주소로 교체
    const string MarketUrlIOS = "";

    // 설정의 캐릭터 선택 : 로그인된 채로 돌아와 캐릭터 선택부터 (광고·결제 초기화는 처음 한 번만)
    public static bool IsReturnToSelect = false;

    [SerializeField] UITitleScene uiTitleScene = null;
    // 로딩 줄 위를 달리는 기사와 전직 단계(JobTier) 순서의 외형
    [SerializeField] SkeletonGraphic characterSpine = null;
    [SerializeField] SkeletonDataAsset[] jobSkeletonDatas = null;

    void Start()
    {
        // 로그인 전이라 이 기기에서 마지막으로 접속한 캐릭터의 전직 외형
        characterSpine.skeletonDataAsset = jobSkeletonDatas[PlayerPrefs.GetInt(CharacterAura.LastJobTierKey, 0)];
        characterSpine.Initialize(true);

        GameManager.Instance.gameType = GameType.Title;
        SoundManager.Instance.PlayBgm(BGMType.Title);
        _ = FirebaseManager.Instance;
        DataManager.Instance.StringData.SetLocalStringData();

        if (IsReturnToSelect)
        {
            UserManager.Instance.ResetUserData();
            BackendManager.Instance.ResetCharacter();
            ShowCharacterSelect();
            return;
        }

        uiTitleScene.SetLoadingText("서버 연결 중");
        BackendManager.Instance.Init(TryAutoLogin);
    }

    void TryAutoLogin()
    {
        if (BackendManager.Instance.BackendLogin.SavedLoginType == LoginType.None)
        {
            ShowLogin();
            return;
        }

        uiTitleScene.SetLoadingText("로그인 중");
        BackendManager.Instance.BackendLogin.TokenLogin(callback =>
        {
            if (callback.IsSuccess())
                CheckElevation();
            else
                ShowLogin();
        });
    }

    void ShowLogin()
    {
        uiTitleScene.SetLoadingText(string.Empty);
        PopupManager.Instance.ShowPopup<UITitleLoginPopup>().OnLoginComplete = HandleLoginComplete;
    }

    void HandleLoginComplete(BackendReturnObject _bro)
    {
        if (_bro.IsSuccess())
        {
            CheckElevation();
            return;
        }

        // 403 : 차단 유저
        if (_bro.GetStatusCode() == "403")
        {
            BackendManager.Instance.BackendError.ShowErrPopup(_bro.GetMessage());
            return;
        }

        ShowLogin();
    }

    // 기존 싱글 캐릭터 계정이면 멀티 캐릭터 계정으로 전환
    void CheckElevation()
    {
        if (!Backend.NeedsElevation)
        {
            ShowCharacterSelect();
            return;
        }

        BackendManager.Instance.BackendLogin.Elevate(callback =>
        {
            if (!callback.IsSuccess())
            {
                BackendManager.Instance.BackendError.ShowErrPopup(callback);
                return;
            }
            ShowCharacterSelect();
        });
    }

    // 캐릭터 선택 화면은 로컬 문자열만 사용
    void ShowCharacterSelect()
    {
        uiTitleScene.SetActiveLoadingPanel(false);
        PopupManager.Instance.ShowPopup<UICharacterSelectPopup>().OnStart = SelectCharacter;
    }

    void CheckVersion()
    {
        uiTitleScene.SetLoadingText("버전 확인 중");
        uiTitleScene.SetGaugeBar(0.25f);
        BackendManager.Instance.BackendUtils.GetLatestVersion(() =>
        {
            BackendUtils utils = BackendManager.Instance.BackendUtils;
            bool isLowVersion = new Version(Application.version) < new Version(utils.ServerVersion);
            if (isLowVersion && utils.UpdateType == UpdateType.Force)
            {
                PopupManager.Instance.ShowPopup<UIConfirmPopup>()
                    .Setup("업데이트", "새로운 버전이 있습니다.\n업데이트 후 이용해주세요.")
                    .SetConfirm("업데이트", OpenMarket);
                return;
            }

            GetServerTime();
        });
    }

    void OpenMarket()
    {
#if UNITY_IOS
        Application.OpenURL(MarketUrlIOS);
#else
        Application.OpenURL("market://details?id=" + Application.identifier);
#endif
    }

    void GetServerTime()
    {
        uiTitleScene.SetLoadingText("서버 시간 동기화 중");
        uiTitleScene.SetGaugeBar(0.5f);
        BackendManager.Instance.BackendUtils.GetServerTime(callback =>
        {
            if (!callback.IsSuccess())
            {
                BackendManager.Instance.BackendError.ShowErrPopup(callback);
                return;
            }

            TimeManager.Instance.SetTimestamp(BackendManager.Instance.BackendUtils.ServerTime);
            LoadAllChartData();
        });
    }

    void LoadAllChartData()
    {
        uiTitleScene.SetLoadingText("게임 데이터 불러오는 중");
        uiTitleScene.SetGaugeBar(0f);
        ChartManager chart = ChartManager.Instance;
        chart.LoadAllChartData(
            () => uiTitleScene.SetGaugeBar((float)chart.CurLoadChartCount / chart.MaxLoadChartCount),
            () =>
            {
                DataManager.Instance.StringData.SetStringData();
                LoadAllUserData();
            });
    }

    // 선택 이후 게임 정보는 해당 캐릭터 기준. 캐릭터 행의 inDate 가 게임 정보 owner_inDate
    void SelectCharacter(JsonData _character)
    {
        uiTitleScene.SetActiveLoadingPanel(true);
        uiTitleScene.SetLoadingText("캐릭터 접속 중");
        uiTitleScene.SetGaugeBar(0f);
        BackendManager.Instance.BackendLogin.SelectCharacter(_character["uuid"].ToString(), _character["inDate"].ToString(), callback =>
        {
            if (!callback.IsSuccess())
            {
                BackendManager.Instance.BackendError.ShowErrPopup(callback);
                return;
            }

            UserManager.Instance.UserInfo.SetData(_character);
            CheckVersion();
        });
    }

    void LoadAllUserData()
    {
        uiTitleScene.SetLoadingText("유저 데이터 불러오는 중");
        UserManager user = UserManager.Instance;
        user.LoadAllUserData(
            () => uiTitleScene.SetGaugeBar((float)user.CurLoadCount / user.MaxLoadCount),
            HandleLoadAllComplete);
    }

    void HandleLoadAllComplete()
    {
        if (!IsReturnToSelect)
        {
            AdsManager.Instance.Init();
            // TODO : 상점 상품 ID 등록
            IAPManager.Instance.Init(new List<string>());
        }
        IsReturnToSelect = false;

        LoadingManager.LoadScene("InGameScene");
    }
}
