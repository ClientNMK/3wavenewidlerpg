using System;
using UnityEngine;
using BackEnd;

// 값은 PlayerPrefs("LoginType")에 저장되므로 변경 금지
public enum LoginType
{
    None = -1,
    Google = 0,
    Apple = 2,
    Guest = 10,
}

public class BackendLogin
{
    const string LoginTypeKey = "LoginType";

    public LoginType SavedLoginType { get { return (LoginType)PlayerPrefs.GetInt(LoginTypeKey, (int)LoginType.None); } }

    public void GuestLogin(Action<BackendReturnObject> _onComplete)
    {
        string id = SystemInfo.deviceUniqueIdentifier;
        CustomLogin(id, id, _onComplete);
    }

    // 게스트/개발용 ID 로그인 공용. LoginType 은 Guest 로 저장
    public void CustomLogin(string _id, string _pw, Action<BackendReturnObject> _onComplete)
    {
        Backend.BMember.CustomLogin(_id, _pw, callback =>
        {
            // 401 : 미가입 기기 → 가입 후 재로그인
            if (!callback.IsSuccess() && callback.GetStatusCode() == "401")
            {
                Backend.BMember.CustomSignUp(_id, _pw, signUpCallback =>
                {
                    if (signUpCallback.IsSuccess())
                        CustomLogin(_id, _pw, _onComplete);
                    else
                        _onComplete?.Invoke(signUpCallback);
                });
                return;
            }

            if (callback.IsSuccess())
                PlayerPrefs.SetInt(LoginTypeKey, (int)LoginType.Guest);

            _onComplete?.Invoke(callback);
        });
    }

    public void TokenLogin(Action<BackendReturnObject> _onComplete)
    {
        Backend.BMember.LoginWithTheBackendToken(callback => _onComplete?.Invoke(callback));
    }

    // 기존 싱글 캐릭터 계정 → 멀티 캐릭터 계정 전환 (기존 게이머는 첫 번째 캐릭터로 유지)
    public void Elevate(Action<BackendReturnObject> _onComplete)
    {
        Backend.BMember.Elevate(callback => _onComplete?.Invoke(callback));
    }

    public void GetCharacterList(Action<BackendReturnObject> _onComplete)
    {
        Backend.MultiCharacter.Character.GetCharacterList(callback => _onComplete?.Invoke(callback));
    }

    // 캐릭터 생성에는 위치 정보가 필요. 조회 실패 시 기본값 사용
    public void CreateCharacter(string _nickname, Action<BackendReturnObject> _onComplete)
    {
        void Create() => Backend.MultiCharacter.Character.CreateCharacter(_nickname, callback => _onComplete?.Invoke(callback));

        if (Backend.LocationProperties.IsLoadLocation)
        {
            Create();
            return;
        }

        Backend.LocationProperties.UpdateLocationProperties(callback =>
        {
            if (!Backend.LocationProperties.IsLoadLocation)
                Backend.LocationProperties.CustomizeLocationProperties("Seoul", "KR", "Seoul", "ko-KR");
            Create();
        });
    }

    // 성공 시 게임 정보 등 뒤끝 기능이 선택한 캐릭터 기준으로 동작
    public void SelectCharacter(string _uuid, string _inDate, Action<BackendReturnObject> _onComplete)
    {
        Backend.MultiCharacter.Character.SelectCharacter(_uuid, _inDate, callback => _onComplete?.Invoke(callback));
    }

    public void UpdateNickname(string _nickname, Action<BackendReturnObject> _onComplete)
    {
        Backend.BMember.UpdateNickname(_nickname, callback => _onComplete?.Invoke(callback));
    }

    public void Logout(Action<BackendReturnObject> _onComplete)
    {
        Backend.BMember.Logout(callback =>
        {
            if (callback.IsSuccess())
                PlayerPrefs.DeleteKey(LoginTypeKey);
            _onComplete?.Invoke(callback);
        });
    }

    public void WithdrawAccount(Action<BackendReturnObject> _onComplete)
    {
        Backend.BMember.WithdrawAccount(callback =>
        {
            if (callback.IsSuccess())
                PlayerPrefs.DeleteKey(LoginTypeKey);
            _onComplete?.Invoke(callback);
        });
    }
}
