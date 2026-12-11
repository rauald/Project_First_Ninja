using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
internal static class DungeonArtworkCheck
{
    private const string KEY = "FirstNinja.DungeonArtworkCheck";
    private static int _step;
    private static double _next;
    private static double _deadline;
    private static Transform _window;
    private static bool _running;
    private static bool _previousRunInBackground;

    static DungeonArtworkCheck()
    {
        EditorApplication.playModeStateChanged += OnStateChanged;
    }

    [MenuItem("Tools/First Ninja/Arm Dungeon UI Artwork Verification")]
    private static void Arm()
    {
        if (EditorApplication.isPlaying)
        {
            throw new InvalidOperationException("Arm the dungeon artwork check from edit mode.");
        }

        EditorSceneManager.OpenScene("Assets/01_Scenes/00_Tilte_Scene.unity");
        SessionState.SetBool(KEY, true);
        Debug.Log("Dungeon artwork verification armed.");
    }

    private static void OnStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(KEY, false))
        {
            _previousRunInBackground = Application.runInBackground;
            Application.runInBackground = true;
            _running = true;
            _step = 0;
            _next = 0;
            _deadline = EditorApplication.timeSinceStartup + 30;
            EditorApplication.update += Tick;
        }
        else if (state == PlayModeStateChange.ExitingPlayMode)
        {
            Finish();
        }
    }

    private static void Tick()
    {
        double now = EditorApplication.timeSinceStartup;
        if (now < _next)
        {
            return;
        }
        _next = now + .32;
        try
        {
            if (now > _deadline)
            {
                throw new InvalidOperationException($"Dungeon UI did not reach verification step {_step}.");
            }
            if (CheckStep())
            {
                _step++;
            }
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            Finish();
        }
    }

    private static bool CheckStep()
    {
        switch (_step)
        {
            case 0:
                TitleScreen title = UnityEngine.Object.FindFirstObjectByType<TitleScreen>();
                if (title == null)
                {
                    return false;
                }
                title.SkipIntro();
                GameManager.Instance.StartAsyncLoad(SceneType.Lobby);
                return true;
            case 1:
                if (SceneManager.GetActiveScene().buildIndex != (int)SceneType.Lobby)
                {
                    return false;
                }
                LobbyWindow lobby = UnityEngine.Object.FindFirstObjectByType<LobbyWindow>();
                if (lobby == null)
                {
                    return false;
                }
                Transform portal = lobby.transform.Find("DungeonButton");
                RequireSprite(portal, "PortalIcon", "Icon_Sheet_2_47");
                Capture("lobby");
                return true;
            case 2:
                Click(UnityEngine.Object.FindFirstObjectByType<LobbyWindow>().transform, "DungeonButton");
                return true;
            case 3:
                _window = UnityEngine.Object.FindFirstObjectByType<DungeonWindow>().transform;
                RequireSprite(_window, "Background", "BG_Dungeon");
                for (int index = 0; index < 3; index++)
                {
                    string card = $"Categories/Category_{index}";
                    RequireSprite(_window, card, $"Etc_Sheet_5_{index + 3}");
                    if (!_window.Find(card + "/AttemptPlate/Count").GetComponent<TextMeshProUGUI>().text.Contains("/"))
                    {
                        throw new InvalidOperationException("Dungeon entry counter was not refreshed.");
                    }
                }
                Capture("categories");
                return true;
            case 4:
                Click(_window, "Categories/Category_0");
                return true;
            case 5:
                Transform diagram = _window.Find("Elements/RingArea/ElementDiagram");
                RequireSprite(_window, "Elements/RingArea/ElementDiagram", "Etc_Sheet_4_8");
                int[] ids = { 40, 41, 42, 43, 45, 44 };
                for (int index = 0; index < ids.Length; index++)
                {
                    RequireSprite(diagram, $"Element_{index}/ElementIcon", $"Icon_Sheet_2_{ids[index]}");
                    RequireSprite(diagram, $"Element_{index}/LockIcon", "Icon_Sheet_2_33");
                }
                int locks = Enumerable.Range(0, 6).Count(index =>
                    diagram.Find($"Element_{index}/LockIcon").gameObject.activeSelf);
                if (locks != (DateTime.Now.DayOfWeek == DayOfWeek.Sunday ? 0 : 5))
                {
                    throw new InvalidOperationException("Dungeon element locks did not match today's schedule.");
                }
                Capture("elements");
                return true;
            case 6:
                Click(_window, "Back");
                Click(_window, "Categories/Category_1");
                return true;
            case 7:
                RequireSprite(_window, "EntryPopUp/Panel/Picture", "BG_Dungeon_Equipment_Detailed");
                Capture("equipment-entry");
                return true;
            case 8:
                Click(_window, "EntryPopUp/Panel/Close");
                Click(_window, "Categories/Category_2");
                RequireSprite(_window, "EntryPopUp/Panel/Picture", "BG_Dungeon_Currency_Detailed");
                Click(_window, "EntryPopUp/Panel/Close");
                Click(_window, "Categories/Category_0");
                int open = DateTime.Now.DayOfWeek == DayOfWeek.Sunday ? 0 : (int)DateTime.Now.DayOfWeek - 1;
                Click(_window, $"Elements/RingArea/ElementDiagram/Element_{open}");
                RequireSprite(_window, "EntryPopUp/Panel/Picture", "BG_Dungeon_Element_Detailed");
                Debug.Log("Dungeon artwork PASS: lobby, category cards and counts, six elemental icons and locks, three entry panels.");
                Finish();
                return true;
            default:
                return false;
        }
    }

    private static void RequireSprite(Transform root, string path, string sprite)
    {
        if (root.Find(path)?.GetComponent<Image>()?.sprite?.name != sprite)
        {
            throw new InvalidOperationException($"Expected {sprite} at {path}.");
        }
    }

    private static void Click(Transform root, string path)
    {
        Button button = root.Find(path).GetComponent<Button>();
        if (!button.gameObject.activeInHierarchy || !button.interactable)
        {
            throw new InvalidOperationException($"Dungeon UI button {path} is unavailable.");
        }
        button.onClick.Invoke();
    }

    private static void Capture(string screen) =>
        ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetTempPath(), $"first-ninja-dungeon-{screen}.png"));

    private static void Finish()
    {
        EditorApplication.update -= Tick;
        SessionState.EraseBool(KEY);
        if (_running)
        {
            Application.runInBackground = _previousRunInBackground;
            _running = false;
        }
    }
}
