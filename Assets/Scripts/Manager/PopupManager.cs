using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// 팝업 프리팹 경로 : Resources/Prefabs/Popup/{클래스명}
public class PopupManager : Singleton<PopupManager>
{
    const int BaseSortingOrder = 100;
    // 메인 메뉴 캔버스(InGameScene UIInGameMainMenuButtonPanel)는 102 : 그 아래는 블러 없는 메인 메뉴 팝업(+1 연출 캔버스 포함)만
    const int BlurSortingOrder = 103;
    // 뒤 화면 흐림 : (축소 배율, 샘플 간격) 순서로 반복
    static readonly (int scale, float offset)[] BlurSteps = { (2, 1f), (4, 1f), (8, 1.5f), (8, 2.5f) };
    static readonly Color BlurColor = new(0.5f, 0.5f, 0.55f);
    Material blurMaterial = null;

    public List<UIPopup> OpenedPopupList = new();
    List<UIPopup> closedPopupList = new();

    public T ShowPopup<T>(string _popupName = null) where T : UIPopup
    {
        if (string.IsNullOrEmpty(_popupName))
            _popupName = typeof(T).Name;

        if (OpenedPopupList.Exists(x => x.PopupName == _popupName))
            return null;

        T popup = closedPopupList.Find(x => x.PopupName == _popupName) as T;
        GameObject prefab = popup == null ? Resources.Load<GameObject>("Prefabs/Popup/" + _popupName) : null;
        // 새 팝업이 켜지기 전 화면
        RenderTexture blurTexture = (popup != null ? popup : prefab.GetComponent<T>()).IsBlur ? CaptureBlur() : null;
        if (popup != null)
            closedPopupList.Remove(popup);
        else
        {
            popup = Instantiate(prefab, Root).GetComponent<T>();
            popup.name = popup.PopupName = _popupName;
        }

        popup.transform.SetParent(Root, false);
        SetCanvas(popup, (popup.IsBlur ? BlurSortingOrder : BaseSortingOrder) + OpenedPopupList.Count);
        if (blurTexture != null)
            SetBlur(popup, blurTexture);
        OpenedPopupList.Add(popup);
        popup.ShowPopup();
        SoundManager.Instance.SetSFX(SFXPlayType.InGame, false);
        return popup;
    }

    public void ClosePopup(UIPopup _popup)
    {
        if (!OpenedPopupList.Remove(_popup))
            return;

        closedPopupList.Add(_popup);
        _popup.ClosePopup();
        if (OpenedPopupList.Count == 0)
            SoundManager.Instance.SetSFX(SFXPlayType.InGame, true);
    }

    // 최상단 팝업 닫기
    public void ClosePopup()
    {
        if (OpenedPopupList.Count > 0)
            ClosePopup(OpenedPopupList[OpenedPopupList.Count - 1]);
    }

    public void CloseAllPopup()
    {
        for (int i = OpenedPopupList.Count - 1; i >= 0; i--)
            ClosePopup(OpenedPopupList[i]);
    }

    public T GetOpenedPopup<T>() where T : UIPopup
    {
        return OpenedPopupList.Find(x => x is T) as T;
    }

    public void OnClickBackButton()
    {
        if (OpenedPopupList.Count > 0)
            OpenedPopupList[OpenedPopupList.Count - 1].OnClickBackButton();
    }

    // 씬 전환 시 호출 (팝업은 씬 오브젝트이므로 함께 파괴됨)
    public void ReleaseAllPopup()
    {
        OpenedPopupList.Clear();
        closedPopupList.Clear();
        SoundManager.Instance.SetSFX(SFXPlayType.InGame, true);
    }

    void SetCanvas(UIPopup _popup, int _sortingOrder)
    {
        Canvas canvas = GameUtils.GameUtils.GetOrAddComponent<Canvas>(_popup.gameObject);
        canvas.overrideSorting = true;
        canvas.sortingLayerName = "UI";
        canvas.sortingOrder = _sortingOrder;
        // SkeletonGraphic TintBlack 에 필요한 정점 채널
        canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2;
        GameUtils.GameUtils.GetOrAddComponent<GraphicRaycaster>(_popup.gameObject);
    }

    // 켜진 카메라를 깊이 순서로 다시 그려 화면을 찍고 줄여 가며 흐림
    RenderTexture CaptureBlur()
    {
        if (blurMaterial == null)
            blurMaterial = new Material(Shader.Find("Hidden/PopupBlur"));

        RenderTexture texture = RenderTexture.GetTemporary(Screen.width, Screen.height, 24);
        foreach (Camera camera in Camera.allCameras.OrderBy(x => x.depth))
        {
            camera.targetTexture = texture;
            camera.Render();
            camera.targetTexture = null;
        }
        foreach ((int scale, float offset) in BlurSteps)
        {
            RenderTexture next = RenderTexture.GetTemporary(Screen.width / scale, Screen.height / scale, 0);
            blurMaterial.SetFloat("_Offset", offset);
            Graphics.Blit(texture, next, blurMaterial);
            RenderTexture.ReleaseTemporary(texture);
            texture = next;
        }
        return texture;
    }

    // 팝업 루트 RawImage 에 깔기 (팝업마다 RenderTexture 하나를 다시 씀, 씬 전환 때 팝업과 함께 정리됨)
    void SetBlur(UIPopup _popup, RenderTexture _texture)
    {
        RawImage blurImage = GameUtils.GameUtils.GetOrAddComponent<RawImage>(_popup.gameObject);
        if (blurImage.texture == null)
        {
            blurImage.color = BlurColor;
            blurImage.raycastTarget = false;
        }
        SetBlur(blurImage, _texture);
    }

    // 팝업 밖 UI(작은 로딩)용 : 지금 화면을 흐려 깔기. 색·입력 막기는 그 RawImage 설정 그대로
    public void SetBlur(RawImage _image) => SetBlur(_image, CaptureBlur());

    void SetBlur(RawImage _image, RenderTexture _texture)
    {
        if (_image.texture == null)
            _image.texture = new RenderTexture(_texture.width, _texture.height, 0);
        Graphics.Blit(_texture, (RenderTexture)_image.texture);
        RenderTexture.ReleaseTemporary(_texture);
    }

    // 각 씬의 팝업 부모 캔버스 (씬 전환 시 파괴되면 다시 찾음)
    Transform root = null;
    Transform Root
    {
        get
        {
            if (root == null)
                root = GameObject.Find("SubCanvas").transform;
            return root;
        }
    }
}
