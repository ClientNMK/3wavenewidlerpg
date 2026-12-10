using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 칭호 1줄 : 칭호, 얻는 조건, 장착 버튼 / 장착 중, 미획득 가림 (가림은 터치를 막지 않음 : 장착을 누르면 안내)
public class UIInGameTitleItem : MonoBehaviour
{
    [SerializeField] TMP_Text titleText = null;
    [SerializeField] TMP_Text conditionText = null;
    [SerializeField] Button equipButton = null;
    [SerializeField] GameObject equippedObject = null;
    [SerializeField] GameObject lockObject = null;

    public Button EquipButton => equipButton;
    public int Tier { get; private set; } = 0;

    public void Setup(JobData _jobData)
    {
        Tier = _jobData.Data_Id;
        titleText.text = StringManager.Instance.GetStringText(_jobData.TextCode_Title);
        conditionText.text = Tier == 0 ? StringManager.Instance.GetStringText("Name_DefaultTitle") : StringManager.Instance.GetStringText("Msg_SkillOpenJob", Tier);
    }

    public void Refresh()
    {
        UserProfileData profileData = UserManager.Instance.UserProfileData;
        bool isEquipped = profileData.TitleTier == Tier;
        equippedObject.SetActive(isEquipped);
        equipButton.gameObject.SetActive(!isEquipped);
        lockObject.SetActive(Tier > profileData.JobTier);
    }
}
