using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 상단 프로필 : 전직 아바타·테두리, 레벨, 닉네임, 체력, 전투력. 아바타를 누르면 내 정보
public class UIInGameMainProfilePanel : UIPanel
{
    [SerializeField] TMP_Text nicknameText = null;
    [SerializeField] TMP_Text levelText = null;
    [SerializeField] Image hpGaugeImage = null;
    [SerializeField] TMP_Text hpText = null;
    [SerializeField] TMP_Text combatPowerText = null;
    // 전직 단계(JobTier) 순서
    [SerializeField] Image avatarImage = null;
    [SerializeField] Image frameImage = null;
    [SerializeField] Sprite[] avatarSprites = null;
    [SerializeField] Sprite[] frameSprites = null;
    [SerializeField] Button profileButton = null;

    CharacterBase mainCharacter = null;

    public override void Init()
    {
        base.Init();
        profileButton.onClick.AddListener(() => PopupManager.Instance.ShowPopup<UIInGameUserInfoPopup>());
        InGameCharacterManager.Instance.OnChangeHp += HandleChangeHp;
        InGameGrowthManager.Instance.OnChangeGrowth += RefreshGrowth;
        UserManager.Instance.UserInfo.OnChangeNickname += () => nicknameText.text = UserManager.Instance.UserInfo.nickname;
        InGameBuffManager.Instance.OnChangeCombatPower += () => combatPowerText.text = ((BigDouble)InGameBuffManager.Instance.CombatPower).ToCurrencyString();
    }

    public override void Setup()
    {
        base.Setup();
        mainCharacter = InGameCharacterManager.Instance.MainCharacter;

        nicknameText.text = UserManager.Instance.UserInfo.nickname;
        RefreshGrowth();
        RefreshHp();
    }

    // 레벨, 전직하면 아바타·테두리 교체
    void RefreshGrowth()
    {
        UserProfileData profileData = UserManager.Instance.UserProfileData;
        levelText.text = profileData.Level.ToString();
        avatarImage.sprite = avatarSprites[profileData.JobTier];
        frameImage.sprite = frameSprites[profileData.JobTier];
    }

    void HandleChangeHp(CharacterBase _character, BigDouble _changedValue)
    {
        if (_character == mainCharacter)
            RefreshHp();
    }

    void RefreshHp()
    {
        BigDouble hp = mainCharacter.Hp;
        BigDouble maxHp = mainCharacter.MaxHp;
        // 큰 수 대비 : 가수/지수로 비율 계산
        float rate = maxHp.Mantissa == 0 ? 0f : (float)(hp.Mantissa / maxHp.Mantissa * System.Math.Pow(10, hp.Exponent - maxHp.Exponent));
        hpGaugeImage.fillAmount = rate;
        hpText.text = $"{hp.ToCurrencyString()} / {maxHp.ToCurrencyString()}";
    }
}
