using System.Collections;
using UnityEngine;

// 보스 스테이지 클리어 보상 : 아무 데나 누르면 닫히고, 방치 중이면 잠시 뒤 저절로 닫힘
public class UIInGameStageResultPopup : UIInGameRewardPopup
{
    const float AutoCloseTime = 3f;

    public override void ShowPopup()
    {
        base.ShowPopup();
        StartCoroutine(CoAutoClose());
    }

    IEnumerator CoAutoClose()
    {
        yield return new WaitForSecondsRealtime(AutoCloseTime);
        OnClickBackButton();
    }
}
