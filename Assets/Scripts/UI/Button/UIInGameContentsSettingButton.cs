using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 자동 도전 던전 1줄 : 도전 순서, 이름(꺼지면 회색), 상태, 입장권 수(없으면 빨강), ON/OFF (줄 전체가 버튼)
public class UIInGameContentsSettingButton : MonoBehaviour
{
    static readonly Color OffColor = new(0.78f, 0.76f, 0.81f);
    static readonly Color EmptyColor = new(0.94f, 0.43f, 0.39f);

    [SerializeField] UICheckBoxButton checkBoxButton = null;
    [SerializeField] GameObject orderImage = null;
    [SerializeField] TMP_Text orderText = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] TMP_Text statusText = null;
    [SerializeField] Image ticketIconImage = null;
    [SerializeField] TMP_Text ticketText = null;

    public WorldData WorldData { get; private set; }
    public Button Button => checkBoxButton.Button;

    // _order : 도전 순서 (0 = 도전 안 함)
    public void Setup(WorldData _worldData, bool _isCheck, int _order, string _status)
    {
        WorldData = _worldData;
        orderImage.SetActive(_order > 0);
        orderText.text = _order > 0 ? _order.ToString() : "-";
        nameText.text = StringManager.Instance.GetStringText(_worldData.TextCode_Name);
        nameText.enableVertexGradient = _isCheck;
        nameText.color = _isCheck ? Color.white : OffColor;
        statusText.text = _status;

        bool useTicket = _worldData.Goods_Id > 0;
        double ticketCount = useTicket ? ItemManager.Instance.GetItemCount(_worldData.Goods_Id) : 0;
        ticketIconImage.gameObject.SetActive(useTicket);
        if (useTicket)
            ticketIconImage.sprite = ResourceManager.Instance.GetSprite(AtlasType.Icon, ItemManager.Instance.GetItemData(_worldData.Goods_Id).Icon);
        ticketText.text = useTicket ? ticketCount.ToCurrencyString() : StringManager.Instance.GetStringText("Msg_AutoChallengeFree");
        ticketText.color = useTicket && ticketCount < 1 ? EmptyColor : Color.white;
        checkBoxButton.SetActiveCheckImage(_isCheck);
    }
}
