using UnityEngine;
using UnityEngine.EventSystems;

// 화면을 누른 자리에 나타나는 조이스틱. 화면 전체 크기의 투명 Image 에 붙이고 HUD 보다 뒤에 둠
public class JoystickController : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler
{
    // 이보다 덜 밀면 조작으로 보지 않음
    const float DeadZone = 0.1f;

    [SerializeField] RectTransform background = null;
    // 입력 방향으로 회전
    [SerializeField] RectTransform angleImage = null;
    [SerializeField] RectTransform stick = null;

    // 크기 0~1
    public Vector2 InputDirection { get; private set; } = Vector2.zero;
    public bool IsDrag => InputDirection.magnitude > DeadZone;

    void Awake()
    {
        background.gameObject.SetActive(false);
    }

    public void OnPointerDown(PointerEventData _eventData)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, _eventData.position, _eventData.pressEventCamera, out Vector2 position);
        background.localPosition = position;
        background.gameObject.SetActive(true);
        OnDrag(_eventData);
    }

    public void OnDrag(PointerEventData _eventData)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(background, _eventData.position, _eventData.pressEventCamera, out Vector2 position);
        float radius = background.sizeDelta.x * 0.5f;
        InputDirection = Vector2.ClampMagnitude(position / radius, 1f);
        stick.anchoredPosition = InputDirection * radius;
        angleImage.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(InputDirection.y, InputDirection.x) * Mathf.Rad2Deg);
    }

    public void OnPointerUp(PointerEventData _eventData)
    {
        background.gameObject.SetActive(false);
        InputDirection = Vector2.zero;
    }
}
