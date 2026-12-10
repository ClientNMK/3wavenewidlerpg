using UnityEngine;
using UnityEngine.UI;

// 캐릭터 선택창의 전직 오라 (CharacterAura 의 UI 판). 뒤 이미지는 캐릭터 Spine 앞 형제(아래에 그림), 앞 이미지는 뒤 형제(위에 그림)
public class UICharacterAura : MonoBehaviour
{
    [SerializeField] Image backImage = null;
    [SerializeField] Image frontImage = null;

    readonly Sprite[] backSprites = new Sprite[CharacterAura.FrameCount];
    readonly Sprite[] frontSprites = new Sprite[CharacterAura.FrameCount];
    float curTime = 0f;

    // 프리팹에서는 꺼 둠 (목록을 받기 전에는 프리팹 그림 그대로)
    public void Setup(int _jobTier)
    {
        int tier = CharacterAura.GetTier(_jobTier);
        for (int i = 0; i < CharacterAura.FrameCount; i++)
        {
            backSprites[i] = ResourceManager.Instance.Load<Sprite>($"Textures/Aura/T{tier}/back_{i:00}");
            frontSprites[i] = ResourceManager.Instance.Load<Sprite>($"Textures/Aura/T{tier}/front_{i:00}");
        }
        // 0 단계는 오라가 없고 T1 은 앞 레이어가 없음 (빈 Image 는 흰 판으로 보임)
        backImage.enabled = tier > 0;
        frontImage.enabled = tier > 1;
        enabled = true;
    }

    void Update()
    {
        curTime = (curTime + Time.unscaledDeltaTime) % (CharacterAura.FrameTime * CharacterAura.FrameCount);
        int frame = (int)(curTime / CharacterAura.FrameTime) % CharacterAura.FrameCount;
        backImage.sprite = backSprites[frame];
        frontImage.sprite = frontSprites[frame];
    }
}
