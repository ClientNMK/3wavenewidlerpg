using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 디펜스 레이드 결과 (시안 Raid_Result·_Fail, PVP 결과 말투 : 뒤 전투 블러 + 금선) : 성공/실패 제목, 요약 4칸(수호석 · 걸린 시간 또는 남은 적 · 내 피해 · 기여 순위),
// 파티 기여(피해 비율 순, 1위 MVP), 보상(받은 것, 남은 보상 횟수) 또는 보상 없음, 확인 = 파티 해산 + 일반 스테이지
public class UIInGameRaidResultPopup : UIPopup
{
    [SerializeField] GameObject clearObject = null;
    [SerializeField] GameObject failObject = null;
    [SerializeField] TMP_Text stoneText = null;
    [SerializeField] TMP_Text secondLabelText = null;
    [SerializeField] TMP_Text secondText = null;
    [SerializeField] TMP_Text damageText = null;
    [SerializeField] TMP_Text contributionText = null;
    [SerializeField] UIInGameRaidMemberItem[] memberItems = null;
    [SerializeField] UIInGameRewardItem rewardOrigin = null;
    [SerializeField] TMP_Text rewardCountText = null;
    [SerializeField] GameObject noRewardObject = null;
    [SerializeField] Button confirmButton = null;

    readonly List<UIInGameRewardItem> rewardItems = new();

    public override void Init()
    {
        base.Init();
        rewardItems.Add(rewardOrigin);
        confirmButton.onClick.AddListener(() => RaidManager.Instance.ExitRaid());
    }

    // _msg : 끝난 순간의 스냅숏, _rewards : 받은 보상 (보상권이 없거나 실패면 비어 있음)
    public void Show(bool _isClear, RaidCombatSnapshotMessage _msg, ulong _myNetId, float _limitTime, List<RewardData> _rewards)
    {
        StringManager stringManager = StringManager.Instance;
        clearObject.SetActive(_isClear);
        failObject.SetActive(!_isClear);
        stoneText.text = $"{Mathf.CeilToInt(UIInGameRaidPanel.Rate(_msg.stoneHpMantissa, _msg.stoneHpExponent, _msg.stoneMaxHpMantissa, _msg.stoneMaxHpExponent) * 100)}%";
        secondLabelText.text = stringManager.GetStringText(_isClear ? "Name_RaidResultTime" : "Name_RaidResultRemain");
        secondText.text = _isClear ? TimeSpan.FromSeconds(Mathf.CeilToInt(_limitTime - _msg.secondsRemaining)).ToString(@"m\:ss")
            : $"{Mathf.CeilToInt(UIInGameRaidPanel.Rate(_msg.hpMantissa, _msg.hpExponent, _msg.maxHpMantissa, _msg.maxHpExponent) * 100)}%";

        List<RaidCombatMemberMessage> members = new(_msg.members);
        members.Sort((a, b) => UIInGameRaidPanel.Damage(b).CompareTo(UIInGameRaidPanel.Damage(a)));
        double total = 0;
        foreach (RaidCombatMemberMessage member in members)
            total += UIInGameRaidPanel.Damage(member);
        float top = members.Count > 0 && total > 0 ? (float)(UIInGameRaidPanel.Damage(members[0]) / total) : 0f;
        for (int i = 0; i < memberItems.Length; i++)
        {
            memberItems[i].gameObject.SetActive(i < members.Count);
            if (i >= members.Count)
                continue;

            RaidCombatMemberMessage member = members[i];
            bool isMine = member.netId == _myNetId;
            memberItems[i].Setup(RaidManager.Instance.FindMember(member.netId), isMine, true, total > 0 ? (float)(UIInGameRaidPanel.Damage(member) / total) : 0f, top, i + 1);
            if (isMine)
            {
                damageText.text = new BigDouble(member.damageMantissa, member.damageExponent).ToCurrencyString();
                contributionText.text = stringManager.GetStringText("Msg_RankOne", i + 1);
            }
        }

        while (rewardItems.Count < _rewards.Count)
            rewardItems.Add(Instantiate(rewardOrigin, rewardOrigin.transform.parent));
        for (int i = 0; i < rewardItems.Count; i++)
        {
            rewardItems[i].gameObject.SetActive(i < _rewards.Count);
            if (i < _rewards.Count)
                rewardItems[i].Setup(_rewards[i]);
        }
        noRewardObject.SetActive(_rewards.Count == 0);
        WorldData worldData = DataManager.Instance.WorldData.GetData((int)DungeonType.Raid);
        rewardCountText.gameObject.SetActive(_rewards.Count > 0);
        rewardCountText.text = stringManager.GetStringText("Msg_RaidRewardLeft", ItemManager.Instance.GetItemCount(worldData.Goods_Id), worldData.Daily_Charge_Limit);
    }

    // 뒤로·바깥 터치로 닫지 않음 (확인만)
    public override void OnClickBackButton() { }
}
