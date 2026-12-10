using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

// TitleScene에 멀티캐릭터 테스트 UI 생성 + TitleManager 비활성 (SceneSetup으로 씬을 다시 만들면 재실행)
public static class MultiCharacterTestSetup
{
    const string ScenePath = "Assets/Scenes/TitleScene.unity";
    const string PanelName = "MultiCharacterTestPanel";

    static TMP_DefaultControls.Resources res;
    static TMP_FontAsset font;

    [MenuItem("Tools/MultiCharacter Test Setup")]
    public static void Run()
    {
        if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
        {
            AssetDatabase.ImportPackage("Packages/com.unity.textmeshpro/Package Resources/TMP Essential Resources.unitypackage", false);
            AssetDatabase.Refresh();
        }
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resource/Font/esamanru Medium SDF.asset");
        res = new TMP_DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
            mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd"),
        };

        EditorSceneManager.OpenScene(ScenePath);

        var titleManager = Object.FindObjectOfType<TitleManager>(true);
        if (titleManager != null)
            titleManager.gameObject.SetActive(false);

        if (Object.FindObjectOfType<EventSystem>(true) == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var old = GameObject.Find(PanelName);
        if (old != null)
            Object.DestroyImmediate(old.transform.root.gameObject);

        BuildCanvas();

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
    }

    static void BuildCanvas()
    {
        // 기존 UI 위에 표시
        var canvasGo = new GameObject(PanelName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        panel.transform.SetParent(canvasGo.transform, false);
        var rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0.1f, 0.1f, 0.1f, 1f);
        var layout = panel.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(30, 30, 80, 30);
        layout.spacing = 10;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandHeight = false;

        var test = canvasGo.AddComponent<MultiCharacterTest>();

        var status = Text("StatusText", panel.transform, "", 32);
        status.alignment = TextAlignmentOptions.TopLeft;
        Size(status.gameObject, 150);

        var row = Row(panel.transform);
        var idInput = Input(row, "ID", "test01");
        var pwInput = Input(row, "PW", "test01");

        row = Row(panel.transform);
        Btn(row, "커스텀 가입", test.OnClickCustomSignUp);
        Btn(row, "커스텀 로그인", test.OnClickCustomLogin);

        row = Row(panel.transform);
        Btn(row, "게스트 로그인", test.OnClickGuestLogin);
        Btn(row, "토큰 로그인", test.OnClickTokenLogin);

        row = Row(panel.transform);
        Btn(row, "Elevate", test.OnClickElevate);
        Btn(row, "토큰 확인", test.OnClickTokenAlive);

        row = Row(panel.transform);
        var nicknameInput = Input(row, "닉네임", "");
        Btn(row, "캐릭터 생성", test.OnClickCreateCharacter);
        Btn(row, "캐릭터 목록", test.OnClickGetCharacterList);

        var characterContent = Scroll("CharacterList", panel.transform, 300);
        var item = Row(characterContent);
        Size(Text("Name", item, "", 36).gameObject, 0, 2);
        Btn(item, "선택", null);
        Btn(item, "삭제", null);

        row = Row(panel.transform);
        Btn(row, "유저 정보", test.OnClickGetUserInfo);
        Btn(row, "닉네임 변경", test.OnClickUpdateNickname);

        row = Row(panel.transform);
        var tableInput = Input(row, "테이블", "UserData");
        Btn(row, "데이터 조회", test.OnClickGetMyData);
        Btn(row, "데이터 삽입", test.OnClickInsertData);

        row = Row(panel.transform);
        Btn(row, "로그아웃", test.OnClickLogout);
        Btn(row, "회원 탈퇴", test.OnClickWithdraw);

        var logContent = Scroll("Log", panel.transform, 0);
        var log = Text("LogText", logContent, "", 26);
        log.alignment = TextAlignmentOptions.TopLeft;

        var so = new SerializedObject(test);
        so.FindProperty("idInput").objectReferenceValue = idInput;
        so.FindProperty("pwInput").objectReferenceValue = pwInput;
        so.FindProperty("nicknameInput").objectReferenceValue = nicknameInput;
        so.FindProperty("tableInput").objectReferenceValue = tableInput;
        so.FindProperty("statusText").objectReferenceValue = status;
        so.FindProperty("logText").objectReferenceValue = log;
        so.FindProperty("characterContent").objectReferenceValue = characterContent;
        so.FindProperty("characterItem").objectReferenceValue = item.gameObject;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Transform Row(Transform _parent)
    {
        var go = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        go.transform.SetParent(_parent, false);
        var layout = go.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 10;
        layout.childControlWidth = layout.childControlHeight = true;
        Size(go, 100);
        return go.transform;
    }

    static void Btn(Transform _parent, string _label, UnityAction _onClick)
    {
        var go = TMP_DefaultControls.CreateButton(res);
        go.transform.SetParent(_parent, false);
        var text = go.GetComponentInChildren<TMP_Text>();
        SetText(text, _label, 36);
        text.color = Color.black;
        Size(go, 0, 1);
        if (_onClick != null)
            UnityEventTools.AddPersistentListener(go.GetComponent<Button>().onClick, _onClick);
    }

    static TMP_InputField Input(Transform _parent, string _placeholder, string _value)
    {
        var go = TMP_DefaultControls.CreateInputField(res);
        go.transform.SetParent(_parent, false);
        var input = go.GetComponent<TMP_InputField>();
        SetText((TMP_Text)input.placeholder, _placeholder, 36);
        SetText(input.textComponent, "", 36);
        input.text = _value;
        input.pointSize = 36;
        Size(go, 0, 1);
        return input;
    }

    static TMP_Text Text(string _name, Transform _parent, string _text, int _size)
    {
        var go = new GameObject(_name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(_parent, false);
        var text = go.GetComponent<TextMeshProUGUI>();
        SetText(text, _text, _size);
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    static void SetText(TMP_Text _text, string _value, int _size)
    {
        _text.font = font;
        _text.text = _value;
        _text.fontSize = _size;
    }

    // 세로 스크롤 영역, _height 0이면 남은 높이 전부 사용
    static Transform Scroll(string _name, Transform _parent, float _height)
    {
        var go = new GameObject(_name, typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        go.transform.SetParent(_parent, false);
        go.GetComponent<Image>().color = new Color(0, 0, 0, 0.5f);
        Size(go, _height, 0, _height == 0 ? 1 : 0);

        var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
        viewport.transform.SetParent(go.transform, false);
        var vrt = viewport.GetComponent<RectTransform>();
        vrt.anchorMin = Vector2.zero;
        vrt.anchorMax = Vector2.one;
        vrt.offsetMin = vrt.offsetMax = Vector2.zero;

        var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        content.transform.SetParent(viewport.transform, false);
        var crt = content.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0, 1);
        crt.anchorMax = Vector2.one;
        crt.pivot = new Vector2(0.5f, 1);
        crt.offsetMin = crt.offsetMax = Vector2.zero;
        var layout = content.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(10, 10, 10, 10);
        layout.spacing = 10;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scroll = go.GetComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.viewport = vrt;
        scroll.content = crt;
        return content.transform;
    }

    static void Size(GameObject _go, float _height, float _flexibleWidth = 0, float _flexibleHeight = 0)
    {
        var element = _go.AddComponent<LayoutElement>();
        if (_height > 0)
            element.preferredHeight = _height;
        element.flexibleWidth = _flexibleWidth;
        element.flexibleHeight = _flexibleHeight;
    }
}
