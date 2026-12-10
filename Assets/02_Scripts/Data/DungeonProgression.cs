using System;
using System.Collections.Generic;

internal sealed class DungeonProgression
{
    internal static readonly string[] TableNames =
    {
        "NonElementalDungeonData", "FireElementalDungeonData", "WaterElementalDungeonData",
        "WoodElementalDungeonData", "WindElementalDungeonData", "EarthElementalDungeonData",
        "EquipDungeonData", "GoldDungeon"
    };

    internal const int DAILY_LIMIT = 2;
    internal const int STAGE_COUNT = 30;
    private readonly Func<string, CsvTable> _getTable;
    private readonly SaveLoadData _data;
    private readonly Func<bool> _save;
    private readonly Func<DateTime> _now;

    internal DungeonProgression(Func<string, CsvTable> getTable, SaveLoadData data, Func<bool> save,
        Func<DateTime> now = null)
    {
        _getTable = getTable;
        _data = data;
        _data.Dungeons ??= new List<DungeonProgressData>();
        _save = save;
        _now = now ?? (() => DateTime.Now);
    }

    internal DateTime Now => _now();

    internal static bool IsOpen(int dungeon, DayOfWeek day) =>
        dungeon >= 6 || day == DayOfWeek.Sunday || dungeon == (int)day - 1;

    internal int GetUnlockedStage(int dungeon) =>
        Math.Min(STAGE_COUNT, (FindProgress(dungeon)?.HighestClear ?? 0) + 1);

    internal int GetRemainingEntries(int dungeon, DateTime date)
    {
        DungeonProgressData progress = FindProgress(dungeon);
        return progress != null && progress.Date == GetDateKey(date)
            ? Math.Max(0, DAILY_LIMIT - progress.Attempts)
            : DAILY_LIMIT;
    }

    internal bool CanEnter(int dungeon, int stage, DateTime date) =>
        dungeon >= 0 && dungeon < TableNames.Length && stage >= 1
        && stage <= GetUnlockedStage(dungeon) && IsOpen(dungeon, date.DayOfWeek)
        && GetRemainingEntries(dungeon, date) > 0;

    internal int GetMonsterId(int dungeon, int stage) => GetTable(dungeon).GetInt(stage, 0);

    internal int GetTimeLimit(int dungeon, int stage) => GetTable(dungeon).GetInt(stage, 1);

    internal string GetMaterialReward(int dungeon, int stage)
    {
        string material = dungeon switch
        {
            0 => "무속성석",
            1 => "화속성석",
            2 => "수속성석",
            3 => "목속성석",
            4 => "풍속성석",
            5 => "토속성석",
            6 => "철광석",
            _ => null
        };
        return material == null ? null : $"{material}  {GetTable(dungeon).GetInt(stage, 4):N0}";
    }

    internal bool TrySettle(int dungeon, int stage, DateTime date, bool victory,
        out long silver, out long gold)
    {
        silver = gold = 0;
        if (GetRemainingEntries(dungeon, date) == 0)
        {
            return false;
        }

        CsvTable table = GetTable(dungeon);
        var rewards = new List<(CharacterMaterialData Balance, long Amount, bool IsNew)>();
        if (victory)
        {
            int rewardCount = dungeon == 7 ? 2 : 1;
            for (int index = 0; index < rewardCount; index++)
            {
                int column = 2 + index * 3;
                int type = table.GetInt(stage, column);
                int detail = table.GetInt(stage, column + 1);
                int amount = table.GetInt(stage, column + 2);
                CharacterMaterialData balance = _data.CharacterMaterials.Find(
                    item => item.ItemType == type && item.DetailType == detail);
                if (balance?.Amount > long.MaxValue - amount)
                {
                    return false;
                }

                bool isNew = balance == null;
                balance ??= new CharacterMaterialData { ItemType = type, DetailType = detail };
                rewards.Add((balance, amount, isNew));
            }
        }

        DungeonProgressData previous = FindProgress(dungeon);
        int indexOfProgress = previous == null ? _data.Dungeons.Count : _data.Dungeons.IndexOf(previous);
        var updated = new DungeonProgressData
        {
            Dungeon = dungeon,
            Date = GetDateKey(date),
            Attempts = DAILY_LIMIT - GetRemainingEntries(dungeon, date) + 1,
            HighestClear = Math.Max(previous?.HighestClear ?? 0, victory ? stage : 0)
        };

        if (previous == null)
        {
            _data.Dungeons.Add(updated);
        }
        else
        {
            _data.Dungeons[indexOfProgress] = updated;
        }

        foreach (var reward in rewards)
        {
            reward.Balance.Amount += reward.Amount;
            if (reward.IsNew)
            {
                _data.CharacterMaterials.Add(reward.Balance);
            }
        }

        if (!_save())
        {
            foreach (var reward in rewards)
            {
                reward.Balance.Amount -= reward.Amount;
                if (reward.IsNew)
                {
                    _data.CharacterMaterials.Remove(reward.Balance);
                }
            }

            if (previous == null)
            {
                _data.Dungeons.RemoveAt(indexOfProgress);
            }
            else
            {
                _data.Dungeons[indexOfProgress] = previous;
            }

            return false;
        }

        foreach (var reward in rewards)
        {
            if (reward.Balance.ItemType == 0 && reward.Balance.DetailType == 0)
            {
                silver += reward.Amount;
            }
            else if (reward.Balance.ItemType == 0 && reward.Balance.DetailType == 1)
            {
                gold += reward.Amount;
            }
        }

        return true;
    }

    private CsvTable GetTable(int dungeon) => _getTable(TableNames[dungeon]);

    private DungeonProgressData FindProgress(int dungeon) =>
        _data.Dungeons.Find(progress => progress.Dungeon == dungeon);

    private static int GetDateKey(DateTime date) => date.Year * 10000 + date.Month * 100 + date.Day;
}
