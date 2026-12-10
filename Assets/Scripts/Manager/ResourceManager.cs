using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;

// 아틀라스 경로 : Resources/Atlas/{AtlasType}
public enum AtlasType
{
    UI = 1,
    Icon,
    Bg,
}

public class ResourceManager : Singleton<ResourceManager>
{
    Dictionary<AtlasType, SpriteAtlas> atlases = new();
    Dictionary<string, Sprite> sprites = new();

    public Sprite GetSprite(AtlasType _atlasType, string _spriteName)
    {
        string key = $"{_atlasType}/{_spriteName}";
        if (sprites.TryGetValue(key, out Sprite sprite))
            return sprite;

        if (!atlases.TryGetValue(_atlasType, out SpriteAtlas atlas))
        {
            atlas = Resources.Load<SpriteAtlas>($"Atlas/{_atlasType}");
            atlases.Add(_atlasType, atlas);
        }

        sprite = atlas.GetSprite(_spriteName);
        sprites.Add(key, sprite);
        return sprite;
    }

    public T Load<T>(string _path) where T : Object
    {
        return Resources.Load<T>(_path);
    }
}
