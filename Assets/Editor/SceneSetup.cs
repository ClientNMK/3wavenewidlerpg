using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using Spine.Unity;

// 씬/프리팹 초기 생성. 이미 있는 에셋은 건너뜀 (초기화는 Tools/Rebuild 메뉴)
public static class SceneSetup
{
    const string TitleBgPath = "Assets/Resource/Textures/Title/TitleBg.png";
    const string MainCharacterSpinePath = "Assets/Resource/Spines/Character/MainCharacter/character_SkeletonData.asset";
    const string MainCharacterPrefabPath = "Assets/Resources/Prefabs/Character/MainCharacter.prefab";
    // 기존 프로젝트 스테이지 몬스터 : 프리팹 키, Spine 폴더, 스킨
    static readonly (string key, string spine, string skin)[] StageMonsters =
    {
        ("monster_stage_001", "monster_003", ""),
    };
    static readonly Color Gold = new Color(0.97f, 0.88f, 0.6f);
    static readonly Color DarkGold = new Color(0.78f, 0.58f, 0.25f);

    static Sprite uiSprite;
    // 기본 레이어 "UI"
    const int UILayer = 5;

    const string TitleScenePath = "Assets/Scenes/TitleScene.unity";
    const string LoadingScenePath = "Assets/Scenes/LoadingScene.unity";
    const string InGameScenePath = "Assets/Scenes/InGameScene.unity";

