using UnityEngine;

// 체력바 프리팹 : Resources/Prefabs/Effect/UIHPBar. 인게임 HpBarCanvas(FieldBackCanvas) 아래에 붙임
public class HpBarManager : Singleton<HpBarManager>
{
    public UIHPBar ShowHpBar(CharacterBase _character)
    {
        Canvas canvas = InGameManager.Instance.HpBarCanvas;
        UIHPBar hpBar = ObjectPoolManager.Instance.GetObject<UIHPBar>("Effect");
        hpBar.transform.SetParent(canvas.transform, false);
        hpBar.Setup(_character.Bone_HpTr, (RectTransform)canvas.transform, _character.Team == Team.Player);
        hpBar.SetGauge(_character.Hp, _character.MaxHp);
        return hpBar;
    }

    public void Release(UIHPBar _hpBar)
    {
        ObjectPoolManager.Instance.ReturnObject(_hpBar.gameObject);
    }
}
