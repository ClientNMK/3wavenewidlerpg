using UnityEditor;
using UnityEngine;

// 기존 프로젝트(NightmareIdle)의 Layer / Sorting Layer 를 TagManager 에 넣음 (없는 것만 추가)
// 에디터가 켜진 채로 TagManager.asset 파일을 고치면 종료할 때 덮어써지므로 에디터 안에서 적용
public static class LayerSetup
{
    static readonly (int index, string name)[] Layers =
    {
        (6, "ForeUI"),
    };

    // uniqueID 는 기존 프로젝트 값 그대로 (기존 프리팹을 가져와도 참조 유지)
    static readonly (string name, uint id)[] SortingLayers =
    {
        ("Background", 1501909059),
        ("MIddleground", 2258789635),
        ("FieldBackUI", 1731064557),
        ("Character", 126468503),
        ("Effect", 2783622263),
        ("FieldForeUI", 1126380921),
        ("UI", 3088445765),
    };

    [InitializeOnLoadMethod]
    static void ApplyOnLoad()
    {
        EditorApplication.delayCall += () => Apply(false);
    }

    [MenuItem("Tools/Layer Setup")]
    static void ApplyFromMenu()
    {
        Apply(true);
    }

    static void Apply(bool _log)
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        bool changed = false;

        SerializedProperty layers = tagManager.FindProperty("layers");
        foreach (var (index, name) in Layers)
        {
            SerializedProperty layer = layers.GetArrayElementAtIndex(index);
            if (layer.stringValue == name)
                continue;
            layer.stringValue = name;
            changed = true;
        }

        SerializedProperty sortingLayers = tagManager.FindProperty("m_SortingLayers");
        foreach (var (name, id) in SortingLayers)
        {
            if (HasSortingLayer(sortingLayers, name))
                continue;
            sortingLayers.InsertArrayElementAtIndex(sortingLayers.arraySize);
            SerializedProperty sortingLayer = sortingLayers.GetArrayElementAtIndex(sortingLayers.arraySize - 1);
            sortingLayer.FindPropertyRelative("name").stringValue = name;
            sortingLayer.FindPropertyRelative("uniqueID").uintValue = id;
            sortingLayer.FindPropertyRelative("locked").intValue = 0;
            changed = true;
        }

        if (changed)
        {
            tagManager.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }
        if (changed || _log)
            Debug.Log(changed ? "[LayerSetup] Layer / Sorting Layer 적용" : "[LayerSetup] 이미 적용되어 있음");
    }

    static bool HasSortingLayer(SerializedProperty _sortingLayers, string _name)
    {
        for (int i = 0; i < _sortingLayers.arraySize; i++)
        {
            if (_sortingLayers.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == _name)
                return true;
        }
        return false;
    }
}
