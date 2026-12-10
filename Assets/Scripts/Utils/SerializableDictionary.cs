using System;
using System.Collections.Generic;
using UnityEngine;

// 인스펙터에 보이고 값을 고칠 수 있는 Dictionary (플레이 중 수치 조절용). 키 추가/삭제는 코드로만
[Serializable]
public class SerializableDictionary<TKey, TValue> : Dictionary<TKey, TValue>, ISerializationCallbackReceiver
{
    [Serializable]
    struct Entry
    {
        public TKey Key;
        public TValue Value;
    }

    [SerializeField] List<Entry> entries = new();

    public void OnBeforeSerialize()
    {
        entries.Clear();
        foreach (KeyValuePair<TKey, TValue> pair in this)
            entries.Add(new Entry { Key = pair.Key, Value = pair.Value });
    }

    public void OnAfterDeserialize()
    {
        Clear();
        foreach (Entry entry in entries)
            this[entry.Key] = entry.Value;
    }
}
