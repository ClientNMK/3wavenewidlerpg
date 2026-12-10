using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BackEnd;
using LitJson;

// 멀티캐릭터 수동 테스트용 (UI 생성 : Tools/MultiCharacter Test Setup)
// 테스트 확인용으로 동기 함수만 사용
public class MultiCharacterTest : MonoBehaviour
{
    [SerializeField] TMP_InputField idInput = null;
    [SerializeField] TMP_InputField pwInput = null;
    [SerializeField] TMP_InputField nicknameInput = null;
    [SerializeField] TMP_InputField tableInput = null;
    [SerializeField] TMP_Text statusText = null;
    [SerializeField] TMP_Text logText = null;
    [SerializeField] Transform characterContent = null;
    // 자식 : 이름 텍스트, 선택 버튼, 삭제 버튼
    [SerializeField] GameObject characterItem = null;

    void Start()
    {
        characterItem.SetActive(false);
        if (!Backend.IsInitialized)
            Log("Initialize", Backend.Initialize());
    }

    void Update()
    {
        statusText.text = $"Login:{Backend.IsLogin}  NeedsElevation:{Backend.NeedsElevation}\n" +
            $"Account:{Backend.IsMultiAccountLogin}  Character:{Backend.IsMultiCharacterLogin}\n" +
            $"InDate:{Backend.UserInDate}  Nick:{Backend.UserNickName}";
    }

    public void OnClickCustomSignUp() { Log("CustomSignUp", Backend.BMember.CustomSignUp(idInput.text, pwInput.text)); }
    public void OnClickCustomLogin() { Log("CustomLogin", Backend.BMember.CustomLogin(idInput.text, pwInput.text)); }
    public void OnClickTokenLogin() { Log("LoginWithTheBackendToken", Backend.BMember.LoginWithTheBackendToken()); }
    public void OnClickElevate() { Log("Elevate", Backend.BMember.Elevate()); }
    public void OnClickTokenAlive() { Log("IsAccessTokenAlive", Backend.BMember.IsAccessTokenAlive()); }
    public void OnClickGetUserInfo() { Log("GetUserInfo", Backend.BMember.GetUserInfo()); }
    public void OnClickUpdateNickname() { Log("UpdateNickname", Backend.BMember.UpdateNickname(nicknameInput.text)); }
    public void OnClickGetMyData() { Log("GetMyData", Backend.GameData.GetMyData(tableInput.text, new Where())); }

    public void OnClickGuestLogin()
    {
        string id = SystemInfo.deviceUniqueIdentifier;
        BackendReturnObject bro = Backend.BMember.CustomLogin(id, id);
        if (bro.GetStatusCode() == "401")
        {
            Log("Guest CustomSignUp", Backend.BMember.CustomSignUp(id, id));
            bro = Backend.BMember.CustomLogin(id, id);
        }
        Log("Guest CustomLogin", bro);
    }

    public void OnClickInsertData()
    {
        Param param = new Param();
        param.Add("testValue", Random.Range(0, 10000));
        Log("Insert", Backend.GameData.Insert(tableInput.text, param));
    }

    public void OnClickCreateCharacter()
    {
        // CreateCharacter 전에 위치 정보 필요
        if (!Backend.LocationProperties.IsLoadLocation)
            Log("UpdateLocationProperties", Backend.LocationProperties.UpdateLocationProperties());
        Log("CreateCharacter", Backend.MultiCharacter.Character.CreateCharacter(nicknameInput.text));
    }

    public void OnClickGetCharacterList()
    {
        BackendReturnObject bro = Backend.MultiCharacter.Character.GetCharacterList(tableInput.text);
        Log("GetCharacterList", bro);
        SetCharacterList(bro.IsSuccess() ? bro.GetReturnValuetoJSON()["characters"] : null);
    }

    public void OnClickLogout()
    {
        Log("Logout", Backend.BMember.Logout());
        SetCharacterList(null);
    }

    public void OnClickWithdraw()
    {
        Log("WithdrawAccount", Backend.BMember.WithdrawAccount());
        SetCharacterList(null);
    }

    void SetCharacterList(JsonData _characters)
    {
        foreach (Transform child in characterContent)
        {
            if (child.gameObject != characterItem)
                Destroy(child.gameObject);
        }

        if (_characters == null)
            return;

        for (int i = 0; i < _characters.Count; i++)
        {
            string uuid = _characters[i]["uuid"].ToString();
            string inDate = _characters[i]["inDate"].ToString();

            GameObject item = Instantiate(characterItem, characterContent);
            item.SetActive(true);
            item.GetComponentInChildren<TMP_Text>().text = _characters[i]["nickname"].ToString();
            Button[] buttons = item.GetComponentsInChildren<Button>();
            buttons[0].onClick.AddListener(() => Log("SelectCharacter", Backend.MultiCharacter.Character.SelectCharacter(uuid, inDate)));
            buttons[1].onClick.AddListener(() =>
            {
                Log("DeleteCharacter", Backend.MultiCharacter.Character.DeleteCharacter(uuid, inDate));
                OnClickGetCharacterList();
            });
        }
    }

    void Log(string _name, BackendReturnObject _bro)
    {
        string line = $"[{_name}] {_bro}";
        Debug.Log(line);
        logText.text = line + "\n\n" + logText.text;
    }
}
