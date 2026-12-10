using System;
using UnityEngine;

// 피격 데미지 숫자. DamageTextManager 가 풀에서 꺼내 대상 위치에 띄움
public class UIDamageText : MonoBehaviour
{
    [SerializeField] UIDamageFont damageText = null;

    // 글자 1픽셀의 캔버스 크기 (폭 1080 화면에서 2픽셀). 아군이 맞은 숫자는 절반 크기
    const float PixelSize = 4f / 3f;
    const float MyCharacterScale = 0.5f;

    public const float TimeLength = 1.2f;
    const float FadeTime = 0.35f;
    const float MoveSpeed = 13f;
    // 등장 : 아래에서 튀어 오르며 잠깐 흰색
    const float PopTime = 0.1f;
    const float PopOffset = 8f;
    const float FlashTime = 0.05f;

    Vector3 targetPosition = Vector3.zero;
    RectTransform canvasRect = null;
    float curTime = 0f;
    DamageFontStyle style = DamageFontStyle.Normal;

    public Action<UIDamageText> OnComplete = null;

    // _isMyCharacter : 메인 캐릭터/소환수가 맞은 경우
    public void Setup(BigDouble _damage, Vector3 _targetPosition, RectTransform _canvasRect, bool _isMyCharacter)
    {
        targetPosition = _targetPosition;
        canvasRect = _canvasRect;

        style = _isMyCharacter ? DamageFontStyle.Critical : DamageFontStyle.Normal;
        damageText.transform.localScale = Vector3.one * (_isMyCharacter ? PixelSize * MyCharacterScale : PixelSize);
        damageText.SetText(GameUtils.GameUtils.ToCurrencyString(_damage), DamageFontStyle.Flash);
        curTime = 0f;
    }

    void LateUpdate()
    {
        transform.localPosition = GameUtils.GameUtils.WorldPointToCanvasPoint(targetPosition, canvasRect, Camera.main);

        if (curTime < FlashTime && curTime + Time.deltaTime >= FlashTime)
            damageText.SetStyle(style);

        curTime += Time.deltaTime;
        damageText.rectTransform.localPosition = Vector3.up * (curTime * MoveSpeed - PopOffset * Mathf.Max(0f, 1f - curTime / PopTime));
        damageText.canvasRenderer.SetAlpha(Mathf.Clamp01((TimeLength - curTime) / FadeTime));

        if (curTime >= TimeLength)
            OnComplete?.Invoke(this);
    }
}
