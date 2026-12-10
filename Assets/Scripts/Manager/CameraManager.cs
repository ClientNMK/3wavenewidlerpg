using System;
using UnityEngine;

// 메인 캐릭터 추적. 화면이 맵 밖으로 나가지 않음. 보스 도전 시작 연출 : 몬스터 쪽을 조금 가까이 비추고 있다가 메인 캐릭터까지 이동하며 원래 크기로
public class CameraManager : MonoBehaviour
{
    const float IntroSize = 8f;
    const float IntroMoveTime = 1.2f;

    [SerializeField] Camera mainCamera = null;
    [SerializeField] float cameraOrthographicSize = 10f;
    [SerializeField] Vector3 offset = new Vector3(0, 0, -10);
    [SerializeField] float smoothTime = 0.25f;

    Transform target = null;
    Vector3 currentVelocity = Vector3.zero;
    Bounds mapBounds;

    // 연출 중이면 추적 안 함. MoveIntro 전까지 introPosition 에 멈춰 있음
    bool isIntro = false;
    bool isIntroMove = false;
    float introTime = 0f;
    Vector3 introPosition = Vector3.zero;
    Action onIntroComplete = null;

    public void Setup(Transform _target, Bounds _mapBounds)
    {
        target = _target;
        mapBounds = _mapBounds;
        mainCamera.orthographicSize = cameraOrthographicSize;
    }

    public void HoldIntro(Vector3 _position)
    {
        isIntro = true;
        isIntroMove = false;
        introPosition = _position;
        mainCamera.orthographicSize = IntroSize;
        mainCamera.transform.position = Clamp(_position + offset);
    }

    public void MoveIntro(Action _onComplete)
    {
        isIntroMove = true;
        introTime = 0f;
        onIntroComplete = _onComplete;
    }

    void LateUpdate()
    {
        if (target == null)
            return;

        if (isIntro)
        {
            if (!isIntroMove)
                return;

            introTime += Time.deltaTime;
            float rate = Mathf.SmoothStep(0f, 1f, introTime / IntroMoveTime);
            mainCamera.orthographicSize = Mathf.Lerp(IntroSize, cameraOrthographicSize, rate);
            mainCamera.transform.position = Clamp(Vector3.Lerp(introPosition, target.position, rate) + offset);
            if (introTime < IntroMoveTime)
                return;

            isIntro = false;
            onIntroComplete();
            return;
        }

        mainCamera.transform.position = Clamp(Vector3.SmoothDamp(mainCamera.transform.position, target.position + offset, ref currentVelocity, smoothTime));
    }

    // 지금 크기로 맵 안에. 화면보다 좁은 축은 가운데 고정
    Vector3 Clamp(Vector3 _position)
    {
        Vector2 halfView = new Vector2(mainCamera.orthographicSize * mainCamera.aspect, mainCamera.orthographicSize);
        Vector2 min = (Vector2)mapBounds.min + halfView;
        Vector2 max = (Vector2)mapBounds.max - halfView;
        _position.x = min.x > max.x ? mapBounds.center.x : Mathf.Clamp(_position.x, min.x, max.x);
        _position.y = min.y > max.y ? mapBounds.center.y : Mathf.Clamp(_position.y, min.y, max.y);
        return _position;
    }
}
