using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 방 찾기 1줄 (시안 Raid_RoomList) : 단계, 방장, 인원(칸 + 글자) 또는 잠김(자물쇠 + 글자), 참여
public class UIInGameRaidRoomItem : MonoBehaviour
{
    // 인원 칸 켜짐·꺼짐 색 (Image 색)
    static readonly Color SeatOnColor = new(0.45f, 0.66f, 1f, 1f);
    static readonly Color SeatOffColor = new(0.45f, 0.66f, 1f, 0.15f);

    [SerializeField] TMP_Text stepText = null;
    [SerializeField] TMP_Text leaderText = null;
    [SerializeField] GameObject seatsObject = null;
    [SerializeField] Image[] seatImages = null;
    [SerializeField] TMP_Text countText = null;
    [SerializeField] GameObject lockObject = null;
    [SerializeField] Button joinButton = null;

    public Button JoinButton => joinButton;
    public RaidRoomInfo Room { get; private set; }

    public void Setup(RaidRoomInfo _room)
    {
        Room = _room;
        stepText.text = StringManager.Instance.GetStringText("Msg_DungeonStep", _room.Step);
        leaderText.text = _room.LeaderName;
        bool isLock = RaidManager.GetStepLockText(_room.Step) != null;
        lockObject.SetActive(isLock);
        seatsObject.SetActive(!isLock);
        for (int i = 0; i < seatImages.Length; i++)
            seatImages[i].color = i < _room.MemberCount ? SeatOnColor : SeatOffColor;
        countText.text = $"{_room.MemberCount} / {_room.MaxMemberCount}";
    }
}
