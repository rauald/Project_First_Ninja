using System.Globalization;
using UnityEngine;

internal static class DungeonBattleTables
{
    internal static CsvTable CreateStage(int stage, int monsterId) =>
        CsvTable.Parse($"인덱스,구분,이름,지형,몬스터\n{stage},던전,던전,1,{monsterId}");

    internal static CsvTable CreateMonster(CsvTable source, int id, int stage)
    {
        var stats = new int[11];
        for (int field = 0; field < stats.Length; field++)
        {
            stats[field] = source.GetInt(id, field + 1);
        }

        if (id <= 26)
        {
            stats[1] *= 1 + (stage - 1) * 2;
            stats[2] = Mathf.FloorToInt(stats[2] * (1f + (stage - 1) * 1.5f) + .5f);
            stats[3] *= 1 + (stage - 1) * 3;
        }
        else
        {
            stats[2] *= stage;
            stats[3] *= 1 + (stage - 1) * 2;
        }

        var columns = System.Array.ConvertAll(stats, value => value.ToString(CultureInfo.InvariantCulture));
        return CsvTable.Parse("인덱스,구분,이름,등급,공격력,방어력,체력,속도,치명타,치명타피해,간격,공격1,공격2,공격3\n"
            + $"{id},던전몬스터,던전몬스터,{string.Join(",", columns)}");
    }
}
