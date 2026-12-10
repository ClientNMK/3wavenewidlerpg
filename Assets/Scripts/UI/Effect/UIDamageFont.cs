using UnityEngine;
using UnityEngine.UI;

// DamageFont 시트에서 글자 한 벌이 놓인 순서 (위에서부터)
public enum DamageFontStyle
{
    Normal,
    Critical,
    // 흰색. 숫자가 뜨는 순간에만 사용
    Flash,
}

// 데미지 폰트 시트(Resource/Font/DamageFont)의 글자를 이어 붙여 그림. 글자 1픽셀 = 1 유닛, 가운데 정렬
// 시트와 아래 표는 docs/mockups/ui/damage_font_export.py 로 생성
public class UIDamageFont : MaskableGraphic
{
    const string Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz.,!?:;'\"-+()0123456789/%*=_$만억조경해자양구간정재극";
    // 글자별 진행 폭 (Chars 순서)
    static readonly byte[] Advances = { 19, 19, 18, 19, 18, 18, 18, 21, 13, 17, 20, 17, 24, 20, 17, 18, 17, 18, 18, 18, 19, 18, 24, 20, 19, 19, 15, 16, 14, 17, 13, 17, 17, 16, 8, 14, 17, 9, 22, 16, 15, 16, 16, 14, 14, 11, 15, 15, 20, 16, 16, 15, 5, 7, 8, 15, 7, 7, 6, 12, 13, 15, 11, 11, 16, 12, 17, 17, 16, 17, 17, 16, 17, 17, 17, 21, 17, 15, 15, 17, 18, 17, 19, 18, 19, 19, 19, 18, 18, 18, 19, 18 };
    // 시트 한 칸 크기, 한 줄 칸 수, 글자 한 벌의 줄 수
    const int CellWidth = 28;
    const int CellHeight = 29;
    const int Columns = 10;
    const int Rows = 10;

    [SerializeField] Texture2D fontTexture = null;
    public override Texture mainTexture => fontTexture;

    string text = string.Empty;
    DamageFontStyle style = DamageFontStyle.Normal;

    public void SetText(string _text, DamageFontStyle _style)
    {
        text = _text;
        SetStyle(_style);
    }

    public void SetStyle(DamageFontStyle _style)
    {
        style = _style;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper _vh)
    {
        _vh.Clear();

        float x = 0f;
        foreach (char c in text)
            x -= Advances[Chars.IndexOf(c)] * 0.5f;

        float cellU = (float)CellWidth / fontTexture.width;
        float cellV = (float)CellHeight / fontTexture.height;
        foreach (char c in text)
        {
            int index = Chars.IndexOf(c);
            float u = index % Columns * cellU;
            float v = 1f - ((int)style * Rows + index / Columns) * cellV;

            int vert = _vh.currentVertCount;
            _vh.AddVert(new Vector3(x, -CellHeight * 0.5f), color, new Vector2(u, v - cellV));
            _vh.AddVert(new Vector3(x, CellHeight * 0.5f), color, new Vector2(u, v));
            _vh.AddVert(new Vector3(x + CellWidth, CellHeight * 0.5f), color, new Vector2(u + cellU, v));
            _vh.AddVert(new Vector3(x + CellWidth, -CellHeight * 0.5f), color, new Vector2(u + cellU, v - cellV));
            _vh.AddTriangle(vert, vert + 1, vert + 2);
            _vh.AddTriangle(vert + 2, vert + 3, vert);

            x += Advances[index];
        }
    }
}
