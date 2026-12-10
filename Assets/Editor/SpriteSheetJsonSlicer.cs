using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class SpriteSheetJsonSlicer
{
    private const string MENU_PATH = "Tools/Sprite Sheet JSON Slicer";

    [Serializable]
    private sealed class SheetLayout
    {
        public int width;
        public int height;
        public SpriteRegion[] sprites;
    }

    [Serializable]
    private sealed class SpriteRegion
    {
        public string name;
        public int x;
        public int y;
        public int width;
        public int height;
    }

    [MenuItem(MENU_PATH, true)]
    private static bool CanSliceSelectedSheet()
    {
        return GetSelectedImporter() != null;
    }

    [MenuItem(MENU_PATH)]
    private static void SliceSelectedSheet()
    {
        TextureImporter importer = GetSelectedImporter();
        if (importer == null)
            return;

        string jsonPath = EditorUtility.OpenFilePanel("스프라이트 시트 좌표 JSON 선택", "", "json");
        if (string.IsNullOrEmpty(jsonPath))
            return;

        try
        {
            ValidateFileNames(importer.assetPath, jsonPath);
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            string sheetName = Path.GetFileNameWithoutExtension(importer.assetPath);
            SpriteRect[] slices = ReadSlices(File.ReadAllText(jsonPath), sheetName, width, height, out string[] legacyNames);
            ApplySlices(importer, slices, legacyNames, width, height);
            EditorUtility.DisplayDialog("스프라이트 시트", $"{slices.Length}개의 스프라이트를 적용했습니다.", "확인");
        }
        catch (Exception error)
        {
            EditorUtility.DisplayDialog("스프라이트 시트 분할 실패", error.Message, "확인");
        }
    }

    private static TextureImporter GetSelectedImporter()
    {
        if (Selection.objects.Length != 1 || !(Selection.activeObject is Texture2D))
            return null;

        string path = AssetDatabase.GetAssetPath(Selection.activeObject);
        if (!path.StartsWith("Assets/", StringComparison.Ordinal) ||
            !string.Equals(Path.GetExtension(path), ".png", StringComparison.OrdinalIgnoreCase))
            return null;

        return AssetImporter.GetAtPath(path) as TextureImporter;
    }

    private static void ValidateFileNames(string imagePath, string jsonPath)
    {
        string expectedName = Path.GetFileNameWithoutExtension(imagePath) + ".json";
        string actualName = Path.GetFileName(jsonPath);
        if (!string.Equals(Path.GetExtension(jsonPath), ".json", StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(Path.GetFileNameWithoutExtension(imagePath),
                Path.GetFileNameWithoutExtension(jsonPath), StringComparison.Ordinal))
            throw new FormatException($"PNG와 JSON의 이름이 일치해야 합니다.\n필요한 파일: {expectedName}\n선택한 파일: {actualName}");
    }

    private static SpriteRect[] ReadSlices(string json, string sheetName, int width, int height, out string[] legacyNames)
    {
        SheetLayout layout = JsonUtility.FromJson<SheetLayout>(json);
        if (layout == null || layout.width != width || layout.height != height)
            throw new FormatException("PNG 원본과 JSON에 기록된 시트 크기가 일치해야 합니다.");
        if (layout.sprites == null || layout.sprites.Length == 0)
            throw new FormatException("JSON에 스프라이트 영역이 없습니다.");

        var slices = new SpriteRect[layout.sprites.Length];
        legacyNames = new string[slices.Length];
        for (int i = 0; i < slices.Length; i++)
        {
            SpriteRegion region = layout.sprites[i];
            string spriteName = $"{sheetName}_{i}";
            if (region == null)
                throw new FormatException($"{spriteName}의 영역이 비어 있습니다.");
            if (region.width <= 0 || region.height <= 0 || region.x < 0 || region.y < 0 ||
                region.x > width - region.width || region.y > height - region.height)
                throw new FormatException($"{spriteName}의 영역이 PNG 범위를 벗어납니다.");

            legacyNames[i] = region.name;
            slices[i] = new SpriteRect
            {
                name = spriteName,
                rect = new Rect(region.x, height - region.y - region.height, region.width, region.height),
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f)
            };
        }

        return slices;
    }

    private static void ApplySlices(TextureImporter importer, SpriteRect[] slices, string[] legacyNames, int width, int height)
    {
        var factories = new SpriteDataProviderFactories();
        factories.Init();
        var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        if (provider == null)
            throw new InvalidOperationException("Unity의 2D Sprite 패키지를 확인하세요.");

        provider.InitSpriteEditorDataProvider();
        var nameProvider = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (nameProvider == null)
            throw new InvalidOperationException("스프라이트 이름과 ID를 등록할 수 없습니다.");

        var existing = new Dictionary<string, SpriteRect>(StringComparer.Ordinal);
        foreach (SpriteRect previous in provider.GetSpriteRects())
            existing[previous.name] = previous;

        var numberedNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (SpriteRect slice in slices)
            numberedNames.Add(slice.name);

        var pairs = new List<SpriteNameFileIdPair>(slices.Length);
        for (int i = 0; i < slices.Length; i++)
        {
            SpriteRect slice = slices[i];
            string legacyName = legacyNames[i];
            if (!existing.TryGetValue(slice.name, out SpriteRect previous) &&
                !string.IsNullOrEmpty(legacyName) && !numberedNames.Contains(legacyName) &&
                existing.TryGetValue(legacyName, out previous))
            {
                existing.Remove(legacyName);
            }

            if (previous != null)
            {
                slice.spriteID = previous.spriteID;
                slice.alignment = previous.alignment;
                slice.pivot = previous.pivot;
                slice.border = previous.border;
            }
            else
            {
                slice.spriteID = GUID.Generate();
            }

            pairs.Add(new SpriteNameFileIdPair(slice.name, slice.spriteID));
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = Math.Max(importer.maxTextureSize, Math.Max(width, height));
        provider.SetSpriteRects(slices);
        nameProvider.SetNameFileIdPairs(pairs);
        provider.Apply();
        importer.SaveAndReimport();
    }
}
