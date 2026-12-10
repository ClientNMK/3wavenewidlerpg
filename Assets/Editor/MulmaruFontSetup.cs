using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using TMPro;

// 물마루 TMP 폰트 에셋 생성 + esamanru 언더레이(아웃라인) 프리셋 복제 + TMP 기본 폰트 지정. 1회 실행
public static class MulmaruFontSetup
{
    const string Dir = "Assets/Resource/Font/";
    static readonly string[] Presets = { "Black", "Brown", "DeepBlack", "Red", "Yellow" };

    [MenuItem("Tools/Create Mulmaru Font")]
    static void Create()
    {
        Font font = AssetDatabase.LoadAssetAtPath<Font>(Dir + "Mulmaru.ttf");
        // 원본 12px 의 8배로 샘플링, 나머지는 esamanru 와 동일 (동적, 2048, 패딩 9)
        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(font, 96, 9, GlyphRenderMode.SDFAA, 2048, 2048);
        fontAsset.name = "Mulmaru SDF";
        AssetDatabase.CreateAsset(fontAsset, Dir + "Mulmaru SDF.asset");

        Texture2D atlas = fontAsset.atlasTexture;
        atlas.name = "Mulmaru Atlas";
        AssetDatabase.AddObjectToAsset(atlas, fontAsset);

        Material material = fontAsset.material;
        material.name = "Mulmaru Atlas Material";
        material.shader = Shader.Find("TextMeshPro/Distance Field");
        AssetDatabase.AddObjectToAsset(material, fontAsset);

        foreach (string preset in Presets)
        {
            Material src = AssetDatabase.LoadAssetAtPath<Material>(Dir + $"esamanru Medium Atlas Material_{preset}.mat");
            Material copy = new Material(src) { name = $"Mulmaru Atlas Material_{preset}" };
            copy.SetTexture(ShaderUtilities.ID_MainTex, atlas);
            AssetDatabase.CreateAsset(copy, Dir + copy.name + ".mat");
        }

        // TMP 생성 시 기본 폰트
        SerializedObject settings = new SerializedObject(TMP_Settings.instance);
        settings.FindProperty("m_defaultFontAsset").objectReferenceValue = fontAsset;
        settings.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
    }
}
