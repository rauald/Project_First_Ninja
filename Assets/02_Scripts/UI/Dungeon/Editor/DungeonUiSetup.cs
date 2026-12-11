using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

internal static partial class DungeonUiSetup
{
    private const string PREFAB = "Assets/03_Prefabs/Manager/UIManager.prefab";
    private const string ART = "Assets/04_Arts/00_Image/UI/Etc/";
    private static readonly Color INK = new(.13f, .08f, .06f);
    private static readonly Color PAPER = new(.96f, .85f, .66f);

    [MenuItem("Tools/First Ninja/Create Dungeon UI")]
    private static void Build()
    {
        using var scope = new PrefabUtility.EditPrefabContentsScope(PREFAB);
        GameObject root = scope.prefabContentsRoot;
        WindowManager manager = root.GetComponentInChildren<WindowManager>(true);
        if (manager.transform.Find("Dungeon_Window") != null)
        {
            return;
        }

        LobbyWindow lobby = root.GetComponentInChildren<LobbyWindow>(true);
        Sprite[] art = AssetDatabase.LoadAllAssetsAtPath(ART + "Etc_Sheet_5.png")
            .OfType<Sprite>().OrderBy(sprite => sprite.name).ToArray();
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/04_Arts/03_Fonts/Ansungtangmyun-Bold SDF.asset");

        Button entry = MakeButton(lobby.transform, "DungeonButton", "던전", font,
            new Vector2(.76f, .24f), new Vector2(.96f, .31f), art[0]);
        UnityEventTools.AddPersistentListener(entry.onClick, lobby.OpenDungeon);

        RectTransform screen = Rect(manager.transform, "Dungeon_Window", Vector2.zero, Vector2.one);
        DungeonWindow window = screen.gameObject.AddComponent<DungeonWindow>();
        MakeImage(screen, "Background", Vector2.zero, Vector2.one, new Color(.18f, .12f, .09f));
        Label(screen, "Title", "던전", font, 72, new Vector2(.15f, .85f), new Vector2(.85f, .96f), PAPER);
        Button back = MakeButton(screen, "Back", "뒤로", font, new Vector2(.04f, .05f), new Vector2(.25f, .11f));
        UnityEventTools.AddPersistentListener(back.onClick, window.Back);
        RectTransform categories = Rect(screen, "Categories", new Vector2(.09f, .18f), new Vector2(.91f, .83f));
        RectTransform elements = Rect(screen, "Elements", new Vector2(.09f, .18f), new Vector2(.91f, .83f));

        string[] categoriesNames = { "속성 던전", "장비 던전", "재화 던전" };
        for (int index = 0; index < categoriesNames.Length; index++)
        {
            float top = 1f - index / 3f;
            Button button = MakeButton(categories, $"Category_{index}", categoriesNames[index], font,
                new Vector2(0f, top - .29f), new Vector2(1f, top), art[index]);
            if (index == 0)
            {
                UnityEventTools.AddPersistentListener(button.onClick, window.ShowElements);
            }
            else
            {
                UnityEventTools.AddIntPersistentListener(button.onClick, window.OpenDungeon, index + 5);
            }
        }

        var locks = new GameObject[6];
        for (int index = 0; index < locks.Length; index++)
        {
            float left = index % 2 * .52f;
            float top = 1f - index / 2 / 3f;
            Button button = MakeButton(elements, $"Element_{index}", DungeonWindow.Names[index], font,
                new Vector2(left, top - .28f), new Vector2(left + .48f, top));
            UnityEventTools.AddIntPersistentListener(button.onClick, window.OpenDungeon, index);
            locks[index] = Label(button.transform, "Lock", "잠금", font, 32,
                Vector2.zero, new Vector2(1f, .27f), INK).gameObject;
        }

        RectTransform modal = Rect(screen, "EntryPopUp", Vector2.zero, Vector2.one);
        DungeonEntryPopUp popup = modal.gameObject.AddComponent<DungeonEntryPopUp>();
        MakeImage(modal, "Dimmer", Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, .78f));
        Image panel = MakeImage(modal, "Panel", new Vector2(.1f, .25f), new Vector2(.9f, .78f), PAPER);
        Transform content = panel.transform;
        Image picture = MakeImage(content, "Picture", new Vector2(.08f, .42f), new Vector2(.92f, .81f), Color.white);
        picture.preserveAspect = true;
        TextMeshProUGUI title = Label(content, "Name", "", font, 56,
            new Vector2(.12f, .84f), new Vector2(.86f, .98f), INK);
        TextMeshProUGUI stage = Label(content, "Stage", "", font, 44,
            new Vector2(.32f, .29f), new Vector2(.68f, .42f), INK);
        TextMeshProUGUI attempts = Label(content, "Attempts", "", font, 38,
            new Vector2(.1f, .17f), new Vector2(.9f, .29f), INK);
        Button previous = MakeButton(content, "Previous", "<", font, new Vector2(.13f, .29f), new Vector2(.30f, .42f));
        Button next = MakeButton(content, "Next", ">", font, new Vector2(.70f, .29f), new Vector2(.87f, .42f));
        Button close = MakeButton(content, "Close", "X", font, new Vector2(.85f, .87f), new Vector2(.99f, .99f));
        Button enter = MakeButton(content, "Enter", "입장", font, new Vector2(.27f, .03f), new Vector2(.73f, .16f));
        UnityEventTools.AddPersistentListener(previous.onClick, popup.PreviousStage);
        UnityEventTools.AddPersistentListener(next.onClick, popup.NextStage);
        UnityEventTools.AddPersistentListener(close.onClick, popup.Close);
        UnityEventTools.AddPersistentListener(enter.onClick, popup.Enter);
        SetReferences(popup, ("_window", window), ("_title", title), ("_stageLabel", stage),
            ("_attemptsLabel", attempts), ("_previous", previous), ("_next", next), ("_picture", picture));
        SetArray(popup, "_pictures", art.Skip(3).Take(3).ToArray());

