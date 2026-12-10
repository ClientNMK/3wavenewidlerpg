using UnityEngine;
using UnityEngine.UI;
using TMPro;
using LitJson;
using Spine.Unity;

// 캐릭터 선택 슬롯. 캐릭터가 없으면 생성 슬롯으로 표시
public class UICharacterSlotItem : MonoBehaviour
{
    [SerializeField] Button button = null;
    [SerializeField] GameObject characterRoot = null;
    [SerializeField] SkeletonGraphic characterSpine = null;
    // 전직 단계(JobTier) 순서의 외형
    [SerializeField] SkeletonDataAsset[] jobSkeletonDatas = null;
    [SerializeField] UICharacterAura aura = null;
    [SerializeField] TMP_Text nicknameText = null;
    [SerializeField] GameObject emptyRoot = null;
    [SerializeField] GameObject selectImage = null;

    public Button Button => button;

    public void Setup(JsonData _character)
    {
        characterRoot.SetActive(_character != null);
        emptyRoot.SetActive(_character == null);
        if (_character != null)
        {
            nicknameText.text = _character["nickname"].ToString();
            // 선택창(UICharacterSelectPopup)이 캐릭터마다 접속해 기기에 남긴 전직 단계로
            int jobTier = PlayerPrefs.GetInt(CharacterAura.JobTierKey(_character["inDate"].ToString()), 0);
            characterSpine.skeletonDataAsset = jobSkeletonDatas[jobTier];
            characterSpine.Initialize(true);
            MainCharacter.SetDefaultSkin(characterSpine.Skeleton);
            aura.Setup(jobTier);
        }
        SetSelected(false);
    }

    public void SetSelected(bool _selected)
    {
        selectImage.SetActive(_selected);
    }
}
