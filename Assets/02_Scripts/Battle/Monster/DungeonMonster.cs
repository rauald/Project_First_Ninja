using UnityEngine;

public sealed class DungeonMonster : Monster
{
    [SerializeField] private int _dataId;
    public override int DataId => _dataId;
}
