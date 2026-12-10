using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
internal static class DungeonPlayModeCheck
{
    private const string SESSION_KEY = "FirstNinja.DungeonPlayModeCheck";
    private const string UNSAFE_KEY = "FirstNinja.DungeonPlayModeCheck.Unsafe";
    private const BindingFlags NON_PUBLIC = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly int[] Dungeons = { 0, 1, 2, 3, 4, 5, 7 };
    private static readonly string[] FirstAttacks =
        { "Claw", "Scorch", "WaterBomb", "PoisonFog", "WindBlade", "EarthWave" };
    private static readonly string[] SecondAttacks =
        { "EnergyBall", "Breath", "Puddles", "ExplodingFlower", "Hurricane", "StoneWeapon" };
    private static int _index;
    private static int _step;
    private static int _choices;
    private static int _phase;
    private static double _deadline;
    private static double _nextCheck;
    private static SaveLoadData _testSave;
    private static int _saveCount;
    private static bool _sawProtection;
    private static bool _verifyOutside;

    private static int Dungeon => Dungeons[_index];

    static DungeonPlayModeCheck()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    [MenuItem("Tools/First Ninja/Arm Remaining Dungeon Verification")]
    private static void Arm() => Arm(false);

    [MenuItem("Tools/First Ninja/Arm Dungeon Ultimate Failure Verification")]
    private static void ArmUltimateFailure() => Arm(true);

