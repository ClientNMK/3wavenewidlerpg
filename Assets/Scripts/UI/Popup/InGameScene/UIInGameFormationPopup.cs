using UnityEngine;
using UnityEngine.UI;

// 편성 : 스킬 / 소환수 탭. 영웅 탭은 잠금 (누르면 토스트)
public class UIInGameFormationPopup : UIInGameTabPopup
{
    [SerializeField] Button heroTabButton = null;

    public override void Init()
    {
        base.Init();
        heroTabButton.onClick.AddListener(() => GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_HeroComingSoon")));
    }
}
