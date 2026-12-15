using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

internal static class DungeonMonsterSetup
{
    private const string ART = "Assets/04_Arts/00_Image/Monster";
    private const string ANIMATIONS = "Assets/07_Animations/Monster";
    private const string PREFABS = "Assets/03_Prefabs/Monster";
    private const string SCENE = "Assets/01_Scenes/02_Game_Scene.unity";
    private static readonly string[] Names =
    {
        "NeutralDragon", "FireDragon", "WaterDragon", "WoodDragon",
        "WindDragon", "EarthDragon", "IronOre", "SilverPig"
    };

    [MenuItem("Tools/First Ninja/Connect Dungeon Dragon Attacks")]
    private static void ConnectDragonAttacks()
    {
        foreach (string name in Names.Take(6))
        {
            string path = $"{ANIMATIONS}/{name}_Dungeon.controller";
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(path);
                AnimatorStateMachine states = controller.layers[0].stateMachine;
                AnimatorState move = states.AddState("Move");
                move.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{ANIMATIONS}/{name}_Move.anim");
                states.defaultState = move;

                AddDragonState(controller, states, move, name, "Attack", "Attack1", true);
                AddDragonState(controller, states, move, name, "AttackSecond", "Attack2", true);
                AddDragonState(controller, states, move, name, "UltimateRise", "Attack3_Rise", false);
                AddDragonState(controller, states, move, name, "UltimateLand", "Attack3_Land", true);
                AddDragonState(controller, states, move, name, "Death", "Death", false);
            }

            using var prefab = new PrefabUtility.EditPrefabContentsScope($"{PREFABS}/{name}.prefab");
            prefab.prefabContentsRoot.GetComponent<Animator>().runtimeAnimatorController = controller;
        }
        AssetDatabase.SaveAssets();
    }

    private static void AddDragonState(AnimatorController controller, AnimatorStateMachine states,
        AnimatorState move, string name, string trigger, string action, bool returnsToMove)
    {
        string path = $"{ANIMATIONS}/{name}_{action}.anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            Sprite[] frames = GetFrames(name, action);
            if (frames.Length == 0)
            {
                string alt = action == "Attack3_Land" ? "Attack3_Slam" : "Attack3_RiseFullBody";
                frames = GetFrames(name, alt);
            }
            if (frames.Length == 0)
            {
                throw new InvalidOperationException($"{name} {action} 스프라이트가 없습니다.");
            }
            clip = CreateClip(frames, false);
            AssetDatabase.CreateAsset(clip, path);
        }

        controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
        AnimatorState state = states.AddState(trigger);
        state.motion = clip;
        AnimatorStateTransition start = states.AddAnyStateTransition(state);
        start.duration = 0f;
        start.canTransitionToSelf = false;
        start.AddCondition(AnimatorConditionMode.If, 0f, trigger);
        if (returnsToMove)
        {
            AnimatorStateTransition finish = state.AddTransition(move);
            finish.hasExitTime = true;
            finish.exitTime = 1f;
            finish.duration = 0f;
        }
    }

    [MenuItem("Tools/First Ninja/Create Dungeon Monsters")]
    private static void Build()
    {
        var scene = EditorSceneManager.OpenScene(SCENE);
        BattleSession session = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<BattleSession>(true)).Single();
        RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            $"{ANIMATIONS}/Slime/Slime_Battle.controller");
        var serialized = new SerializedObject(session);
        SerializedProperty monsters = serialized.FindProperty("_monsterPrefabs");
        monsters.arraySize = 20 + Names.Length;
        for (int index = 0; index < Names.Length; index++)
        {
            monsters.GetArrayElementAtIndex(20 + index).objectReferenceValue =
                CreateMonster(Names[index], 21 + index, controller);
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    private static DungeonMonster CreateMonster(string name, int id, RuntimeAnimatorController template)
    {
        string prefabPath = $"{PREFABS}/{name}.prefab";
        DungeonMonster existing = AssetDatabase.LoadAssetAtPath<DungeonMonster>(prefabPath);
        if (existing != null)
        {
            return existing;
        }

        var root = new GameObject(name);
        try
        {
            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = GetFrames(name, "Move")[0];
            Animator animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = CreateController(name, id, template);
            root.AddComponent<MonsterController>();
            root.AddComponent<MonsterAttack>();
            DungeonMonster monster = root.AddComponent<DungeonMonster>();
            var serialized = new SerializedObject(monster);
            serialized.FindProperty("_dataId").intValue = id;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(root, prefabPath).GetComponent<DungeonMonster>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static RuntimeAnimatorController CreateController(string name, int id, RuntimeAnimatorController template)
    {
        var controller = new AnimatorOverrideController(template);
        foreach (AnimationClip clip in template.animationClips)
        {
            string action = clip.name.Substring(clip.name.LastIndexOf('_') + 1);
            string suffix = action == "Attack" && id <= 26 ? "Attack1" : action;
            Sprite[] frames = GetFrames(name, suffix);
            if (frames.Length == 0)
            {
                frames = GetFrames(name, "Move");
            }

            AnimationClip replacement = CreateClip(frames, action == "Move");
            string path = $"{ANIMATIONS}/{name}_{action}.anim";
            AssetDatabase.CreateAsset(replacement, path);
            controller[clip] = replacement;
        }

        AssetDatabase.CreateAsset(controller, $"{ANIMATIONS}/{name}_Battle.overrideController");
        return controller;
    }

    private static AnimationClip CreateClip(Sprite[] frames, bool isLooping)
    {
        var clip = new AnimationClip { frameRate = 12 };
        var keys = new ObjectReferenceKeyframe[frames.Length + 1];
        for (int index = 0; index < keys.Length; index++)
        {
            keys[index] = new ObjectReferenceKeyframe
            {
                time = index / clip.frameRate,
                value = frames[Math.Min(index, frames.Length - 1)]
            };
        }
        AnimationUtility.SetObjectReferenceCurve(clip,
            EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = isLooping;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        return clip;
    }

    private static Sprite[] GetFrames(string name, string action) =>
        AssetDatabase.LoadAllAssetsAtPath($"{ART}/{name}/{name}_{action}.png").OfType<Sprite>()
            .OrderBy(sprite => int.TryParse(sprite.name.Split('_').Last(), out int frame) ? frame : 0).ToArray();
}
