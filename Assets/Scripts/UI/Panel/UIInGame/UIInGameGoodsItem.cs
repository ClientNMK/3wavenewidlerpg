using UnityEngine;
using TMPro;
using GameUtils;

// 재화 1종 표시 (아이콘은 프리팹에 지정). 증감할 때마다 변화량이 값 아래에서 내려가며 사라짐
public class UIInGameGoodsItem : MonoBehaviour
{
    const float EffectTime = 0.8f;
    const float EffectMoveY = 16f;
    static readonly Color GainColor = new Color(0.62f, 1f, 0.68f);
    static readonly Color UseColor = new Color(1f, 0.45f, 0.45f);

    [SerializeField] DataId dataId = DataId.Gold;
    [SerializeField] TMP_Text valueText = null;
    [SerializeField] TMP_Text effectText = null;

    Vector2 effectPos;
    float effectTime = 0f;

    void Awake()
    {
        effectPos = effectText.rectTransform.anchoredPosition;
        effectText.gameObject.SetActive(false);
    }

    public void Setup()
    {
        ItemManager.Instance.OnAddItem -= HandleAddItem;
        ItemManager.Instance.OnAddItem += HandleAddItem;
        Refresh();
    }

    void HandleAddItem(ItemData _itemData, double _addValue)
    {
        if (_itemData.Data_Id != (int)dataId)
            return;

        Refresh();
        // 연출 중 다시 증감하면 새 변화량으로 처음부터
        effectText.text = $"{(_addValue > 0 ? "+" : "-")}{System.Math.Abs(_addValue).ToCurrencyString()}";
        effectText.color = _addValue > 0 ? GainColor : UseColor;
        effectText.gameObject.SetActive(true);
        effectTime = EffectTime;
    }

    void Refresh()
    {
        valueText.text = ItemManager.Instance.GetItemCount((int)dataId).ToCurrencyString();
    }

    void Update()
    {
        if (effectTime <= 0f)
            return;

        effectTime -= Time.deltaTime;
        float rate = 1f - Mathf.Clamp01(effectTime / EffectTime);
        effectText.rectTransform.anchoredPosition = effectPos + Vector2.down * (EffectMoveY * rate);
        effectText.alpha = 1f - rate * rate;
        effectText.gameObject.SetActive(effectTime > 0f);
    }

    void OnDestroy()
    {
        if (!ItemManager.IsDestroyed)
            ItemManager.Instance.OnAddItem -= HandleAddItem;
    }
}