        TextMeshProUGUI toast = Label(screen, "Toast", "", font, 42,
            new Vector2(.03f, .12f), new Vector2(.97f, .19f), Color.white);
        SetReferences(window, ("_categories", categories.gameObject), ("_elements", elements.gameObject),
            ("_entry", popup), ("_toast", toast));
        SetArray(window, "_locks", locks);
        var serializedManager = new SerializedObject(manager);
        SerializedProperty windows = serializedManager.FindProperty("_windows");
        windows.arraySize = (int)WindowType.Max;
        windows.GetArrayElementAtIndex((int)WindowType.Dungeon).objectReferenceValue = screen.gameObject;
        serializedManager.ApplyModifiedPropertiesWithoutUndo();

        elements.gameObject.SetActive(false);
        modal.gameObject.SetActive(false);
        toast.gameObject.SetActive(false);
        screen.gameObject.SetActive(false);
        ApplyArtwork(root);
    }

    private static void SetReferences(Object component, params (string Name, Object Value)[] references)
    {
        var serialized = new SerializedObject(component);
        foreach (var reference in references)
        {
            serialized.FindProperty(reference.Name).objectReferenceValue = reference.Value;
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetArray(Object component, string field, Object[] values)
    {
        var serialized = new SerializedObject(component);
        SerializedProperty property = serialized.FindProperty(field);
        property.arraySize = values.Length;
        for (int index = 0; index < values.Length; index++)
        {
            property.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static RectTransform Rect(Transform parent, string name, Vector2 min, Vector2 max)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.gameObject.layer = parent.gameObject.layer;
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static Image MakeImage(Transform parent, string name, Vector2 min, Vector2 max, Color color)
    {
        Image image = Rect(parent, name, min, max).gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    private static Button MakeButton(Transform parent, string name, string title, TMP_FontAsset font,
        Vector2 min, Vector2 max, Sprite sprite = null)
    {
        Image image = MakeImage(parent, name, min, max, sprite == null ? PAPER : Color.white);
        image.sprite = sprite;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        Label(image.transform, "Label", title, font, 48, Vector2.zero, Vector2.one,
            sprite == null ? INK : Color.white);
        return button;
    }

    private static TextMeshProUGUI Label(Transform parent, string name, string title, TMP_FontAsset font,
        int size, Vector2 min, Vector2 max, Color color)
    {
        var label = Rect(parent, name, min, max).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.text = title;
        label.color = color;
        label.raycastTarget = false;
        return label;
    }
}
