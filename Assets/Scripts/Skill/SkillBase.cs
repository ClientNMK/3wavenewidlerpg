using System;
using System.Collections.Generic;
using UnityEngine;

// 스킬 연출 + 판정 오브젝트. 프리팹 경로 : Resources/Prefabs/Skill/{InGameSkillData.ResourceKey}
// InGameSkillManager.UseSkill 이 풀에서 꺼내 호출하고, 연출이 끝나면 하위 클래스가 Release
public class SkillBase : MonoBehaviour
{
    public Action<SkillBase> OnRelease = null;
    // 스킬 그림의 렌더러 전부 (프리팹에서 연결). InGameSkillManager 가 이펙트 표시 여부에 맞춰 켜고 끔
    public MeshRenderer[] SkeletonRenderers = null;

    protected InGameSkillData skillData = null;
    // 스킬을 사용한 캐릭터 : 대상(상대 팀) 탐색과 피해의 기준
    protected CharacterBase eventInstigator = null;
    // 판정 대상 버퍼 (타격마다 리스트를 새로 만들지 않음)
    protected List<CharacterBase> targets = new();

    protected bool bInitialized = false;
    // 1회 : 하위 클래스에서 애니메이션 이벤트 등록
    virtual public void Init()
    {
        bInitialized = true;
    }

    virtual public void UseSkill(InGameSkillData _skillData)
    {
        if (!bInitialized)
            Init();

        skillData = _skillData;
        eventInstigator = _skillData.EventInstigator;
    }

    // 1타 피해 = 사용한 캐릭터의 공격력 x 스킬 계수 x (1 + 스킬 피해 증가)
    protected BigDouble GetDamage()
    {
        Status status = eventInstigator.Status;
        return status.GetValue(StatType.Attack) * skillData.DamageRate * (1 + status.GetValue(StatType.Skill_Dmg_Per));
    }

    // 그림만 켜고 끔 (애니메이션/판정은 그대로 동작)
    public void SetActiveRenderer(bool _active)
    {
        foreach (MeshRenderer skeletonRenderer in SkeletonRenderers)
            skeletonRenderer.enabled = _active;
    }

    virtual public void Release()
    {
        OnRelease?.Invoke(this);
        OnRelease = null;
        ObjectPoolManager.Instance.ReturnObject(gameObject);
    }
}
