using UnityEngine;
using TMPro;
using Spine.Unity;
using GameUtils;

// 대기실 자리 1개 (시안 Raid_Room) : 기사(전직 외형·오라), 이름, 전투력, 방장(왕관 + 글자), 나 표. 비면 빈 자리
public class UIInGameRaidSeat : MonoBehaviour
{
    [SerializeField] GameObject filledObject = null;
    [SerializeField] GameObject emptyObject = null;
    [SerializeField] SkeletonGraphic knightSpine = null;
    [SerializeField] UICharacterAura knightAura = null;
    [SerializeField] TMP_Text nameText = null;
    [SerializeField] TMP_Text powerText = null;
    [SerializeField] GameObject leaderObject = null;
    [SerializeField] GameObject mineObject = null;

    int jobTier = -1;

    // _jobSkeletonDatas : 전직 단계(JobTier) 순서
    public void Setup(RaidMemberSnapshot? _member, bool _isMine, SkeletonDataAsset[] _jobSkeletonDatas)
    {
        filledObject.SetActive(_member != null);
        emptyObject.SetActive(_member == null);
        if (_member == null)
            return;

        RaidMemberSnapshot member = _member.Value;
        // 프로필이 아직 안 온 파티원은 이름만 비어 있음 (서버가 곧 다시 보냄)
        nameText.text = member.profile.nickname;
        powerText.text = StringManager.Instance.GetStringText("Msg_GuildPower", ((BigDouble)member.profile.power).ToCurrencyString());
        leaderObject.SetActive(member.isLeader);
        mineObject.SetActive(_isMine);
        if (jobTier == member.profile.jobTier)
            return;

        jobTier = member.profile.jobTier;
        knightSpine.skeletonDataAsset = _jobSkeletonDatas[jobTier];
        knightSpine.Initialize(true);
        MainCharacter.SetDefaultSkin(knightSpine.Skeleton);
        knightAura.Setup(jobTier);
    }
}
