using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 서버 대기 : 흐린 화면 위에서 마름모가 차례로 깜빡임
public class UISystemSmallLoadingPanel : UIPanel
{
    const float PulseSpeed = 5f;
    const float PulseGap = 0.9f;

    [SerializeField] Image[] dots = null;
    [SerializeField] RawImage blurImage = null;

    void Update()
    {
        for (int i = 0; i < dots.Length; i++)
            dots[i].color = new Color(1f, 1f, 1f, 0.3f + 0.7f * Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * PulseSpeed - i * PulseGap)));
    }

    public override void ShowPanel()
    {
        //var weaponData = DataManager.Instance.EquipmentData.Datas.Find(x => x.EquipItemType == EquipItemType.Weapon && x.Data_Id == 1001);

        //var armorData = DataManager.Instance.EquipmentData.Datas.Find(x => x.EquipItemType == EquipItemType.Armor && x.Data_Id == 2001);

        //var helmetData = DataManager.Instance.EquipmentData.Datas.Find(x => x.EquipItemType == EquipItemType.Helmet && x.Data_Id == 3001);

        //var skeleton = spines[0].Skeleton;
        //var skin = new Spine.Skin("new-character");
        //if (skeleton.Data.FindSkin(weaponData.Skin_Name) != null)
        //    skin.AddSkin(skeleton.Data.FindSkin(weaponData.Skin_Name));
        //if (skeleton.Data.FindSkin(armorData.Skin_Name) != null)
        //    skin.AddSkin(skeleton.Data.FindSkin(armorData.Skin_Name));
        //if (skeleton.Data.FindSkin(helmetData.Skin_Name) != null)
        //    skin.AddSkin(skeleton.Data.FindSkin(helmetData.Skin_Name));

        //spines[0].Skeleton.SetSkin(skin);
        //spines[0].Skeleton.SetSlotsToSetupPose();

        //int randIdx = GameUtils.GameUtils.GetRandomRange(0, tipKeys.Length);
        //if (randIdx < 0 || randIdx >= tipKeys.Length)
        //    return;

        //if (tipTexts != null)
        //    tipTexts[0].text = StringManager.Instance.GetStringText(tipKeys[randIdx]);

        // 켜지기 전 화면 (이미 켜져 있으면 자기까지 찍혀서 그대로 둠)
        if (!gameObject.activeSelf)
            PopupManager.Instance.SetBlur(blurImage);
        base.ShowPanel();
    }
}
