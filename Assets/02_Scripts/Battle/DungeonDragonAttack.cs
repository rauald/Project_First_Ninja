using UnityEngine;

internal enum DungeonAttackType
{
    None = -1,
    Claw, EnergyBall, Scorch, Breath, WaterBomb, Puddles, PoisonFog,
    ExplodingFlower, WindBlade, Hurricane, EarthWave, StoneWeapon, Max
}

internal readonly struct DungeonDragonAttack
{
    internal readonly DungeonAttackType Type;
    internal readonly float Range;
    internal readonly float Radius;
    internal readonly float Duration;
    internal readonly Color Color;

    private DungeonDragonAttack(DungeonAttackType type, float range, float radius, float duration, Color color)
    {
        Type = type;
        Range = range;
        Radius = radius;
        Duration = duration;
        Color = color;
    }

    private static readonly Color Gray = new(.66f, .49f, .85f);
    private static readonly Color Fire = new(1f, .32f, .12f);
    private static readonly Color Water = new(.1f, .58f, 1f);
    private static readonly Color Wood = new(.46f, .82f, .19f);
    private static readonly Color Wind = new(.46f, 1f, .88f);
    private static readonly Color Earth = new(.88f, .60f, .32f);

    private static readonly DungeonDragonAttack[,] Attacks =
    {
        { new(DungeonAttackType.Claw, 1.6f, 1.6f, .32f, Gray),
          new(DungeonAttackType.EnergyBall, 7f, .42f, 1.8f, Gray) },
        { new(DungeonAttackType.Scorch, 6f, 1.55f, 3f, Fire),
          new(DungeonAttackType.Breath, 4.2f, 4.2f, 2.1f, Fire) },
        { new(DungeonAttackType.WaterBomb, 7f, 1.45f, 1.1f, Water),
          new(DungeonAttackType.Puddles, 8f, 1.2f, 5f, Water) },
        { new(DungeonAttackType.PoisonFog, 7f, 1.65f, 5f, Wood),
          new(DungeonAttackType.ExplodingFlower, 7f, .95f, 2.8f, Wood) },
        { new(DungeonAttackType.WindBlade, 7f, .62f, 1.2f, Wind),
          new(DungeonAttackType.Hurricane, 7f, 1.05f, 4f, Wind) },
        { new(DungeonAttackType.EarthWave, 4.5f, 4.5f, .55f, Earth),
          new(DungeonAttackType.StoneWeapon, 7f, .55f, 1.5f, Earth) }
    };

    internal static DungeonDragonAttack Get(int monsterId, bool second) => Attacks[monsterId - 21, second ? 1 : 0];
}
