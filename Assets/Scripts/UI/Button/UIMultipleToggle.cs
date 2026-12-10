using System;
using UnityEngine;
using UnityEngine.UI;

// x1 / x10 / x100 / MAX : 한 번에 올릴 레벨 수 (MAX = int.MaxValue, 가진 재화로 되는 만큼)
public class UIMultipleToggle : MonoBehaviour
{
    static readonly int[] Counts = { 1, 10, 100, int.MaxValue };

    [SerializeField] Button[] buttons = null;
    [SerializeField] GameObject[] onObjects = null;

    public int Count { get; private set; } = 1;
    public Action OnChange = null;

    void Awake()
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            int idx = i;
            buttons[i].onClick.AddListener(() =>
            {
                Count = Counts[idx];
                for (int j = 0; j < onObjects.Length; j++)
                    onObjects[j].SetActive(j == idx);
                OnChange?.Invoke();
            });
        }
    }
}
