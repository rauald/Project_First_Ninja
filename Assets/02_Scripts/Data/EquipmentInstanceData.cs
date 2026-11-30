using System;

[Serializable]
public sealed class EquipmentInstanceData
{
    // Definition ID
    public int DefinitionId;
    // 레벨
    public int Level;
    // 순위
    public int Rank = -1;
    // 장착된 여부
    public bool IsEquipped;
}
