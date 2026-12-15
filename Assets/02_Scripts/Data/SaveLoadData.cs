using System;
using System.Collections.Generic;

[Serializable]
public sealed class SaveLoadData
{
    // 배경음 음량
    public float BgmVolume = 1f;
    // 효과음 음량
    public float SfxVolume = 1f;
    // 피해 문구 활성화 여부
    public bool IsDamageTextEnabled = true;
    // 장착된 캐릭터 ID
    public int EquippedCharacterId = 1;
    // Received 테스트 은자 여부
    public bool HasReceivedTestSilver;
    // 장비 목록
    public List<EquipmentInstanceData> Equipment = new();
    // 캐릭터목록
    public List<CharacterProgressData> Characters = new();
    // 캐릭터 재료목록
    public List<CharacterMaterialData> CharacterMaterials = new();
    // Learned 특성 ID목록
    public List<int> LearnedTalentIds = new();
    // Cleared 스테이지 ID목록
    public List<int> ClearedStageIds = new();
    public List<DungeonProgressData> Dungeons = new();
}

[Serializable]
public sealed class DungeonProgressData
{
    public int Dungeon;
    public int Date;
    public int Attempts;
    public int HighestClear;
}
