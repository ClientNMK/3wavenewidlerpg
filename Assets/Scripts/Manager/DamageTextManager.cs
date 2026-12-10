using System.Collections.Generic;
using UnityEngine;

// 데미지 텍스트 프리팹 : Resources/Prefabs/Effect/UIDamageText. 인게임 DamageTextCanvas(FieldForeCanvas) 아래에 띄움
public class DamageTextManager : Singleton<DamageTextManager>
{
    // 같은 대상이 맞을 때마다 한 줄씩 위로 쌓아서 표시 (8단). 앞 숫자가 사라질 때까지 안 맞으면 첫 줄부터
    const float StackHeight = 0.25f;
    const int StackCount = 8;
    const string ShowKey = "ShowDamageText";

    // 대상별 마지막 줄과 표시 시각
    Dictionary<CharacterBase, (int Line, float Time)> stacks = new();
    bool? isShow = null;

    // 설정 : 데미지 숫자 표시
    public bool IsShow
    {
        get => isShow ??= PlayerPrefs.GetInt(ShowKey, 1) == 1;
        set { isShow = value; PlayerPrefs.SetInt(ShowKey, value ? 1 : 0); }
    }

    public void ShowDamageText(BigDouble _damage, CharacterBase _target)
    {
        if (!IsShow)
            return;

        int line = 0;
        if (stacks.TryGetValue(_target, out (int Line, float Time) stack) && Time.time - stack.Time < UIDamageText.TimeLength)
            line = (stack.Line + 1) % StackCount;
        stacks[_target] = (line, Time.time);

        Vector3 position = _target.Bone_HeadTr.position + Vector3.up * (line * StackHeight);

        Canvas canvas = InGameManager.Instance.DamageTextCanvas;
        UIDamageText damageText = ObjectPoolManager.Instance.GetObject<UIDamageText>("Effect");
        damageText.transform.SetParent(canvas.transform, false);
        damageText.OnComplete = Release;
        damageText.Setup(_damage, position, (RectTransform)canvas.transform, _target.CharacterType != CharacterType.Monster);
    }

    void Release(UIDamageText _damageText)
    {
        _damageText.OnComplete = null;
        ObjectPoolManager.Instance.ReturnObject(_damageText.gameObject);
    }
}
