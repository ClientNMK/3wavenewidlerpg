using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 디펜스 레이드 전투 화면 (시안 Raid_Battle) : 위 = 단계, 남은 적(서버 체력 합)·남은 시간, 수호석, 출현 중 남은 시간, 파티 피해 비율(전투 불능 표시) ;
// 왼쪽 아래 = 내 카드(PVP 카드)와 나가기. 하단 스킬 줄(AUTO)은 원래 패널 그대로 (UIInGameScene.SetRaidMode). 값은 InGameController_Raid 가 넣음
public class UIInGameRaidPanel : UIPanel
{
    [SerializeField] TMP_Text stepText = null;
    [SerializeField] TMP_Text enemyText = null;
    [SerializeField] Image enemyGaugeImage = null;
    [SerializeField] TMP_Text timeText = null;
    [SerializeField] Image stoneGaugeImage = null;
    [SerializeField] TMP_Text stoneText = null;
    [SerializeField] GameObject spawnObject = null;
    [SerializeField] TMP_Text spawnText = null;
    // 피해 비율 순
    [SerializeField] UIInGameRaidMemberItem[] memberItems = null;
    [SerializeField] UIInGamePvpCard myCard = null;
    [SerializeField] Button leaveButton = null;

    readonly List<RaidCombatMemberMessage> sorted = new();
    int spawnSeconds = -1;
    int timeSeconds = -1;

    public override void Init()
    {
        base.Init();
        leaveButton.onClick.AddListener(OnClickLeave);
    }

    public void Setup(int _step)
    {
        base.Setup();
        stepText.text = StringManager.Instance.GetStringText("Msg_RaidStepParty", _step, RaidManager.Instance.Members.Count);
        PvpData myData = new();
        myData.TakeSnapshot();
        myCard.Setup(myData, InGameCharacterManager.Instance.MainCharacter);
        spawnSeconds = timeSeconds = -1;
        foreach (UIInGameRaidMemberItem item in memberItems)
            item.gameObject.SetActive(false);
    }

    // 출현이 끝나면 (_seconds <= 0) 숨김
    public void SetSpawn(float _seconds)
    {
        int seconds = Mathf.CeilToInt(_seconds);
        if (seconds == spawnSeconds)
            return;

        spawnSeconds = seconds;
        spawnObject.SetActive(seconds > 0);
        spawnText.text = StringManager.Instance.GetStringText("Msg_RaidSpawn", seconds);
    }

    public void Refresh(RaidCombatSnapshotMessage _msg, ulong _myNetId)
    {
        float enemy = Rate(_msg.hpMantissa, _msg.hpExponent, _msg.maxHpMantissa, _msg.maxHpExponent);
        enemyGaugeImage.fillAmount = enemy;
        enemyText.text = $"{Mathf.CeilToInt(enemy * 100)}%";
        float stone = Rate(_msg.stoneHpMantissa, _msg.stoneHpExponent, _msg.stoneMaxHpMantissa, _msg.stoneMaxHpExponent);
        stoneGaugeImage.fillAmount = stone;
        stoneText.text = $"{Mathf.CeilToInt(stone * 100)}%";
        int seconds = Mathf.CeilToInt(_msg.secondsRemaining);
        if (seconds != timeSeconds)
        {
            timeSeconds = seconds;
            timeText.text = TimeSpan.FromSeconds(seconds).ToString(@"mm\:ss");
        }

        // 피해 비율 순 (가수/지수로 합)
        double total = 0;
        sorted.Clear();
        sorted.AddRange(_msg.members);
        foreach (RaidCombatMemberMessage member in sorted)
            total += Damage(member);
        sorted.Sort((a, b) => Damage(b).CompareTo(Damage(a)));
        float top = sorted.Count > 0 && total > 0 ? (float)(Damage(sorted[0]) / total) : 0f;
        for (int i = 0; i < memberItems.Length; i++)
        {
            memberItems[i].gameObject.SetActive(i < sorted.Count);
            if (i >= sorted.Count)
                continue;

            RaidCombatMemberMessage member = sorted[i];
            memberItems[i].Setup(RaidManager.Instance.FindMember(member.netId), member.netId == _myNetId, member.alive, total > 0 ? (float)(Damage(member) / total) : 0f, top, i + 1);
        }
    }

    // 큰 수 대비 : 가수/지수로 비율 (상단 프로필과 같음)
    public static float Rate(double _mantissa, int _exponent, double _maxMantissa, int _maxExponent) =>
        _maxMantissa == 0 ? 0f : Mathf.Clamp01((float)(_mantissa / _maxMantissa * Math.Pow(10, _exponent - _maxExponent)));

    // 비율 계산용 (double 범위)
    public static double Damage(RaidCombatMemberMessage _member) => _member.damageMantissa * Math.Pow(10, _member.damageExponent);

    // 기존 확인 팝업으로 묻고 나감 (방장이면 파티 실패 안내 한 줄 더)
    void OnClickLeave()
    {
        StringManager stringManager = StringManager.Instance;
        string desc = stringManager.GetStringText("Msg_RaidLeaveDesc");
        if (RaidManager.Instance.IsLeader)
            desc += "\n" + stringManager.GetStringText("Msg_RaidLeaveLeader");
        PopupManager.Instance.ShowPopup<UIConfirmPopup>().Setup(stringManager.GetStringText("Name_Leave"), desc)
            .SetCancel(stringManager.GetStringText("Name_Cancel"))
            .SetConfirm(stringManager.GetStringText("Name_Leave"), () => RaidManager.Instance.ExitRaid());
    }
}
