using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// 버튼 타격감 : 누르면 바로 작아지고, 떼면 튕기듯 살짝 커졌다 돌아옴 (스프링). 꾹 누르기 반복마다 Punch
[RequireComponent(typeof(Button))]
public class UIButtonScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    const float PressScale = 0.9f;
    const float PunchScale = 0.84f;
    // 스프링 세기·감쇠, 뗄 때 튕기는 속도 (최대 약 1.065배)
    const float Stiffness = 700f;
    const float Damping = 18f;
    const float ReleaseKick = 4f;

    Button button = null;
    bool isPressed = false;
    float scale = 1f;
    float velocity = 0f;

    void Awake() => button = GetComponent<Button>();

    void OnDisable()
    {
        isPressed = false;
        scale = 1f;
        velocity = 0f;
        transform.localScale = Vector3.one;
    }

    public void OnPointerDown(PointerEventData _eventData)
    {
        if (!button.interactable)
            return;

        isPressed = true;
        scale = PressScale;
        velocity = 0f;
    }

    public void OnPointerUp(PointerEventData _eventData)
    {
        if (!isPressed)
            return;

        isPressed = false;
        velocity = ReleaseKick;
    }

    public void Punch()
    {
        scale = PunchScale;
        velocity = 0f;
    }

    void Update()
    {
        float target = isPressed ? PressScale : 1f;
        if (scale == target && velocity == 0f)
            return;

        float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
        velocity += ((target - scale) * Stiffness - velocity * Damping) * deltaTime;
        scale += velocity * deltaTime;
        if (Mathf.Abs(target - scale) < 0.001f && Mathf.Abs(velocity) < 0.01f)
        {
            scale = target;
            velocity = 0f;
        }
        transform.localScale = Vector3.one * scale;
    }
}
