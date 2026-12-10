//using System.Collections;
//using UnityEngine.Scripting;
//using UnityEngine;
//#if UNITY_ANDROID
//using UnityEngine.Networking;
//using Google.Play.Common;
//using Google.Play.Integrity;
//#endif

//public class GoogleIntegrity : MonoBehaviour
//{
//#if UNITY_ANDROID

//    private StandardIntegrityManager manager;
//    private StandardIntegrityTokenProvider provider;

//    private string nonce;

//    private int retryCount = 0;
//    private const int MAX_RETRY = 3;

//    private const string NONCE_URL =
//        "https://requestnonce-za7ncw3zta-uc.a.run.app";

//    private const string VERIFY_URL =
//        "https://verifyintegrity-za7ncw3zta-uc.a.run.app";

//#endif

//    void Start()
//    {
//#if UNITY_ANDROID && !UNITY_EDITOR
//        manager = new StandardIntegrityManager();
//        Debug.Log("[Integrity] 시작");

//        StartCoroutine(Prepare());
//#endif
//    }

//#if UNITY_ANDROID

//    IEnumerator Prepare()
//    {
//        var prepareReq = new PrepareIntegrityTokenRequest(939332736220L);
//        var prepareOp = manager.PrepareIntegrityToken(prepareReq);

//        yield return prepareOp;

//        if (prepareOp.Error != StandardIntegrityErrorCode.NoError)
//        {
//            Debug.LogError("[Integrity] Prepare 실패: " + prepareOp.Error);
//            RetryOrQuit();
//            yield break;
//        }

//        provider = prepareOp.GetResult();

//        Debug.Log("[Integrity] Prepare 성공");

//        StartCoroutine(RequestNonce());
//    }

//    IEnumerator RequestNonce()
//    {
//        UnityWebRequest req = UnityWebRequest.Get(NONCE_URL);

//        yield return req.SendWebRequest();

//        if (req.result != UnityWebRequest.Result.Success)
//        {
//            Debug.LogError("[Integrity] Nonce 요청 실패: " + req.error);
//            RetryOrQuit();
//            yield break;
//        }

//        NonceResponse data = JsonUtility.FromJson<NonceResponse>(req.downloadHandler.text);

//        nonce = data.nonce;

//        Debug.Log("[Integrity] Nonce 받음");

//        StartCoroutine(RequestIntegrity());
//    }

//    IEnumerator RequestIntegrity()
//    {
//        var tokenReq = new StandardIntegrityTokenRequest(nonce);
//        var tokenOp = provider.Request(tokenReq);

//        yield return tokenOp;

//        if (tokenOp.Error != StandardIntegrityErrorCode.NoError)
//        {
//            Debug.LogError("[Integrity] Token 요청 실패: " + tokenOp.Error);
//            RetryOrQuit();
//            yield break;
//        }

//        string token = tokenOp.GetResult().Token;

//        Debug.Log("[Integrity] Token 받음");

//        StartCoroutine(SendTokenToServer(token));
//    }

//    IEnumerator SendTokenToServer(string token)
//    {
//        VerifyRequest body = new VerifyRequest();
//        body.integrityToken = token;
//        body.nonce = nonce;

//        string json = JsonUtility.ToJson(body);

//        UnityWebRequest req = new UnityWebRequest(VERIFY_URL, "POST");

//        byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);

//        req.uploadHandler = new UploadHandlerRaw(bodyRaw);
//        req.downloadHandler = new DownloadHandlerBuffer();

//        req.SetRequestHeader("Content-Type", "application/json");

//        yield return req.SendWebRequest();

//        if (req.result != UnityWebRequest.Result.Success)
//        {
//            Debug.LogError("[Integrity] 서버 통신 실패: " + req.error);
//            RetryOrQuit();
//            yield break;
//        }

//        Debug.Log("[Integrity] 서버 응답: " + req.downloadHandler.text);

//        VerifyResponse result =
//            JsonUtility.FromJson<VerifyResponse>(req.downloadHandler.text);

//        if (result.valid)
//        {
//            Debug.Log("[Integrity] 통과 → 게임 시작");
//        }
//        else
//        {
//            Debug.LogError("[Integrity] 실패 → 앱 종료");
//            Fail();
//        }
//    }

//    void RetryOrQuit()
//    {
//        retryCount++;

//        if (retryCount >= MAX_RETRY)
//        {
//            Debug.LogError("[Integrity] 최대 재시도 초과 → 종료");
//            Fail();
//        }
//        else
//        {
//            Debug.Log("[Integrity] 재시도: " + retryCount);
//            StartCoroutine(Prepare());
//        }
//    }

//    private void Fail()
//    {
//        BackendManager.Instance.BackendError.ShowErrPopup("App tampering has been detected.");
//    }
//#endif
//}

//[Preserve]
//[System.Serializable]
//public class NonceResponse
//{
//    public string nonce;
//}

//[Preserve]
//[System.Serializable]
//public class VerifyRequest
//{
//    public string integrityToken;
//    public string nonce;
//}

//[Preserve]
//[System.Serializable]
//public class VerifyResponse
//{
//    public bool valid;
//}