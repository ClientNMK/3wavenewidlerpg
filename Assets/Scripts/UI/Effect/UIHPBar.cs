using UnityEngine;
using UnityEngine.UI;

// 캐릭터 머리 위 체력바. HpBarManager 가 풀에서 꺼내 대상 위치를 따라감
public class UIHPBar : MonoBehaviour
{
    [SerializeField] Image gaugeImage = null;
    // 깎인 체력이 천천히 줄어드는 연출
    [SerializeField] Image gaugeBackImage = null;

    [SerializeField] Sprite mainCharacterSprite = null;
    [SerializeField] Sprite monsterSprite = null;

    Transform target = null;
    RectTransform canvasRect = null;

    // 우리 팀(메인 캐릭터·소환수)은 mainCharacterSprite
    public void Setup(Transform _target, RectTransform _canvasRect, bool _isPlayerTeam)
    {
        target = _target;
        canvasRect = _canvasRect;
        gaugeImage.sprite = _isPlayerTeam ? mainCharacterSprite : monsterSprite;
        gaugeImage.fillAmount = 1f;
        gaugeBackImage.fillAmount = 1f;
        UpdatePosition();
    }

    public void SetGauge(BigDouble _curHp, BigDouble _maxHp)
    {
        gaugeImage.fillAmount = Mathf.Clamp01((float)BigDouble.DivideToDouble(_curHp, _maxHp));
    }

    void UpdatePosition()
    {
        transform.localPosition = GameUtils.GameUtils.WorldPointToCanvasPoint(target.position + Vector3.down * 0.2f, canvasRect, Camera.main);
    }

    void LateUpdate()
    {
        UpdatePosition();
        gaugeBackImage.fillAmount = Mathf.Lerp(gaugeBackImage.fillAmount, gaugeImage.fillAmount, 0.1f);
    }
}