    // 없는 씬/프리팹만 생성 (이미 있는 것은 직접 수정한 내용 보존을 위해 건너뜀)
    [MenuItem("Tools/Scene Setup")]
    public static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Prepare();
        BuildPrefabs(false);
        Build(TitleScenePath, CreateTitleScene, false);
        Build(LoadingScenePath, CreateLoadingScene, false);
        Build(InGameScenePath, CreateInGameScene, false);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(TitleScenePath, true),
            new EditorBuildSettingsScene(LoadingScenePath, true),
            new EditorBuildSettingsScene(InGameScenePath, true),
        };
        AssetDatabase.DeleteAsset("Assets/Scenes/SampleScene.unity");
        AssetDatabase.SaveAssets();
    }

    // 씬은 건드리지 않고 없는 프리팹(팝업, 캐릭터)만 생성
    [MenuItem("Tools/Prefab Setup")]
    public static void RunPrefabs()
    {
        Prepare();
        BuildPrefabs(false);
        AssetDatabase.SaveAssets();
    }

    // ===== 강제 재생성 : 직접 수정한 내용이 사라지므로 확인 후 진행 =====
    [MenuItem("Tools/Rebuild (초기화)/TitleScene")]
    static void RebuildTitleScene() => Rebuild(TitleScenePath, CreateTitleScene);
    [MenuItem("Tools/Rebuild (초기화)/LoadingScene")]
    static void RebuildLoadingScene() => Rebuild(LoadingScenePath, CreateLoadingScene);
    [MenuItem("Tools/Rebuild (초기화)/InGameScene")]
    static void RebuildInGameScene() => Rebuild(InGameScenePath, CreateInGameScene);
    [MenuItem("Tools/Rebuild (초기화)/All Prefabs")]
    static void RebuildPrefabs() => Rebuild("Assets/Resources/Prefabs (팝업, 캐릭터)", () => BuildPrefabs(true));

    static void Rebuild(string _target, System.Action _create)
    {
        if (!EditorUtility.DisplayDialog("초기화", $"{_target} 을(를) 처음 상태로 다시 만듭니다.\n직접 수정한 내용은 모두 사라집니다.", "초기화", "취소"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Prepare();
        _create();
        AssetDatabase.SaveAssets();
    }

    static void Build(string _path, System.Action _create, bool _force)
    {
        if (!_force && System.IO.File.Exists(_path))
        {
            Debug.Log($"[SceneSetup] 이미 있어 건너뜀 : {_path}");
            return;
        }
        _create();
    }

    static void BuildPrefabs(bool _force)
    {
        Build(PopupPath("UIConfirmPopup"), CreateConfirmPopup, _force);
        Build(PopupPath("UITitleLoginPopup"), CreateTitleLoginPopup, _force);
        Build(PopupPath("UITitleCustomLoginPopup"), CreateTitleCustomLoginPopup, _force);
        Build(PopupPath("UICharacterSelectPopup"), CreateCharacterSelectPopup, _force);
        Build(PopupPath("UICharacterCreatePopup"), CreateCharacterCreatePopup, _force);
        Build(MainCharacterPrefabPath, () => SaveCharacterPrefab<MainCharacter>("MainCharacter", MainCharacterSpinePath, "body/body_001", MainCharacterPrefabPath), _force);
        foreach (var (key, spine, skin) in StageMonsters)
        {
            string path = $"Assets/Resources/Prefabs/Character/Monster/{key}.prefab";
            Build(path, () => SaveCharacterPrefab<Monster_Stage>(key, $"Assets/Resource/Spines/Character/Monster/{spine}/{spine}_SkeletonData.asset", skin, path), _force);
        }
    }

    static string PopupPath(string _name) => $"Assets/Resources/Prefabs/Popup/{_name}.prefab";

    // TMP 기본 리소스/폰트, 기본 UI 스프라이트
    static void Prepare()
    {
        if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
        {
            AssetDatabase.ImportPackage("Packages/com.unity.textmeshpro/Package Resources/TMP Essential Resources.unitypackage", false);
            AssetDatabase.Refresh();
        }
        var tmpSettings = new SerializedObject(TMP_Settings.instance);
        tmpSettings.FindProperty("m_defaultFontAsset").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resource/Font/esamanru Medium SDF.asset");
        tmpSettings.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(TMP_Settings.instance);
        uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
    }

    static void CreateConfirmPopup()
    {
        var root = new GameObject("UIConfirmPopup", typeof(RectTransform));
        Stretch(root);

        var touch = Img("TouchPanel", root.transform, new Color(0, 0, 0, 0.7f));
        Stretch(touch.gameObject);
        var touchBtn = touch.gameObject.AddComponent<Button>();

        var panel = Img("Panel", root.transform, Color.white);
        panel.rectTransform.sizeDelta = new Vector2(800, 600);

        var title = Text("TitleText", panel.transform, "알림", 50, Color.black);
        Place(title.rectTransform, new Vector2(0, 230), new Vector2(760, 80));
        var desc = Text("DescText", panel.transform, "", 40, Color.black);
        Place(desc.rectTransform, new Vector2(0, 20), new Vector2(720, 300));

        var cancel = Btn("CancelButton", panel.transform, "취소", new Color(0.6f, 0.6f, 0.6f), out var cancelText);
        Place(cancel.GetComponent<RectTransform>(), new Vector2(-180, -220), new Vector2(320, 100));
        var confirm = Btn("ConfirmButton", panel.transform, "확인", new Color(0.25f, 0.55f, 0.95f), out var confirmText);
        Place(confirm.GetComponent<RectTransform>(), new Vector2(180, -220), new Vector2(320, 100));

        var popup = root.AddComponent<UIConfirmPopup>();
        Bind(popup, ("touchPanel", touchBtn), ("titleText", title), ("descText", desc),
            ("cancelButton", cancel), ("confirmButton", confirm),
            ("cancelButtonText", cancelText), ("confirmButtonText", confirmText));

        System.IO.Directory.CreateDirectory("Assets/Resources/Prefabs/Popup");
        PrefabUtility.SaveAsPrefabAsset(root, "Assets/Resources/Prefabs/Popup/UIConfirmPopup.prefab");
        Object.DestroyImmediate(root);
    }

    static void CreateTitleLoginPopup()
    {
        var root = new GameObject("UITitleLoginPopup", typeof(RectTransform));
        Stretch(root);

        var touch = Img("TouchPanel", root.transform, new Color(0, 0, 0, 0.7f));
        Stretch(touch.gameObject);
        var touchBtn = touch.gameObject.AddComponent<Button>();

        var panel = Img("Panel", root.transform, Color.white);
        panel.rectTransform.sizeDelta = new Vector2(800, 700);

        var title = Text("TitleText", panel.transform, "로그인", 50, Color.black);
        Place(title.rectTransform, new Vector2(0, 280), new Vector2(760, 80));

        AgreeRow(panel.transform, "Privacy", "개인정보 처리방침 동의", 140, out var privacy, out var privacyLink);
        AgreeRow(panel.transform, "Terms", "이용약관 동의", 40, out var terms, out var termsLink);

        var guest = Btn("GuestLoginButton", panel.transform, "게스트 로그인", new Color(0.4f, 0.4f, 0.4f), out _);
        Place(guest.GetComponent<RectTransform>(), new Vector2(0, -180), new Vector2(600, 120));

        var popup = root.AddComponent<UITitleLoginPopup>();
        Bind(popup, ("touchPanel", touchBtn), ("guestLoginButton", guest),
            ("privacyButton", privacy), ("termsButton", terms),
            ("privacyLinkButton", privacyLink), ("termsLinkButton", termsLink));
        SavePopup(root);
    }

    // 동의 체크박스 + 라벨 + 약관 보기 버튼 한 줄
    static void AgreeRow(Transform _parent, string _name, string _label, float _y, out UICheckBoxButton _check, out Button _link)
    {
        var box = Img(_name + "CheckBox", _parent, new Color(0.85f, 0.85f, 0.85f));
        Place(box.rectTransform, new Vector2(-310, _y), new Vector2(64, 64));
        var checkImage = Img("CheckImage", box.transform, new Color(0.25f, 0.55f, 0.95f));
        Stretch(checkImage.gameObject);
        checkImage.rectTransform.offsetMin = new Vector2(12, 12);
        checkImage.rectTransform.offsetMax = new Vector2(-12, -12);
        checkImage.raycastTarget = false;
        _check = box.gameObject.AddComponent<UICheckBoxButton>();
        Bind(_check, ("button", box.gameObject.AddComponent<Button>()), ("checkImage", checkImage));

        var label = Text(_name + "Text", _parent, _label, 36, Color.black);
        label.alignment = TextAlignmentOptions.Left;
        Place(label.rectTransform, new Vector2(-40, _y), new Vector2(420, 64));

        _link = Btn(_name + "LinkButton", _parent, "보기", new Color(0.6f, 0.6f, 0.6f), out _);
        Place(_link.GetComponent<RectTransform>(), new Vector2(280, _y), new Vector2(140, 64));
    }

    static void CreateTitleCustomLoginPopup()
    {
        var root = new GameObject("UITitleCustomLoginPopup", typeof(RectTransform));
        Stretch(root);

        var touch = Img("TouchPanel", root.transform, new Color(0, 0, 0, 0.7f));
        Stretch(touch.gameObject);
        var touchBtn = touch.gameObject.AddComponent<Button>();

        var panel = Img("Panel", root.transform, Color.white);
        panel.rectTransform.sizeDelta = new Vector2(800, 500);

        var title = Text("TitleText", panel.transform, "개발용 로그인", 50, Color.black);
        Place(title.rectTransform, new Vector2(0, 180), new Vector2(760, 80));

        var input = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources { inputField = uiSprite }).GetComponent<TMP_InputField>();
        input.name = "IdInputField";
        input.transform.SetParent(panel.transform, false);
        Place(input.GetComponent<RectTransform>(), new Vector2(0, 40), new Vector2(600, 100));
        input.textComponent.fontSize = input.placeholder.GetComponent<TMP_Text>().fontSize = 40;
        input.placeholder.GetComponent<TMP_Text>().text = "ID 입력";

        var login = Btn("LoginButton", panel.transform, "로그인", new Color(0.25f, 0.55f, 0.95f), out _);
        Place(login.GetComponent<RectTransform>(), new Vector2(0, -150), new Vector2(400, 100));

        var popup = root.AddComponent<UITitleCustomLoginPopup>();
        Bind(popup, ("touchPanel", touchBtn), ("idInputField", input), ("loginButton", login));
        SavePopup(root);
    }

    static void CreateCharacterSelectPopup()
    {
        var root = new GameObject("UICharacterSelectPopup", typeof(RectTransform));
        Stretch(root);

        var touch = Img("TouchPanel", root.transform, new Color(0, 0, 0, 0.7f));
        Stretch(touch.gameObject);
        var touchBtn = touch.gameObject.AddComponent<Button>();

        var panel = Img("Panel", root.transform, Color.white);
        panel.rectTransform.sizeDelta = new Vector2(1020, 900);

        var title = Text("TitleText", panel.transform, "캐릭터 선택", 50, Color.black);
        Place(title.rectTransform, new Vector2(0, 370), new Vector2(900, 80));

        var slots = new UICharacterSlotItem[3];
        for (int i = 0; i < slots.Length; i++)
        {
            var slot = new GameObject($"CharacterSlot{i}", typeof(RectTransform));
            slot.transform.SetParent(panel.transform, false);
            Place(slot.GetComponent<RectTransform>(), new Vector2((i - 1) * 320, 30), new Vector2(290, 500));

            var select = Img("SelectImage", slot.transform, Gold);
            Stretch(select.gameObject);
            select.rectTransform.offsetMin = new Vector2(-10, -10);
            select.rectTransform.offsetMax = new Vector2(10, 10);
            select.raycastTarget = false;
            var bg = Img("Bg", slot.transform, new Color(0.88f, 0.88f, 0.9f));
            Stretch(bg.gameObject);
            var button = slot.AddComponent<Button>();
            button.targetGraphic = bg;

            var character = new GameObject("CharacterRoot", typeof(RectTransform));
            character.transform.SetParent(slot.transform, false);
            Stretch(character);
            var characterSpine = CharacterGraphic(character.transform, "idle");
            characterSpine.rectTransform.localScale = Vector3.one * 0.25f;
            Place(characterSpine.rectTransform, new Vector2(0, -110), new Vector2(100, 100));
            var nickname = Text("NicknameText", character.transform, "", 36, Color.black);
            Place(nickname.rectTransform, new Vector2(0, -180), new Vector2(270, 60));

            // 빈 슬롯 : 실루엣(캐릭터 위치) + 생성 안내(닉네임 위치)
            var empty = new GameObject("EmptyRoot", typeof(RectTransform));
            empty.transform.SetParent(slot.transform, false);
            Stretch(empty);
            var emptyImage = Img("EmptyImage", empty.transform, Color.white);
            emptyImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resource/Textures/ui/etc/ui_etc_129.png");
            emptyImage.type = Image.Type.Simple;
            emptyImage.raycastTarget = false;
            Place(emptyImage.rectTransform, new Vector2(0, -14), new Vector2(95, 192));
            var emptyText = Text("EmptyText", empty.transform, "캐릭터 생성", 36, new Color(0.45f, 0.45f, 0.45f));
            Place(emptyText.rectTransform, new Vector2(0, -180), new Vector2(270, 60));

            slots[i] = slot.AddComponent<UICharacterSlotItem>();
            Bind(slots[i], ("button", button), ("characterRoot", character), ("characterSpine", characterSpine), ("nicknameText", nickname),
                ("emptyRoot", empty), ("selectImage", select.gameObject));
        }

        var start = Btn("StartButton", panel.transform, "이 캐릭터로 시작", new Color(0.25f, 0.55f, 0.95f), out _);
        Place(start.GetComponent<RectTransform>(), new Vector2(0, -350), new Vector2(520, 110));

        var popup = root.AddComponent<UICharacterSelectPopup>();
        Bind(popup, ("touchPanel", touchBtn), ("startButton", start));
        BindArray(popup, "slots", slots);
        SavePopup(root);
    }

    static void CreateCharacterCreatePopup()
    {
        var root = new GameObject("UICharacterCreatePopup", typeof(RectTransform));
        Stretch(root);

        var touch = Img("TouchPanel", root.transform, new Color(0, 0, 0, 0.7f));
        Stretch(touch.gameObject);
        var touchBtn = touch.gameObject.AddComponent<Button>();

        var panel = Img("Panel", root.transform, Color.white);
        panel.rectTransform.sizeDelta = new Vector2(800, 500);

        var title = Text("TitleText", panel.transform, "캐릭터 생성", 50, Color.black);
        Place(title.rectTransform, new Vector2(0, 180), new Vector2(760, 80));

        var input = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources { inputField = uiSprite }).GetComponent<TMP_InputField>();
        input.name = "NicknameInputField";
        input.transform.SetParent(panel.transform, false);
        Place(input.GetComponent<RectTransform>(), new Vector2(0, 40), new Vector2(600, 100));
        input.characterLimit = 8;
        input.textComponent.fontSize = input.placeholder.GetComponent<TMP_Text>().fontSize = 40;
        input.placeholder.GetComponent<TMP_Text>().text = "닉네임 입력 (최대 8자)";

        var create = Btn("CreateButton", panel.transform, "생성", new Color(0.25f, 0.55f, 0.95f), out _);
        Place(create.GetComponent<RectTransform>(), new Vector2(0, -150), new Vector2(400, 100));

        var popup = root.AddComponent<UICharacterCreatePopup>();
        Bind(popup, ("touchPanel", touchBtn), ("nicknameInputField", input), ("createButton", create));
        SavePopup(root);
    }

    // 루트(T) + 자식 Spine(idle 반복). 배율 0.2 는 기존 프로젝트 캐릭터/몬스터 프리팹 값
    static void SaveCharacterPrefab<T>(string _name, string _spinePath, string _skin, string _savePath) where T : CharacterBase
    {
        var root = new GameObject(_name);
        var spineGo = new GameObject("Spine");
        spineGo.transform.SetParent(root.transform, false);
        spineGo.transform.localScale = new Vector3(0.2f, 0.2f, 1f);
        var spine = SkeletonAnimation.AddToGameObject(spineGo, AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(_spinePath));
        spineGo.GetComponent<MeshRenderer>().sortingLayerName = "Character";
        var spineSo = new SerializedObject(spine);
        spineSo.FindProperty("initialSkinName").stringValue = _skin;
        spineSo.FindProperty("_animationName").stringValue = "idle";
        spineSo.FindProperty("loop").boolValue = true;
        spineSo.FindProperty("tintBlack").boolValue = true;
        spineSo.ApplyModifiedPropertiesWithoutUndo();

        root.AddComponent<T>().SkeletonAnim = spine;

        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(_savePath));
        PrefabUtility.SaveAsPrefabAsset(root, _savePath);
        Object.DestroyImmediate(root);
    }

    // 기존 프로젝트 SystemCanvas 구성 (720 기준 값 x1.5)
    static void CreateSystemUI(GameManager _gm)
    {
        var uiSystem = new GameObject("UISystem");
        uiSystem.transform.SetParent(_gm.transform, false);
        var systemCanvas = NewCanvas("SystemCanvas", 1000);
        systemCanvas.transform.SetParent(uiSystem.transform, false);

        var sceneGo = new GameObject("UISystemScene", typeof(RectTransform));
        sceneGo.transform.SetParent(systemCanvas.transform, false);
        Stretch(sceneGo);
        var systemScene = sceneGo.AddComponent<UISystemScene>();

        // 전체 로딩
        var loading = PanelRoot<UISystemLoadingPanel>("UISystemLoadingPanel", sceneGo.transform);
        var loadingBg = Img("Bg", loading.transform, Color.black);
        loadingBg.sprite = LoadSprite("ui/common/ui_common_square_001");
        loadingBg.type = Image.Type.Simple;
        Stretch(loadingBg.gameObject);
        var loadingSafe = SafeAreaRoot(loading.transform);
        var loadingSpine = CharacterGraphic(loadingSafe, "move");
        Place(loadingSpine.rectTransform, Vector2.zero, new Vector2(100, 100));
        var loadingLine = LineImage(loadingSafe);
        Bind(loading, ("bgImage", loadingBg), ("spine", loadingSpine));
        BindArray(loading, "lineImages", loadingLine);

        // 작은 로딩 (서버 대기)
        var small = PanelRoot<UISystemSmallLoadingPanel>("UISystemSmallLoadingPanel", sceneGo.transform);
        var smallBg = Img("BgImage", small.transform, new Color(0, 0, 0, 0.86f));
        smallBg.sprite = null;
        Stretch(smallBg.gameObject);
        var smallSpine = SpineGraphic(small.transform, "Assets/Resource/Spines/cooking/cooking_eat_SkeletonData.asset", "", "animation");
        smallSpine.rectTransform.localScale = Vector3.one * 0.375f;
        Place(smallSpine.rectTransform, new Vector2(0, -75), new Vector2(100, 100));
        BindArray(small, "spines", smallSpine);

        // 토스트
        var toast = PanelRoot<UIToastMessagePanel>("UIToastMessagePanel", sceneGo.transform);
        var toastBg = MessageBg(toast.transform, "etc/ui_etc_72", 1f, out var toastTweener, out var toastGroup);
        var toastText = Text("MessageText", toastBg.transform, "", 30, Color.white);
        toastText.rectTransform.anchorMin = new Vector2(0, 0.5f);
        toastText.rectTransform.anchorMax = new Vector2(1, 0.5f);
        toastText.rectTransform.sizeDelta = new Vector2(0, 75);
        Bind(toast, ("messagePanel", toastBg.rectTransform), ("messageText", toastText), ("tweener", toastTweener), ("canvasGroup", toastGroup));
        SetFadeCurve(toast, 0.8f);

        // 전투력 변화
        var cp = PanelRoot<UICombatPowerMessagePanel>("UICombatPowerMessagePanel", sceneGo.transform);
        var cpBg = MessageBg(cp.transform, "etc/ui_etc_70", 2f, out var cpTweener, out var cpGroup);
        var cpText = Text("CpText", cpBg.transform, "", 30, Color.white);
        Place(cpText.rectTransform, new Vector2(-270, 0), new Vector2(525, 75));
        var changeText = Text("ChangeValueText", cpBg.transform, "", 30, Color.white);
        Place(changeText.rectTransform, new Vector2(270, 0), new Vector2(525, 75));
        Bind(cp, ("textPanelContent", cpBg.rectTransform), ("bgImage", cpBg), ("combatPowerText", cpText),
            ("changeValueText", changeText), ("tweener", cpTweener), ("canvasGroup", cpGroup));
        BindArray(cp, "bgSprites", LoadSprite("ui/etc/ui_etc_70"), LoadSprite("ui/etc/ui_etc_71"));
        SetFadeCurve(cp, 0.9f);

        // 상단 알림
        var notice = PanelRoot<UITopNoticeMessagePanel>("UITopNoticeMessagePanel", sceneGo.transform);
        notice.gameObject.AddComponent<SafeArea>();
        var content = Img("Content", notice.transform, Color.white);
        content.sprite = LoadSprite("ui/etc/ui_etc_02");
        content.type = Image.Type.Simple;
        content.raycastTarget = false;
        Anchor(content.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(450, 75));
        var noticeTweener = Tweener(content.gameObject, UI_Tweener.eTWEENTYPE.AnchoredPosition, new Vector3(0, 60), new Vector3(0, -20), 0.2f);
        var noticeText = Text("Text", content.transform, "가이드퀘스트 완료", 30, Color.white);
        Stretch(noticeText.gameObject);
        Bind(notice, ("startTweener", noticeTweener), ("contentPanel", content.rectTransform));

        Bind(systemScene, ("loadingPanel", loading), ("smallLoadingPanel", small), ("toastPanel", toast),
            ("combatPowerPanel", cp), ("topNoticePanel", notice));

        // 터치 이펙트 + 뒤로가기
        var inputGo = new GameObject("InputManager", typeof(RectTransform));
        inputGo.transform.SetParent(systemCanvas.transform, false);
        Stretch(inputGo);
        var touchEffect = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefabs/Effect/UIEffect_Touch.prefab"), inputGo.transform);
        Stretch(touchEffect);
        foreach (var spine in touchEffect.GetComponentsInChildren<SkeletonGraphic>(true))
        {
            spine.raycastTarget = false;
            spine.transform.localScale = new Vector3(0.375f, 0.375f, 1f);
        }
        var input = inputGo.AddComponent<InputManager>();
        Bind(input, ("touchEffect", touchEffect.GetComponent<UIEffect_Touch>()));

        Bind(_gm, ("SystemCanvas", systemCanvas), ("UISystemScene", systemScene), ("InputManager", input));
    }

    // 기존 프로젝트 인게임 HUD (상단 프로필/재화, 스테이지, 하단 메뉴/스킬). 720 기준 값 x1.5
    static (UIInGameMainProfilePanel profile, UIInGameMainGoodsPanel goods, UIInGameMainStagePanel stage, UIInGameMainSkillPanel skill) CreateHud(Transform _parent)
    {
        var safeArea = SafeAreaRoot(_parent);

        // ===== 상단 =====
        var top = Node("TopPanel", safeArea, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 210));

        var profileGo = Node("ProfilePanel", top, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(22.5f, -7.5f), new Vector2(450, -15));
        var levelInfo = Node("LevelInfoPanel", profileGo, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(24, 17), new Vector2(-102, -124));
        SlicedFill("Bg", levelInfo, "ui/common/ui_common_square_007");
        var hpBg = SpriteImg("GaugeBg", levelInfo, "ui/gauge/character_hp_gauge_bar");
        Place(hpBg.rectTransform, new Vector2(48, -16.6f), new Vector2(235, 24));
        var hpGauge = FilledFill("GaugeImage", hpBg.transform, "ui/gauge/character_hp_gauge_fill", Image.FillMethod.Horizontal);
        var hpText = Text("Text", hpGauge.transform, "100%", 18, Color.white);
        Stretch(hpText.gameObject);

        var info = Node("InfoPanel", profileGo, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(24, -3.75f), new Vector2(-102, 59));
        var infoBg = SlicedFill("BgImage", info, "ui/common/ui_common_square_008");
        Rect(infoBg.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(9.3f, -8.7f), new Vector2(18.6f, 17.4f));
        var nickname = Text("NicknameText", infoBg.transform, "-", 27, Color.white);
        nickname.alignment = TextAlignmentOptions.Left;
        nickname.enableAutoSizing = true;
        nickname.fontSizeMax = 27;
        Rect(nickname.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(33.75f, 0), new Vector2(-142.5f, 37.5f));

        var icon = Node("IconPanel", profileGo, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 7.5f), new Vector2(180, 180));
        var iconBg = SimpleFill("Bg", icon, "ui/common/ui_common_circle_003");
        iconBg.preserveAspect = true;
        var mask = SimpleFill("Mask", iconBg.transform, "ui/common/ui_common_circle_003");
        mask.rectTransform.sizeDelta = new Vector2(-7.5f, -7.5f);
        mask.gameObject.AddComponent<Mask>();
        var portrait = CharacterGraphic(mask.transform, "idle");
        portrait.rectTransform.localScale = new Vector3(-0.3f, 0.3f, 1f);
        Place(portrait.rectTransform, new Vector2(0, -114.75f), new Vector2(100, 100));
        SimpleFill("Border", icon, "ui/common/ui_common_circle_frame_003");
        var expGauge = FilledFill("ExpGauge", icon, "ui/gauge/xp_gauge_circl_fill", Image.FillMethod.Vertical);
        var level = Text("LevelText", icon, "Lv.1", 22.5f, Color.white);
        Rect(level.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -4.5f), new Vector2(0, 75));

        var cpInfo = Node("CPInfoPanel", profileGo, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(82.5f, 0), new Vector2(285, 75));
        var cpPanel = Node("CPPanel", cpInfo, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(3.75f, 0), new Vector2(-7.5f, 30));
        var cpIcon = SpriteImg("IconImage", cpPanel, "ui/etc/ui_73");
        Rect(cpIcon.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(34.5f, 34.5f));
        var cpText = Text("ValueText", cpPanel, "0", 22.5f, Color.white);
        cpText.alignment = TextAlignmentOptions.Left;
        Rect(cpText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(19, 0), new Vector2(-38, 0));

        var profile = profileGo.gameObject.AddComponent<UIInGameMainProfilePanel>();
        Bind(profile, ("characterSpine", portrait), ("nicknameText", nickname), ("levelText", level), ("hpGaugeImage", hpGauge),
            ("hpText", hpText), ("expGaugeImage", expGauge), ("combatPowerText", cpText));

        // 재화 (골드, 보석)
        var goodsGo = Node("GoodsPanel", top, new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(0, 63.75f), new Vector2(525, -127.5f));
        Layout<HorizontalLayoutGroup>(goodsGo, 37.5f, TextAnchor.UpperRight);
        var goodsItems = new[] { GoodsItem(goodsGo, DataId.Gold, "icon_goods_gold"), GoodsItem(goodsGo, DataId.Jewel, "icon_goods_jewel") };
        var goods = goodsGo.gameObject.AddComponent<UIInGameMainGoodsPanel>();
        BindArray(goods, "inGameGoodsItems", goodsItems);

        // 광고 버프 (표시만)
        var adBuff = Node("AdBuffPanel", top, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-202.5f, -120), new Vector2(345, 75));
        SlicedFill("Bg", adBuff, "ui/common/ui_common_square_007");
        var adBuffList = Node("ButtonList", adBuff, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Layout<HorizontalLayoutGroup>(adBuffList, -22.5f, TextAnchor.MiddleLeft);
        for (int i = 1; i <= 5; i++)
        {
            var buff = SpriteImg($"UIInGameMainAdBuffButton_{i}", adBuffList, $"ui/icon/icon_adbuff_{i}");
            buff.rectTransform.sizeDelta = new Vector2(60, 60);
            buff.gameObject.AddComponent<Button>();
        }

        // ===== 스테이지 =====
        var stageGo = Node("StagePanel", safeArea, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -202.5f), new Vector2(1080, 225));
        var stageGaugeBg = SpriteImg("GaugeBg", stageGo, "ui/gauge/boss_hp_gauge_bar");
        Place(stageGaugeBg.rectTransform, Vector2.zero, new Vector2(375, 30));
        var stageGauge = FilledFill("GaugeImage", stageGaugeBg.transform, "ui/gauge/boss_hp_gauge_fill", Image.FillMethod.Horizontal);
        var stageGaugeText = Text("GaugeText", stageGo, "0/0", 22.5f, Color.white);
        Place(stageGaugeText.rectTransform, new Vector2(0, -2.25f), new Vector2(375, 30));
        var stageTitle = Text("TitleText", stageGo, "Stage 1-1", 27, Color.white);
        stageTitle.enableAutoSizing = true;
        stageTitle.fontSizeMax = 27;
        Place(stageTitle.rectTransform, new Vector2(0, 37.5f), new Vector2(240, 45));
        var stageButton = SpriteImg("StageButton", stageGo, "ui/icon/main_stage");
        Place(stageButton.rectTransform, new Vector2(-146, 53), new Vector2(105, 105));
        stageButton.gameObject.AddComponent<Button>();
        var autoChallenge = Node("AutoChallengeButton", stageGo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(241.65f, 0), new Vector2(90, 90));
        SimpleFill("autoChallengeOffImage", autoChallenge, "ui/button/ui_main_boss_off").gameObject.AddComponent<Button>();
        SimpleFill("autoChallengeOffLightImage", autoChallenge, "ui/button/ui_main_boss_auto").gameObject.AddComponent<AutoRotate>();
        var stage = stageGo.gameObject.AddComponent<UIInGameMainStagePanel>();
        Bind(stage, ("titleText", stageTitle), ("gaugeImage", stageGauge), ("gaugeText", stageGaugeText));

        // ===== 하단 메뉴 (표시만) =====
        var menu = Node("UIInGameMainMenuButtonPanel", safeArea, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(1080, 180));
        var menuBg = SlicedFill("BgImage", menu, "ui/etc/ui_bottom_menu_tile");
        menuBg.rectTransform.sizeDelta = new Vector2(-30, 0);
        var subBg = Img("SubBg", menuBg.transform, Color.black);
        subBg.sprite = null;
        Rect(subBg.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, -180), new Vector2(1050, 180));
        var left = Node("LeftPanel", menu, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(-307.5f, 0), new Vector2(-645, 180));
        Layout<HorizontalLayoutGroup>(left, 15, TextAnchor.MiddleLeft);
        MenuButton(left, "CharacterButton", "main_01", "Name_Character");
        MenuButton(left, "EquipmentButton", "main_02", "Name_Equipment");
        MenuButton(left, "SkillButton", "main_03", "Name_Skill");
        var right = Node("RightPanel", menu, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(307.5f, 0), new Vector2(-645, 180));
        Layout<HorizontalLayoutGroup>(right, 15, TextAnchor.MiddleLeft);
        MenuButton(right, "MissionButton", "main_06", "Name_Mission");
        MenuButton(right, "ShopButton", "main_05", "Name_Shop");
        MenuButton(right, "ContentsButton", "main_07", "Name_Contents");
        var center = Node("CenterPanel", menu, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150, 150));
        var centerSpinePanel = Node("SpinePanel", center, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 52.5f), new Vector2(158, 162));
        var centerShadow = Img("Shadow", centerSpinePanel, new Color(1, 1, 1, 0.47f));
        centerShadow.sprite = LoadSprite("etc/shadow");
        centerShadow.type = Image.Type.Simple;
        Rect(centerShadow.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(-15, 45));
        var centerSpine = SpineGraphic(centerSpinePanel, "Assets/Resource/Spines/cooking/cooking_icon_SkeletonData.asset", "", "idle");
        centerSpine.rectTransform.localScale = Vector3.one * 0.225f;
        centerSpine.raycastTarget = true;
        centerSpine.gameObject.AddComponent<Button>();

        // ===== 하단 스킬 =====
        var skillGo = Node("UIInGameMainSkillPanel", safeArea, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 247.5f), new Vector2(780, 112.5f));
        var skillList = Node("SkillListPanel", skillGo, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-15, 0), new Vector2(-150, 0));
        Layout<HorizontalLayoutGroup>(skillList, 7.5f, TextAnchor.LowerCenter);
        for (int i = 0; i < 6; i++)
        {
            var slot = Node("UIInGameSkillButton", skillList, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(105, 105));
            var slotBg = SimpleFill("Bg", slot, "ui/grade/ui_grade_skill_1");
            SimpleFill("Border", slotBg.transform, "ui/grade/ui_grade_1_frame");
            slot.gameObject.AddComponent<Button>().targetGraphic = slotBg;
        }
        var skillButtons = Node("ButtonPanel", skillGo, new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 0.5f), Vector2.zero, new Vector2(90, 0));
        var vertical = Layout<VerticalLayoutGroup>(skillButtons, 7.5f, TextAnchor.LowerCenter);
        vertical.childControlWidth = vertical.childForceExpandWidth = true;
        SkillSideButton(skillButtons, "UIInGameSkillPresetButton", "1", out _);
        var autoButton = SkillSideButton(skillButtons, "UIInGameSkillAutoButton", "AUTO", out var autoText);
        var skill = skillGo.gameObject.AddComponent<UIInGameMainSkillPanel>();
        Bind(skill, ("autoButton", autoButton), ("autoText", autoText));

        return (profile, goods, stage, skill);
    }

    static UIInGameGoodsItem GoodsItem(Transform _parent, DataId _dataId, string _icon)
    {
        var item = Node("UIInGameGoodsItem", _parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(225, 60));
        var bg = SlicedFill("BgImage", item, "ui/common/ui_common_circle_002");
        bg.color = new Color(0.14f, 0.14f, 0.14f, 0.82f);
        var iconImage = SpriteImg("IconImage", item, $"icon/item/goods/{_icon}");
        Rect(iconImage.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(-22.5f, 0), new Vector2(45, 45));
        var value = Text("ValueText", item, "-", 22.5f, Color.white);
        value.alignment = TextAlignmentOptions.Right;
        value.enableAutoSizing = true;
        value.fontSizeMax = 22.5f;
        Rect(value.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(16.5f, 0), new Vector2(-57, 0));
        var goodsItem = item.gameObject.AddComponent<UIInGameGoodsItem>();
        var so = new SerializedObject(goodsItem);
        so.FindProperty("dataId").intValue = (int)_dataId;
        so.FindProperty("valueText").objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
        return goodsItem;
    }

    static void MenuButton(Transform _parent, string _name, string _icon, string _localizeKey)
    {
        var button = Node(_name, _parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(135, 135));
        var content = Node("Content", button, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var shadow = Img("Shadow", content, new Color(1, 1, 1, 0.47f));
        shadow.sprite = LoadSprite("etc/shadow");
        shadow.type = Image.Type.Simple;
        Rect(shadow.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(-45, 22.5f));
        var iconImage = SimpleFill("IconImage", content, $"ui/icon/{_icon}");
        content.gameObject.AddComponent<Button>().targetGraphic = iconImage;
        var nameText = Text("NameText", button, _localizeKey, 37.5f, Color.white);
        nameText.enableAutoSizing = true;
        nameText.fontSizeMax = 37.5f;
        Rect(nameText.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, -45), new Vector2(0, 75));
        var localize = nameText.gameObject.AddComponent<UILocalizeText>();
        var so = new SerializedObject(localize);
        so.FindProperty("localizeText").objectReferenceValue = nameText;
        so.FindProperty("localizeKey").stringValue = _localizeKey;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Button SkillSideButton(Transform _parent, string _name, string _label, out TMP_Text _text)
    {
        var bg = Img(_name, _parent, Color.white);
        bg.sprite = LoadSprite("ui/common/ui_common_square_023");
        bg.rectTransform.sizeDelta = new Vector2(0, 45);
        _text = Text("Text", bg.transform, _label, 23, Color.white);
        Stretch(_text.gameObject);
        return bg.gameObject.AddComponent<Button>();
    }

    static Transform Node(string _name, Transform _parent, Vector2 _anchorMin, Vector2 _anchorMax, Vector2 _pivot, Vector2 _pos, Vector2 _size)
    {
        var go = new GameObject(_name, typeof(RectTransform));
        go.transform.SetParent(_parent, false);
        Rect(go.GetComponent<RectTransform>(), _anchorMin, _anchorMax, _pivot, _pos, _size);
        return go.transform;
    }

    static void Rect(RectTransform _rt, Vector2 _anchorMin, Vector2 _anchorMax, Vector2 _pivot, Vector2 _pos, Vector2 _size)
    {
        _rt.anchorMin = _anchorMin;
        _rt.anchorMax = _anchorMax;
        _rt.pivot = _pivot;
        _rt.anchoredPosition = _pos;
        _rt.sizeDelta = _size;
    }

    static T Layout<T>(Transform _target, float _spacing, TextAnchor _alignment) where T : HorizontalOrVerticalLayoutGroup
    {
        var layout = _target.gameObject.AddComponent<T>();
        layout.spacing = _spacing;
        layout.childAlignment = _alignment;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        return layout;
    }

    // 원본 크기 스프라이트 (위치/크기는 호출 측에서 지정)
    static Image SpriteImg(string _name, Transform _parent, string _sprite)
    {
        var img = Img(_name, _parent, Color.white);
        img.sprite = LoadSprite(_sprite);
        img.type = Image.Type.Simple;
        img.raycastTarget = false;
        return img;
    }

    static Image SimpleFill(string _name, Transform _parent, string _sprite)
    {
        var img = SpriteImg(_name, _parent, _sprite);
        Stretch(img.gameObject);
        return img;
    }

    static Image SlicedFill(string _name, Transform _parent, string _sprite)
    {
        var img = SimpleFill(_name, _parent, _sprite);
        img.type = Image.Type.Sliced;
        return img;
    }

    static Image FilledFill(string _name, Transform _parent, string _sprite, Image.FillMethod _method)
    {
        var img = SimpleFill(_name, _parent, _sprite);
        img.type = Image.Type.Filled;
        img.fillMethod = _method;
        img.fillOrigin = 0;
        return img;
    }

    static SpriteRenderer MapSprite(string _name, Transform _parent, string _sprite, float _y, int _sortingOrder)
    {
        var renderer = new GameObject(_name).AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(_parent, false);
        renderer.transform.position = new Vector3(0, _y, 0);
        renderer.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
        renderer.sprite = LoadSprite(_sprite);
        renderer.sortingLayerName = "Background";
        renderer.sortingOrder = _sortingOrder;
        return renderer;
    }

    static T PanelRoot<T>(string _name, Transform _parent) where T : Component
    {
        var go = new GameObject(_name, typeof(RectTransform));
        go.transform.SetParent(_parent, false);
        Stretch(go);
        go.SetActive(false);
        return go.AddComponent<T>();
    }

    static Transform SafeAreaRoot(Transform _parent)
    {
        var go = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeArea));
        go.transform.SetParent(_parent, false);
        Stretch(go);
        return go.transform;
    }

    static Image LineImage(Transform _parent)
    {
        var line = Img("LineImage", _parent, Color.white);
        line.sprite = LoadSprite("ui/etc/ui_line");
        line.raycastTarget = false;
        Anchor(line.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(990, 45));
        return line;
    }

    // 토스트/전투력 공용 메시지 배경 : 위로 이동하며 사라짐
    static Image MessageBg(Transform _parent, string _sprite, float _duration, out UI_Tweener _tweener, out CanvasGroup _group)
    {
        var bg = Img("BgImage", _parent, new Color(1, 1, 1, 0.79f));
        bg.sprite = LoadSprite("ui/" + _sprite);
        bg.type = Image.Type.Simple;
        bg.raycastTarget = false;
        Place(bg.rectTransform, new Vector2(0, 375), new Vector2(900, 90));
        _tweener = Tweener(bg.gameObject, UI_Tweener.eTWEENTYPE.RectTransform, new Vector3(0, 375), new Vector3(0, 480), _duration);
        _group = bg.gameObject.AddComponent<CanvasGroup>();
        return bg;
    }

    static UI_Tweener Tweener(GameObject _go, UI_Tweener.eTWEENTYPE _type, Vector3 _from, Vector3 _to, float _duration)
    {
        var tweener = _go.AddComponent<UI_Tweener>();
        tweener.From = _from;
        tweener.To = _to;
        tweener.Duration = _duration;
        var so = new SerializedObject(tweener);
        so.FindProperty("_type").enumValueIndex = (int)_type;
        so.ApplyModifiedPropertiesWithoutUndo();
        return tweener;
    }

    // 알파 커브 : _holdTime 까지 유지 후 사라짐 (기존 값)
    static void SetFadeCurve(Object _target, float _holdTime)
    {
        var so = new SerializedObject(_target);
        so.FindProperty("animCurve").animationCurveValue = new AnimationCurve(new Keyframe(0, 0), new Keyframe(_holdTime, 0), new Keyframe(1, 1));
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Sprite LoadSprite(string _path)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resource/Textures/{_path}.png");
    }

    // 메인 캐릭터 기본 외형 (런타임에 MainCharacter.SetDefaultSkin 으로 조합). 0.45 = 기존 -0.3 x1.5, 좌우 반전
    static SkeletonGraphic CharacterGraphic(Transform _parent, string _animation)
    {
        var spine = SpineGraphic(_parent, MainCharacterSpinePath, "body/body_001", _animation);
        spine.name = "CharacterSpine";
        spine.rectTransform.localScale = new Vector3(-0.45f, 0.45f, 1f);
        return spine;
    }

    static SkeletonGraphic SpineGraphic(Transform _parent, string _dataPath, string _skin, string _animation)
    {
        var spine = SkeletonGraphic.NewSkeletonGraphicGameObject(AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(_dataPath), _parent,
            AssetDatabase.LoadAssetAtPath<Material>("Assets/Spine/Runtime/spine-unity/Materials/SkeletonGraphicTintBlack.mat"));
        spine.name = "Spine";
        spine.MeshGenerator.settings.tintBlack = true;
        spine.initialSkinName = _skin;
        spine.startingAnimation = _animation;
        spine.startingLoop = true;
        spine.allowMultipleCanvasRenderers = true;
        spine.raycastTarget = false;
        spine.Initialize(true);
        return spine;
    }

    static void BindArray(Object _target, string _field, params Object[] _values)
    {
        var so = new SerializedObject(_target);
        var prop = so.FindProperty(_field);
        prop.arraySize = _values.Length;
        for (int i = 0; i < _values.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = _values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SavePopup(GameObject _root)
    {
        foreach (var child in _root.GetComponentsInChildren<Transform>(true))
            child.gameObject.layer = UILayer;
        System.IO.Directory.CreateDirectory("Assets/Resources/Prefabs/Popup");
        PrefabUtility.SaveAsPrefabAsset(_root, $"Assets/Resources/Prefabs/Popup/{_root.name}.prefab");
        Object.DestroyImmediate(_root);
    }

    static void CreateTitleScene()
    {
        NewScene(out var canvas);

        var gm = new GameObject("GameManager").AddComponent<GameManager>();
        CreateSystemUI(gm);

        var root = new GameObject("UITitleScene", typeof(RectTransform));
        root.transform.SetParent(canvas.transform, false);
        Stretch(root);
        var ui = root.AddComponent<UITitleScene>();

        // 배경 : 화면을 꽉 채우도록 비율 유지 확대
        var bgImporter = (TextureImporter)AssetImporter.GetAtPath(TitleBgPath);
        bgImporter.textureType = TextureImporterType.Sprite;
        bgImporter.mipmapEnabled = false;
        bgImporter.SaveAndReimport();
        var bg = Img("BgImage", root.transform, Color.white);
        bg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(TitleBgPath);
        bg.type = Image.Type.Simple;
        bg.raycastTarget = false;
        var fitter = bg.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = bg.sprite.rect.width / bg.sprite.rect.height;

        // 로고
        var logoMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resource/Font/esamanru Medium Atlas Material_DeepBlack.mat");
        var logo = new GameObject("TitleLogo", typeof(RectTransform));
        logo.transform.SetParent(root.transform, false);
        Anchor(logo.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0, 470), new Vector2(1000, 300));
        var title = Text("TitleText", logo.transform, "기사단", 150, Color.white);
        Place(title.rectTransform, new Vector2(0, 60), new Vector2(1000, 180));
        title.fontStyle = FontStyles.Bold;
        title.fontSharedMaterial = logoMat;
        title.enableVertexGradient = true;
        title.colorGradient = new VertexGradient(Gold, Gold, DarkGold, DarkGold);
        var subTitle = Text("SubTitleText", logo.transform, "키 우 기", 70, Gold);
        Place(subTitle.rectTransform, new Vector2(0, -95), new Vector2(300, 90));
        subTitle.fontSharedMaterial = logoMat;
        for (int i = -1; i <= 1; i += 2)
        {
            var line = Img(i < 0 ? "LineLeft" : "LineRight", logo.transform, DarkGold);
            line.sprite = null;
            line.raycastTarget = false;
            Place(line.rectTransform, new Vector2(i * 270, -95), new Vector2(240, 3));
        }

        var safeArea = new GameObject("SafeArea", typeof(RectTransform));
        safeArea.transform.SetParent(root.transform, false);
        Stretch(safeArea);

        var version = Text("VersionText", safeArea.transform, "", 28, new Color(0.7f, 0.7f, 0.75f));
        version.alignment = TextAlignmentOptions.Left;
        Anchor(version.rectTransform, Vector2.zero, new Vector2(240, 45), new Vector2(400, 50));

        var loadingPanel = new GameObject("LoadingPanel", typeof(RectTransform));
        loadingPanel.transform.SetParent(safeArea.transform, false);
        Anchor(loadingPanel.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0, 170), new Vector2(800, 120));
        var loading = Text("LoadingText", loadingPanel.transform, "", 36, new Color(0.85f, 0.85f, 0.9f));
        Place(loading.rectTransform, new Vector2(0, 40), new Vector2(800, 60));
        var gaugeBg = Img("GaugeBgImage", loadingPanel.transform, new Color(0.06f, 0.05f, 0.08f, 0.85f));
        Place(gaugeBg.rectTransform, new Vector2(0, -20), new Vector2(800, 26));
        gaugeBg.gameObject.AddComponent<Outline>().effectColor = DarkGold;
        var gauge = Img("Gauge", gaugeBg.transform, new Color(0.62f, 0.36f, 0.9f));
        Stretch(gauge.gameObject);
        gauge.rectTransform.offsetMin = new Vector2(4, 4);
        gauge.rectTransform.offsetMax = new Vector2(-4, -4);
        gauge.type = Image.Type.Filled;
        gauge.fillMethod = Image.FillMethod.Horizontal;

        var touchTextGo = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resource/UI/Prefab/TouchText.prefab"), safeArea.transform);
        var touchText = touchTextGo.GetComponent<TMP_Text>();
        touchText.fontSize = 48;
        Anchor(touchText.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 170), new Vector2(800, 80));
        var touchKey = new SerializedObject(touchTextGo.GetComponent<UILocalizeText>());
        touchKey.FindProperty("localizeKey").stringValue = "Msg_TouchToStart";
        touchKey.ApplyModifiedPropertiesWithoutUndo();

        var touch = Img("TouchPanel", root.transform, new Color(0, 0, 0, 0));
        Stretch(touch.gameObject);
        var touchBtn = touch.gameObject.AddComponent<Button>();

        Bind(ui, ("versionText", version), ("loadingPanel", loadingPanel), ("loadingText", loading),
            ("gaugeBarImage", gauge), ("touchPanel", touchBtn), ("touchText", touchText));

        var tm = new GameObject("TitleManager").AddComponent<TitleManager>();
        Bind(tm, ("uiTitleScene", ui));

        SaveScene(TitleScenePath);
    }

    static void CreateLoadingScene()
    {
        NewScene(out var canvas);

        var bg = Img("Bg", canvas.transform, Color.black);
        bg.sprite = LoadSprite("ui/common/ui_common_square_001");
        bg.type = Image.Type.Simple;
        Stretch(bg.gameObject);
        var safeArea = SafeAreaRoot(canvas.transform);

        var spine = CharacterGraphic(safeArea, "move");
        Place(spine.rectTransform, new Vector2(0, -150), new Vector2(100, 100));

        var gaugeBg = Img("GaugeBar", safeArea, new Color(0.15f, 0.15f, 0.15f));
        Anchor(gaugeBg.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 130), new Vector2(900, 20));
        var gaugeFill = Img("Fill", gaugeBg.transform, new Color(0.62f, 0.36f, 0.9f));
        Stretch(gaugeFill.gameObject);
        gaugeFill.type = Image.Type.Filled;
        gaugeFill.fillMethod = Image.FillMethod.Horizontal;
        gaugeFill.fillAmount = 0f;
        LineImage(safeArea);

        var lm = new GameObject("LoadingManager").AddComponent<LoadingManager>();
        Bind(lm, ("gaugeBarImage", gaugeFill), ("characterSpine", spine));

        SaveScene(LoadingScenePath);
    }

    static void CreateInGameScene()
    {
        NewScene(out var canvas);
        var inGameManager = new GameObject("InGameManager").AddComponent<InGameManager>();

        var uiRoot = new GameObject("UIInGameScene", typeof(RectTransform));
        uiRoot.transform.SetParent(canvas.transform, false);
        Stretch(uiRoot);
        var uiInGameScene = uiRoot.AddComponent<UIInGameScene>();
        // 암전 (기존 프로젝트 UIInGameFadeInOutPanel 구성)
        var fadePanel = new GameObject("UIInGameFadeInOutPanel", typeof(RectTransform));
        fadePanel.transform.SetParent(uiRoot.transform, false);
        Stretch(fadePanel);
        var fade = Img("Fade", fadePanel.transform, new Color(0, 0, 0, 0));
        fade.sprite = null;
        fade.raycastTarget = false;
        Stretch(fade.gameObject);
        var fadeInOut = fadePanel.AddComponent<UIInGameFadeInOutPanel>();
        Bind(fadeInOut, ("fadeInOutImage", fade));
        var hud = CreateHud(uiRoot.transform);
        var defeat = Img("DefeatImage", uiRoot.transform, Color.white);
        defeat.sprite = LoadSprite("ui/etc/ui_etc_48");
        defeat.type = Image.Type.Simple;
        defeat.raycastTarget = false;
        Place(defeat.rectTransform, new Vector2(0, 150), new Vector2(768, 141));
        Bind(uiInGameScene, ("inGameFadeInOutPanel", fadeInOut), ("defeatImage", defeat.gameObject),
            ("profilePanel", hud.profile), ("goodsPanel", hud.goods), ("stagePanel", hud.stage), ("skillPanel", hud.skill));
        Bind(inGameManager, ("UIInGameScene", uiInGameScene));

        new GameObject("InGameBuffManager").AddComponent<InGameBuffManager>();
        var mapManager = new GameObject("InGameMapManager").AddComponent<InGameMapManager>();
        // 맵 (기존 길드 맵 배치 : 배율 1.2, 바닥 y -5, 위쪽 배경 y 8.2)
        // 맵 이미지는 실행 시 WorldData 로 교체 (배치는 기존 값 : 배율 1.2, 바닥 y -5, 위쪽 배경 y 8.2)
        var background = MapSprite("Background", mapManager.transform, "Bg/bg_guild_1_up", 8.2f, -10001);
        var middleground = MapSprite("Middleground", mapManager.transform, "Bg/bg_guild_1", -5f, -10000);
        Bind(mapManager, ("background", background), ("middleground", middleground));

        // 몬스터 스폰 구역 4개 (위치/크기는 실행 시 맵 크기로 계산)
        var spawnAreas = new Object[4];
        for (int i = 0; i < spawnAreas.Length; i++)
        {
            var area = new GameObject($"SpawnArea_{i}").AddComponent<BoxCollider2D>();
            area.transform.SetParent(mapManager.transform, false);
            area.isTrigger = true;
            spawnAreas[i] = area;
        }
        BindArray(mapManager, "spawnAreas", spawnAreas);

        // 카메라 추적
        var cameraManager = GameObject.FindWithTag("MainCamera").AddComponent<CameraManager>();
        Bind(cameraManager, ("mainCamera", cameraManager.GetComponent<Camera>()));
        Bind(inGameManager, ("CameraManager", cameraManager));
        new GameObject("InGameSkillManager").AddComponent<InGameSkillManager>();
        var cm = new GameObject("InGameCharacterManager").AddComponent<InGameCharacterManager>();
        var mainCharacter = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MainCharacterPrefabPath));
        cm.MainCharacter = mainCharacter.GetComponent<MainCharacter>();
        SaveScene(InGameScenePath);
    }

    // 공통 : 카메라, 이벤트시스템, 메인 캔버스, 팝업 캔버스
    // 기존 프로젝트 카메라 구성 : Main Camera(UI 레이어 제외) + UICamera(UI 레이어만, 메인 위에 덧그림)
    static void NewScene(out Canvas _canvas)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        int uiMask = 1 << UILayer;

        var cam = new GameObject("Main Camera").AddComponent<Camera>();
        cam.tag = "MainCamera";
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.cullingMask = ~uiMask;
        cam.depth = -1;
        cam.transform.position = new Vector3(0, 0, -10);
        cam.gameObject.AddComponent<AudioListener>();

        var uiCamera = new GameObject("UICamera").AddComponent<Camera>();
        uiCamera.orthographic = true;
        uiCamera.clearFlags = CameraClearFlags.Depth;
        uiCamera.cullingMask = uiMask;
        uiCamera.depth = 1;
        uiCamera.transform.position = new Vector3(0, 0, -10);

        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        // 이름은 기존 프로젝트와 동일 (PopupManager 가 SubCanvas 를 팝업 부모로 찾음)
        _canvas = NewCanvas("MainCanvas", 0, uiCamera);
        NewCanvas("SubCanvas", 100, uiCamera);
    }

    // 씬 저장 전 UI 오브젝트(RectTransform)를 UI 레이어로 (UICamera 만 그림)
    static void SaveScene(string _path)
    {
        foreach (var rect in Object.FindObjectsOfType<RectTransform>(true))
            rect.gameObject.layer = UILayer;
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), _path);
    }

    // _camera 가 없으면 오버레이 (씬 전환 후에도 유지되는 SystemCanvas)
    static Canvas NewCanvas(string _name, int _order, Camera _camera = null)
    {
        var go = new GameObject(_name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        if (_camera == null)
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        else
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _camera;
            canvas.planeDistance = 100;
            canvas.sortingLayerName = "UI";
        }
        canvas.sortingOrder = _order;
        // SkeletonGraphic TintBlack 에 필요한 정점 채널
        canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    static Image Img(string _name, Transform _parent, Color _color)
    {
        var go = new GameObject(_name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(_parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = uiSprite;
        img.type = Image.Type.Sliced;
        img.color = _color;
        return img;
    }

    static TMP_Text Text(string _name, Transform _parent, string _text, float _size, Color _color)
    {
        var go = new GameObject(_name, typeof(RectTransform));
        go.transform.SetParent(_parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = _text;
        tmp.fontSize = _size;
        tmp.color = _color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }

    static Button Btn(string _name, Transform _parent, string _label, Color _color, out TMP_Text _text)
    {
        var img = Img(_name, _parent, _color);
        var btn = img.gameObject.AddComponent<Button>();
        _text = Text("Text", img.transform, _label, 40, Color.white);
        Stretch(_text.gameObject);
        return btn;
    }

    static void Stretch(GameObject _go)
    {
        var rt = _go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static void Place(RectTransform _rt, Vector2 _pos, Vector2 _size)
    {
        _rt.anchoredPosition = _pos;
        _rt.sizeDelta = _size;
    }

    static void Anchor(RectTransform _rt, Vector2 _anchor, Vector2 _pos, Vector2 _size)
    {
        _rt.anchorMin = _rt.anchorMax = _anchor;
        Place(_rt, _pos, _size);
    }

    static void Bind(Object _target, params (string field, Object value)[] _fields)
    {
        var so = new SerializedObject(_target);
        foreach (var (field, value) in _fields)
            so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
