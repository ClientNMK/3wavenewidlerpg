using UnityEngine;
using UnityEngine.UI;

// PVP 전투 화면 (시안 D2) : 오른쪽 위 상대 카드, 왼쪽 아래 내 카드와 기권 버튼. 하단 스킬 줄(AUTO)은 원래 패널 그대로 (UIInGameScene.SetPvpMode)
public class UIInGamePvpPanel : UIPanel
{
    [SerializeField] UIInGamePvpCard enemyCard = null;
    [SerializeField] UIInGamePvpCard myCard = null;
    [SerializeField] Button forfeitButton = null;

    public override void Init()
    {
        base.Init();
        forfeitButton.onClick.AddListener(OnClickForfeit);
    }

    // 양쪽 진영을 세우고 상대 스킬을 장착한 뒤
    public void Setup(CharacterBase _enemyKnight)
    {
        base.Setup();
        BackendPvp pvp = BackendManager.Instance.BackendPvp;
        enemyCard.Setup(pvp.Enemy, _enemyKnight);
        myCard.Setup(pvp.MyData, InGameCharacterManager.Instance.MainCharacter);
    }

    // 기존 확인 팝업으로 한 번 더 묻고 패배 처리
    void OnClickForfeit()
    {
        StringManager stringManager = StringManager.Instance;
        PopupManager.Instance.ShowPopup<UIConfirmPopup>().Setup(stringManager.GetStringText("Name_PvpForfeit"), stringManager.GetStringText("Msg_PvpForfeit"))
            .SetCancel(stringManager.GetStringText("Name_Cancel"))
            .SetConfirm(stringManager.GetStringText("Name_PvpForfeit"), () => ((InGameController_Pvp)InGameManager.Instance.CurController).Forfeit());
    }
}
