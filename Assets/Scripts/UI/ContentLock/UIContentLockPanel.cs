using UnityEngine;
using UnityEngine.UI;

// 열리지 않은 컨텐츠를 덮어 터치를 막고 조건을 안내. openGoal : 열리는 스테이지 (StageChart Stage_Id, 0 = 잠금 없음)
public class UIContentLockPanel : MonoBehaviour
{
    [SerializeField] Button button = null;
    // 덮을 아이콘 (같은 모양으로 어둡게 덮음)
    [SerializeField] Image targetImage = null;
    [SerializeField] int openGoal = 0;

    void Awake()
    {
        button.onClick.AddListener(OnClickButton);
    }

    public void Setup()
    {
        button.image.sprite = targetImage.sprite;
        gameObject.SetActive(UserManager.Instance.UserProfileData.MaxStage < openGoal);
    }

    void OnClickButton()
    {
        StageData stageData = DataManager.Instance.StageData.GetData(openGoal);
        GameManager.Instance.UISystemScene.ShowToastMessagePanel(
            StringManager.Instance.GetStringText("Msg_RequiredStage", $"{stageData.World_Id}-{stageData.Stage_Number}"), true);
    }
}
