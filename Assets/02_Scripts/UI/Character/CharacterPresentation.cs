using System;
using UnityEngine;

[Serializable]
public sealed class CharacterPresentation
{
    // 캐릭터 ID
    public int CharacterId;
    // 초상화 스프라이트
    [Tooltip("캐릭터 목록 및 상세 화면에 사용되는 초상화입니다.")]
    public Sprite Portrait;
    // 컨트롤러
    [Tooltip("상세·장비 화면의 캐릭터 애니메이션입니다. 프레임은 컨트롤러의 Animation Clip에서 교체합니다.")]
    public RuntimeAnimatorController Controller;
    // 스킬 이름목록
    public string[] SkillNames;
    // 스킬 Icons 배열
    [Tooltip("캐릭터 상세와 스킬 설명 팝업의 아이콘입니다. Skill Names와 동일한 순서입니다.")]
    public Sprite[] SkillIcons;
}
