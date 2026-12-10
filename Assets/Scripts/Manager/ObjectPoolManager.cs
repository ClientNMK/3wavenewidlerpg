using System.Collections.Generic;
using UnityEngine;

// 프리팹 경로 : Resources/Prefabs/{path}/{key}
public class ObjectPoolManager : Singleton<ObjectPoolManager>
{
    Dictionary<string, GameObject> originObjects = new();
    Dictionary<string, Stack<GameObject>> pools = new();

    public T GetObject<T>(string _path, string _key = null) where T : Component
    {
        if (string.IsNullOrEmpty(_key))
            _key = typeof(T).Name;

        GameObject obj = null;
        if (pools.TryGetValue(_key, out Stack<GameObject> pool) && pool.Count > 0)
            obj = pool.Pop();
        else
        {
            if (!originObjects.TryGetValue(_key, out GameObject origin))
            {
                origin = Resources.Load<GameObject>($"Prefabs/{_path}/{_key}");
                originObjects.Add(_key, origin);
            }
            obj = Instantiate(origin);
            obj.name = _key;
        }

        obj.SetActive(true);
        return obj.GetComponent<T>();
    }

    public void ReturnObject(GameObject _obj)
    {
        _obj.SetActive(false);
        if (!pools.TryGetValue(_obj.name, out Stack<GameObject> pool))
        {
            pool = new Stack<GameObject>();
            pools.Add(_obj.name, pool);
        }
        pool.Push(_obj);
    }

    // 씬 전환 시 호출 (풀 오브젝트는 씬 오브젝트이므로 함께 파괴됨)
    public void Release()
    {
        pools.Clear();
    }
}
