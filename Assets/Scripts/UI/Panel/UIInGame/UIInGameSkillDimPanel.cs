using UnityEngine;
using UnityEngine.UI;

// 스킬을 쓰는 순간 화면을 잠깐 어둡게 눌러 줌
// FieldBackCanvas(맵 위, 캐릭터 아래)에 깔려서 맵만 어두워지고 캐릭터/스킬 이펙트는 그대로 보임
public class UIInGameSkillDimPanel : MonoBehaviour
{
    const float MaxAlpha = 0.55f;
    const float FadeInTime = 0.06f;
    const float FadeOutTime = 0.3f;

    [SerializeField] Image dimImage = null;

    // 0 ~ 1 (MaxAlpha 에 대한 비율)
    float alpha = 0f;
    bool isFadeIn = false;

    public bool IsDimming => dimImage.enabled;

    void Start()
    {
        dimImage.enabled = false;
        InGameSkillManager.Instance.OnUseSkill += HandleUseSkill;
    }

    // 어두워진 도중에 또 쓰면 지금 밝기에서 다시 어두워짐
    void HandleUseSkill(InGameSkillData _skillData)
    {
        if (!InGameSkillManager.Instance.IsActiveSkillRenderer)
            return;

        Dim();
    }

    public void Dim()
    {
        isFadeIn = true;
        dimImage.enabled = true;
    }

    void Update()
    {
        if (!dimImage.enabled)
            return;

        if (isFadeIn)
        {
            alpha += Time.deltaTime / FadeInTime;
            if (alpha >= 1f)
            {
                alpha = 1f;
                isFadeIn = false;
            }
        }
        else
        {
            alpha -= Time.deltaTime / FadeOutTime;
            if (alpha <= 0f)
            {
                alpha = 0f;
                dimImage.enabled = false;
            }
        }
        dimImage.color = new Color(0f, 0f, 0f, alpha * MaxAlpha);
    }
}
