using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

internal static partial class DungeonUiSetup
{
    private const string ICONS = "Assets/04_Arts/00_Image/UI/Icon/Icon_Sheet_2.png";
    private const string BACKGROUND = "Assets/04_Arts/00_Image/Background/Lobby/BG_Dungeon.png";
    private const string BOTTOM_BAR = "Assets/03_Prefabs/UI/BottomBar.prefab";

    [MenuItem("Tools/First Ninja/Apply Dungeon UI Artwork")]
    private static void ApplyArtwork()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PREFAB);
        try
        {
            ApplyArtwork(root);
            PrefabUtility.SaveAsPrefabAsset(root, PREFAB);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void ApplyArtwork(GameObject root)
    {
        DungeonWindow window = root.GetComponentInChildren<DungeonWindow>(true);
        Transform screen = window.transform;
        Transform lobby = root.GetComponentInChildren<LobbyWindow>(true).transform;
        var font = screen.Find("Title").GetComponent<TextMeshProUGUI>().font;
        Sprite background = LoadArtwork(BACKGROUND);
        Sprite[] cards = { Sheet(5, 3), Sheet(5, 4), Sheet(5, 5) };
        Sprite[] details =
        {
            LoadArtwork(BACKGROUND.Replace(".png", "_Element_Detailed.png")),
            LoadArtwork(BACKGROUND.Replace(".png", "_Equipment_Detailed.png")),
            LoadArtwork(BACKGROUND.Replace(".png", "_Currency_Detailed.png"))
        };

        Transform entry = lobby.Find("DungeonButton");
        Place(entry, new Vector2(.86f, .175f), new Vector2(1f, .247f));
        ApplyImage(entry.GetComponent<Image>(), Sheet(4, 0), Color.white);
        entry.Find("Label").gameObject.SetActive(false);
        Artwork(entry, "PortalIcon", Icon(47), new Vector2(.20f, .08f), new Vector2(.90f, .92f), true);

        Image backdrop = screen.Find("Background").GetComponent<Image>();
        ApplyImage(backdrop, background, new Color(.53f, .53f, .53f));
        backdrop.raycastTarget = false;
        screen.Find("Title").gameObject.SetActive(false);

        SetArray(window, "_categoryAttempts", ApplyCards(screen.Find("Categories"), cards, font));
        var elements = screen.Find("Elements");
        SetArray(window, "_locks", ApplyElements(elements));
        Image attempts = Artwork(elements, "ElementAttemptPlate", Sheet(5, 0),
            new Vector2(.20f, .145f), new Vector2(.80f, .215f));
        Artwork(attempts.transform, "AttemptCaption", Sheet(4, 5),
            new Vector2(.10f, .12f), new Vector2(.58f, .88f), true);
        SetReferences(window, ("_elementAttempts", Counter(attempts.transform, font, 70,
            new Vector2(.60f, 0f), new Vector2(.93f, 1f))));

        if (screen.Find("TopBar") == null)
        {
            Object.Instantiate(lobby.Find("TopBar"), screen, false).name = "TopBar";
        }
        if (screen.Find("BottomBar") == null)
        {
            var bar = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(BOTTOM_BAR), screen);
            bar.name = "BottomBar";
        }

        Transform back = screen.Find("Back");
        back.SetAsLastSibling();
        Place(back, new Vector2(.035f, .118f), new Vector2(.18f, .172f));

        Transform modal = screen.Find("EntryPopUp");
        Transform panel = modal.Find("Panel");
        ApplyImage(panel.GetComponent<Image>(), Sheet(4, 9), Color.white);
        ApplyImage(panel.Find("Close").GetComponent<Image>(), Icon(49), Color.white);
        panel.Find("Close/Label").gameObject.SetActive(false);
        ApplyImage(panel.Find("Enter").GetComponent<Image>(), Sheet(5, 1), Color.white);
        panel.Find("Enter/Label").GetComponent<TextMeshProUGUI>().color = Color.white;
        panel.Find("Picture").GetComponent<Image>().sprite = details[0];
        SetArray(modal.GetComponent<DungeonEntryPopUp>(), "_pictures", details);
        modal.SetAsLastSibling();
        screen.Find("Toast").SetAsLastSibling();
    }

    private static TextMeshProUGUI[] ApplyCards(Transform categories, Sprite[] cards, TMP_FontAsset font)
    {
        Place(categories, Vector2.zero, Vector2.one);
        var counts = new TextMeshProUGUI[cards.Length];
        for (int index = 0; index < cards.Length; index++)
        {
            Transform card = categories.Find($"Category_{index}");
            float bottom = .698f - .234f * index;
            Place(card, new Vector2(.145f, bottom), new Vector2(.925f, bottom + .145f));
            ApplyImage(card.GetComponent<Image>(), cards[index], Color.white);
            card.Find("Label").gameObject.SetActive(false);
            Artwork(card, "CardFrame", Sheet(4, 7), Vector2.zero, Vector2.one);
            Image name = Artwork(card, "NamePlate", Sheet(4, 6), new Vector2(.03f, .70f), new Vector2(.36f, .98f));
            Artwork(name.transform, "NameArt", Sheet(4, index + 2), new Vector2(.06f, .13f), new Vector2(.94f, .9f), true);
            Image attempts = Artwork(card, "AttemptPlate", Sheet(4, 6), new Vector2(.62f, .025f), new Vector2(.99f, .29f));
            Artwork(attempts.transform, "AttemptCaption", Sheet(4, 5), new Vector2(.03f, .13f), new Vector2(.51f, .9f), true);
            counts[index] = Counter(attempts.transform, font, 64, new Vector2(.51f, 0f), new Vector2(.97f, 1f));
        }
        return counts;
    }

    private static GameObject[] ApplyElements(Transform elements)
    {
        Place(elements, Vector2.zero, Vector2.one);
        Transform ringArea = elements.Find("RingArea")
            ?? Rect(elements, "RingArea", new Vector2(.07f, .255f), new Vector2(.93f, .745f));
        Sprite ring = Sheet(4, 8);
        Image diagram = Artwork(ringArea, "ElementDiagram", ring, Vector2.zero, Vector2.one);
        var fit = diagram.GetComponent<AspectRatioFitter>() ?? diagram.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = ring.rect.width / ring.rect.height;
        var centers = new[]
        {
            new Vector2(.5f, .472f), new Vector2(.5f, .875f), new Vector2(.875f, .582f),
            new Vector2(.731f, .125f), new Vector2(.125f, .582f), new Vector2(.270f, .125f)
        };
        int[] icons = { 40, 41, 42, 43, 45, 44 };
        var locks = new GameObject[centers.Length];
        for (int index = 0; index < centers.Length; index++)
        {
            Transform button = elements.Find($"Element_{index}") ?? diagram.transform.Find($"Element_{index}");
            button.SetParent(diagram.transform, false);
            Place(button, centers[index] - Vector2.one * .124f, centers[index] + Vector2.one * .124f);
            ApplyImage(button.GetComponent<Image>(), null, Color.clear);
            button.Find("Label").gameObject.SetActive(false);
            button.Find("Lock").gameObject.SetActive(false);
            Artwork(button, "ElementIcon", Icon(icons[index]), new Vector2(.17f, .17f), new Vector2(.83f, .83f), true);
            locks[index] = Artwork(button, "LockIcon", Icon(33), new Vector2(.18f, .18f),
                new Vector2(.82f, .82f), true).gameObject;
            locks[index].SetActive(false);
        }
        return locks;
    }

    private static Sprite Sheet(int sheet, int index) =>
        LoadSprite($"{ART}Etc_Sheet_{sheet}.png", $"Etc_Sheet_{sheet}_{index}");

    private static Sprite Icon(int index) => LoadSprite(ICONS, $"Icon_Sheet_2_{index}");

    private static Sprite LoadArtwork(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path)
        ?? throw new System.InvalidOperationException($"던전 이미지를 찾을 수 없습니다. {path}");

    private static Sprite LoadSprite(string path, string name) =>
        AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault(sprite => sprite.name == name)
        ?? throw new System.InvalidOperationException($"스프라이트를 찾을 수 없습니다. {path} / {name}");

    private static Image Artwork(Transform parent, string name, Sprite sprite, Vector2 min, Vector2 max,
        bool preserveAspect = false)
    {
        Image image = parent.Find(name)?.GetComponent<Image>() ?? MakeImage(parent, name, min, max, Color.white);
        Place(image.transform, min, max);
        ApplyImage(image, sprite, Color.white);
        image.preserveAspect = preserveAspect;
        image.raycastTarget = false;
        return image;
    }

    private static void ApplyImage(Image image, Sprite sprite, Color color)
    {
        image.sprite = sprite;
        image.color = color;
        image.type = sprite != null && sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
    }

    private static TextMeshProUGUI Counter(Transform parent, TMP_FontAsset font, int size, Vector2 min, Vector2 max)
    {
        var counter = parent.Find("Count")?.GetComponent<TextMeshProUGUI>()
            ?? Label(parent, "Count", "", font, size, min, max, Color.white);
        counter.enableAutoSizing = true;
        counter.fontSizeMin = 24f;
        counter.fontSizeMax = size;
        return counter;
    }

    private static void Place(Transform transform, Vector2 min, Vector2 max)
    {
        var rect = (RectTransform)transform;
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
