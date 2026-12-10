using UnityEngine;

// 터치 이펙트/클릭음, 안드로이드 뒤로가기
public class InputManager : MonoBehaviour
{
    // 시스템 로딩 중에는 뒤로가기 무시
    public bool bCantClose = false;
    [SerializeField] UIEffect_Touch touchEffect = null;

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            touchEffect.ShowEffect(Input.mousePosition);
            SoundManager.Instance.PlaySFX(SFXType.Click);
        }

        if (!Input.GetKeyDown(KeyCode.Escape) || bCantClose)
            return;

        // 열린 팝업 닫기, 없으면 종료 확인
        if (PopupManager.Instance.OpenedPopupList.Count > 0)
            PopupManager.Instance.OnClickBackButton();
        else
            PopupManager.Instance.ShowPopup<UIConfirmPopup>()
                .Setup(null, "게임을 종료하시겠습니까?")
                .SetCancel(null)
                .SetConfirm("종료", GameManager.Instance.QuitGame);
    }
}
