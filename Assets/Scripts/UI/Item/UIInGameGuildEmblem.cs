using UnityEngine;
using UnityEngine.UI;

// 길드 깃발 : 길드 색으로 칠한 깃발 천 + 금장식(색 없음) + 상징. 깃발 종류마다 천·장식 스프라이트 한 쌍
public class UIInGameGuildEmblem : MonoBehaviour
{
    public static readonly Color[] Colors = { new(0.35f, 0.27f, 0.75f), new(0.75f, 0.2f, 0.2f), new(0.24f, 0.55f, 0.47f), new(0.78f, 0.47f, 0.16f), new(0.25f, 0.45f, 0.8f), new(0.42f, 0.42f, 0.48f) };

    [SerializeField] Image flagImage = null;
    [SerializeField] Image trimImage = null;
    [SerializeField] Image symbolImage = null;
    // 깃발 종류 순서 (천, 장식)
    [SerializeField] Sprite[] flagSprites = null;
    [SerializeField] Sprite[] trimSprites = null;
    [SerializeField] Sprite[] symbolSprites = null;

    public void Setup(int _flag, int _symbol, int _color)
    {
        flagImage.sprite = flagSprites[_flag];
        flagImage.color = Colors[_color];
        trimImage.sprite = trimSprites[_flag];
        symbolImage.sprite = symbolSprites[_symbol];
    }
}
