using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 스테이지 이동 팝업의 몬스터 한 줄 : 초상화(Icon 아틀라스의 MonsterData.Resource), 이름, 체력·공격
public class UIInGameStageMonsterItem : MonoBehaviour
{
    [SerializeField] Image monsterImage = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] TMP_Text statText = null;

    public void Setup(int _monsterId, BigDouble _hp, BigDouble _attack)
    {
        MonsterData monsterData = DataManager.Instance.MonsterData.GetData(_monsterId);
        monsterImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, monsterData.Resource);
        nameText.text = StringManager.Instance.GetStringText(monsterData.TextCode_Name);
        statText.text = StringManager.Instance.GetStringText("Msg_MonsterStat", _hp.ToCurrencyString(), _attack.ToCurrencyString());
    }
}