    private static void Arm(bool verifyOutside)
    {
        if (EditorApplication.isPlaying)
        {
            throw new InvalidOperationException("Arm the dungeon check from edit mode.");
        }
        EditorSceneManager.OpenScene("Assets/01_Scenes/00_Tilte_Scene.unity");
        SessionState.SetBool(SESSION_KEY, true);
        SessionState.SetBool(UNSAFE_KEY, verifyOutside);
        Debug.Log("Dungeon MCP check armed. Start Play Mode via MCP.");
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(SESSION_KEY, false))
        {
            _index = _step = _saveCount = 0;
            _verifyOutside = SessionState.GetBool(UNSAFE_KEY, false);
            _testSave = null;
            _deadline = EditorApplication.timeSinceStartup + 45;
            EditorApplication.update += Tick;
        }
        else if (state == PlayModeStateChange.ExitingPlayMode)
        {
            Stop();
        }
    }

    private static void Tick()
    {
        double now = EditorApplication.timeSinceStartup;
        if (now < _nextCheck)
        {
            return;
        }
        _nextCheck = now + .08;
        try
        {
            if (now > _deadline)
            {
                throw new InvalidOperationException(
                    $"Dungeon {Dungeon} timed out at step {_step}, phase {_phase}, choices {_choices}.");
            }

            switch (_step)
            {
                case 0:
                    TitleScreen title = UnityEngine.Object.FindFirstObjectByType<TitleScreen>();
                    if (title != null && title.CanStart)
                    {
                        GameManager.Instance.StartAsyncLoad(SceneType.Lobby);
                        _step = 1;
                    }
                    break;
                case 1:
                    if (SceneManager.GetActiveScene().buildIndex == (int)SceneType.Lobby)
                    {
                        if (_testSave == null)
                        {
                            UseInMemoryDungeonSave();
                        }
                        if (Press("DungeonButton"))
                        {
                            _saveCount = _choices = _phase = 0;
                            _sawProtection = false;
                            _step = 2;
                        }
                    }
                    break;
                case 2:
                    if (Press(Dungeon < 6 ? "Category_0" : "Category_2"))
                    {
                        _step = Dungeon < 6 ? 3 : 4;
                    }
                    break;
                case 3:
                    if (Press($"Element_{Dungeon}"))
                    {
                        _step = 4;
                    }
                    break;
                case 4:
                    if (Press("Enter"))
                    {
                        _step = 5;
                    }
                    break;
                case 5:
                    CheckBattle();
                    break;
                case 6:
                    CheckSettlement();
                    break;
            }
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            Stop();
        }
    }

    private static bool Press(string name)
    {
        GameObject target = GameObject.Find(name);
        if (target == null || !target.TryGetComponent(out Button button) || !button.interactable)
        {
            return false;
        }
        button.onClick.Invoke();
        return true;
    }

    private static void CheckBattle()
    {
        if (SceneManager.GetActiveScene().buildIndex != (int)SceneType.Game)
        {
            return;
        }

        BattleSession session = UnityEngine.Object.FindFirstObjectByType<BattleSession>();
        if (session == null)
        {
            return;
        }

        var choices = (ICollection)ReadField(session, "_choices");
        if (_choices < 20 && choices.Count > 0)
        {
            if (_choices == 19 && Dungeon < 6)
            {
                object skillCombat = ReadField(session, "_skillCombat");
                var cooldowns = (IDictionary)ReadField(skillCombat, "_cooldowns");
                for (int id = 1; id <= 24; id++)
                {
                    cooldowns[id] = 60f;
                }
            }
            session.ChooseSkill(0);
            _choices++;
        }

        DungeonMonster monster = UnityEngine.Object.FindFirstObjectByType<DungeonMonster>();
        if (monster == null || _choices != 20)
        {
            return;
        }
        if (monster.DataId != 21 + Dungeon)
        {
            throw new InvalidOperationException($"Wrong monster {monster.DataId} for dungeon {Dungeon}.");
        }

        if (Dungeon < 6 && !CheckDragon(session, monster))
        {
            return;
        }

        object combat = ReadField(session, "_skillCombat");
        combat.GetType().GetMethod("QueuePassiveHit").Invoke(combat,
            new object[] { 21, (Vector2)monster.transform.position, 8f, 5000f, 0 });
        _step = 6;
    }

    private static bool CheckDragon(BattleSession session, DungeonMonster monster)
    {
        object behavior = ReadField(session, "_dungeonEnemy");
        object health = ReadField(session, "_playerHealth");
        var player = (SpriteRenderer)ReadField(session, "_player");
        string lastAttack = behavior.GetType().GetProperty("LastAttack", NON_PUBLIC).GetValue(behavior).ToString();
        float warning = (float)ReadField(behavior, "_warning");
        if (_phase == 0)
        {
            health.GetType().GetMethod("Reset").Invoke(health, new object[] { 100000f, 0f });
            _phase = 1;
        }
        if (_phase == 1 && lastAttack == FirstAttacks[Dungeon])
        {
            SetMonsterHealth(monster, .64f);
            _phase = 2;
        }
        else if (_phase == 2 && lastAttack == SecondAttacks[Dungeon])
        {
            SetMonsterHealth(monster, .28f);
            _phase = 3;
        }
        else if (_phase == 3 && warning > 0f)
        {
            player.transform.position = (Vector2)ReadField(behavior, "_safePosition");
            var shield = (SpriteRenderer)ReadField(behavior, "_shield");
            _sawProtection |= shield.gameObject.activeSelf;
            if (_verifyOutside && _sawProtection)
            {
                _phase = 4;
            }
        }
        else if (_phase == 4 && warning > 0f)
        {
            Vector2 safePosition = (Vector2)ReadField(behavior, "_safePosition");
            player.transform.position = safePosition + (safePosition.x > 0f ? Vector2.left : Vector2.right) * 3f;
            _step = 6;
        }
        else if (_phase == 3 && _sawProtection)
        {
            int ultimateCount = (int)behavior.GetType().GetProperty("UltimateCount", NON_PUBLIC).GetValue(behavior);
            float life = (float)health.GetType().GetProperty("Current").GetValue(health);
            if (ultimateCount != 1 || life <= 0f)
            {
                throw new InvalidOperationException($"Dungeon {Dungeon}: safe zone or one-time ultimate check failed.");
            }
            return true;
        }

        if (warning <= 0f && !_sawProtection)
        {
            player.transform.position = monster.transform.position + Vector3.right * 1.2f;
        }
        return false;
    }

    private static void SetMonsterHealth(DungeonMonster monster, float fraction) =>
        typeof(Monster).GetProperty("Health").SetValue(monster, monster.MaxHealth * fraction);

    private static object ReadField(object target, string field) => target.GetType().GetField(field, NON_PUBLIC).GetValue(target);

    private static void UseInMemoryDungeonSave()
    {
        _testSave = new SaveLoadData();
        PropertyInfo property = typeof(GameManager).GetProperty("Dungeons", NON_PUBLIC);
        ConstructorInfo constructor = property.PropertyType.GetConstructors(NON_PUBLIC)[0];
        var progression = constructor.Invoke(new object[]
        {
            (Func<string, CsvTable>)DataManager.Instance.GetTable,
            _testSave,
            (Func<bool>)(() => { _saveCount++; return true; }),
            (Func<DateTime>)(() => new DateTime(2026, 12, 7).AddDays(Dungeon < 6 ? Dungeon : 6))
        });
        property.SetValue(GameManager.Instance, progression);
    }

    private static void CheckSettlement()
    {
        if (_saveCount == 0)
        {
            return;
        }

        DungeonProgressData record = _testSave.Dungeons.Find(item => item.Dungeon == Dungeon);
        if (_verifyOutside)
        {
            if (_saveCount != 1 || record?.Attempts != 1 || record.HighestClear != 0
                || _testSave.CharacterMaterials.Count != 0)
            {
                throw new InvalidOperationException("Ultimate failure must spend one attempt without clearing or granting rewards.");
            }
            Debug.Log("Dungeon MCP unsafe-zone PASS: leaving the shield before impact caused death and a failure settlement.");
            Stop();
            return;
        }
        int[] materialDetails = { 0, 1, 2, 3, 5, 4 };
        bool hasReward = Dungeon == 7
            ? HasBalance(0, 0, 1000) && HasBalance(0, 1, 1)
            : HasBalance(2, materialDetails[Dungeon], 1);
        object progression = typeof(GameManager).GetProperty("Dungeons", NON_PUBLIC).GetValue(GameManager.Instance);
        bool nextStage = (bool)progression.GetType().GetMethod("CanEnter", NON_PUBLIC).Invoke(progression,
            new[] { (object)Dungeon, 2, progression.GetType().GetProperty("Now", NON_PUBLIC).GetValue(progression) });
        if (_saveCount != 1 || record?.Attempts != 1 || record.HighestClear != 1 || !hasReward || !nextStage)
        {
            throw new InvalidOperationException($"Dungeon {Dungeon}: reward, clear or entry count mismatch.");
        }

        string attacks = Dungeon < 6 ? $"; {FirstAttacks[Dungeon]}/{SecondAttacks[Dungeon]}/ultimate+shield" : "";
        Debug.Log($"Dungeon MCP PASS: monster {21 + Dungeon}, 20 choices, clear, reward, attempt, stage 2{attacks}.");
        _index++;
        if (_index == Dungeons.Length)
        {
            Debug.Log("Dungeon MCP suite PASS: six elemental dungeons and currency dungeon.");
            Stop();
            return;
        }
        _deadline = EditorApplication.timeSinceStartup + 45;
        _step = 1;
        GameManager.Instance.StartAsyncLoad(SceneType.Lobby);
    }

    private static bool HasBalance(int type, int detail, int amount) =>
        _testSave.CharacterMaterials.Exists(item => item.ItemType == type && item.DetailType == detail && item.Amount == amount);

    private static void Stop()
    {
        SessionState.EraseBool(SESSION_KEY);
        SessionState.EraseBool(UNSAFE_KEY);
        EditorApplication.update -= Tick;
    }
}
