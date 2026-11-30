using System;

[Serializable]
public sealed class CharacterProgressData
{
    // 캐릭터 ID
    public int CharacterId;
    // 해금 여부
    public bool IsUnlocked;
    // 레벨
    public int Level = 1;
    // 성급
    public int Stars;
    // 순위
    public int Rank;

#if UNITY_EDITOR
    // 사용가능 For Testing 여부
    [NonSerialized] internal bool IsAvailableForTesting;
    // 사용가능 여부
    public bool IsAvailable => IsUnlocked || IsAvailableForTesting;
#else
    // 사용가능 여부
    public bool IsAvailable => IsUnlocked;
#endif
}
