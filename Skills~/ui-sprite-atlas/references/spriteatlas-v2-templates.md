# SpriteAtlas V2 Reference Templates (Unity 6)

All templates use the Unity 6 **SpriteAtlas V2** (`.spriteatlasv2`) API and strictly separate Editor authoring (`SpriteAtlasAsset` + `SpriteAtlasImporter`) from Runtime access (`SpriteAtlas` + `SpriteAtlasManager`).

---

## Template 1: Built-in UI Prebuild Generator (Option A — Default)

Place in `Assets/Editor/SpriteAtlas/UISpriteAtlasPrebuild.cs`.

```csharp
// [UNITY-SKILL:SPRITEATLAS]
// [TYPE:PREBUILD-BUILTIN]
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

public sealed class UISpriteAtlasPrebuild : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;
        if (EditorSettings.spritePackerMode == SpritePackerMode.Disabled)
        {
            Debug.LogError("[UISpriteAtlas] SpritePackerMode is still Disabled. Atlases will not pack.");
            return;
        }

        // Customize folders to match your project's UI structure
        BuildAtlasFromFolder(
            spriteFolder: "Assets/Art/UI/Generated",
            atlasPath: "Assets/Atlases/UI_Generated.spriteatlasv2",
            includeInBuild: true,
            isNineSliceUI: true);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    static bool IsValidProjectSprite(string assetPath)
    {
        return !string.IsNullOrEmpty(assetPath)
            && assetPath.StartsWith("Assets/")
            && !assetPath.Contains("/Packages/");
    }

    static void BuildAtlasFromFolder(string spriteFolder, string atlasPath, bool includeInBuild, bool isNineSliceUI)
    {
        if (!AssetDatabase.IsValidFolder(spriteFolder))
        {
            Debug.LogWarning($"[UISpriteAtlas] Folder not found, skipping: {spriteFolder}");
            return;
        }

        Object[] sprites = AssetDatabase.FindAssets("t:Sprite", new[] { spriteFolder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(IsValidProjectSprite)
            .Select(AssetDatabase.LoadAssetAtPath<Sprite>)
            .Where(s => s != null)
            .Cast<Object>()
            .ToArray();

        if (sprites.Length == 0)
        {
            Debug.LogWarning($"[UISpriteAtlas] No sprites in {spriteFolder}");
            return;
        }

        SpriteAtlasAsset atlasAsset;
        if (File.Exists(atlasPath))
        {
            atlasAsset = SpriteAtlasAsset.Load(atlasPath);
            var runtimeAtlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath);
            if (runtimeAtlas != null)
            {
                var existing = runtimeAtlas.GetPackables();
                if (existing != null && existing.Length > 0)
                    atlasAsset.Remove(existing);
            }
        }
        else
        {
            atlasAsset = new SpriteAtlasAsset();
            string dir = Path.GetDirectoryName(atlasPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        }

        atlasAsset.Add(sprites);
        SpriteAtlasAsset.Save(atlasAsset, atlasPath);
        AssetDatabase.ImportAsset(atlasPath);

        ConfigureImporter(atlasPath, includeInBuild, isNineSliceUI);
        Debug.Log($"[UISpriteAtlas] Packed {sprites.Length} sprites -> {atlasPath} (includeInBuild={includeInBuild})");
    }

    static void ConfigureImporter(string atlasPath, bool includeInBuild, bool isNineSliceUI)
    {
        var importer = AssetImporter.GetAtPath(atlasPath) as SpriteAtlasImporter;
        if (importer == null) return;

        var tex = importer.textureSettings;
        tex.filterMode = FilterMode.Bilinear;
        tex.generateMipMaps = false;
        importer.textureSettings = tex;

        var pack = importer.packingSettings;
        pack.padding = 4;
        pack.enableRotation = false;
        pack.enableTightPacking = !isNineSliceUI;
        pack.enableAlphaDilation = true;
        importer.packingSettings = pack;

        SetPlatform(importer, "Android", TextureImporterFormat.ASTC_6x6, 2048);
        SetPlatform(importer, "iOS", TextureImporterFormat.ASTC_4x4, 2048);

        importer.includeInBuild = includeInBuild;
        importer.SaveAndReimport();
    }

    static void SetPlatform(SpriteAtlasImporter importer, string platform, TextureImporterFormat format, int maxSize)
    {
        importer.SetPlatformSettings(new TextureImporterPlatformSettings
        {
            name = platform,
            overridden = true,
            maxTextureSize = maxSize,
            format = format,
        });
    }
}
```

---

## Template 2: Addressables Late-Binding Triad (Option B)

When using Addressables (`includeInBuild = false`), **all three scripts** are required:

1. **Prebuild (`Assets/Editor/SpriteAtlas/UISpriteAtlasAddressablesPrebuild.cs`)**:
   - Same as Template 1 with `includeInBuild: false`, then registers each generated `.spriteatlasv2` GUID in `AddressableAssetSettingsDefaultObject.Settings.DefaultGroup` with `entry.address = Path.GetFileNameWithoutExtension(atlasPath)`.
2. **Postprocess (`Assets/Editor/SpriteAtlas/BuildAddressablesPostprocess.cs`)**:
   - Implements `IPostprocessBuildWithReport` and calls `AddressableAssetSettings.BuildPlayerContent()` (guarded with `#if UNITY_ADDRESSABLES`).
3. **Runtime Loader (`Assets/Scripts/UI/SpriteAtlasLateBindingLoader.cs`)**:
   - Subscribes to `SpriteAtlasManager.atlasRequested` in `OnEnable` and unsubscribes in `OnDisable`:

```csharp
// [UNITY-SKILL:SPRITEATLAS]
// [TYPE:RUNTIME-LATEBINDING]
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;
#if UNITY_ADDRESSABLES
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
#endif

public sealed class SpriteAtlasLateBindingLoader : MonoBehaviour
{
#if UNITY_ADDRESSABLES
    readonly Dictionary<string, AsyncOperationHandle<SpriteAtlas>> handles = new();
#endif

    void OnEnable() => SpriteAtlasManager.atlasRequested += OnAtlasRequested;
    void OnDisable() => SpriteAtlasManager.atlasRequested -= OnAtlasRequested;

    void OnDestroy()
    {
#if UNITY_ADDRESSABLES
        foreach (var kv in handles)
            if (kv.Value.IsValid()) Addressables.Release(kv.Value);
        handles.Clear();
#endif
    }

    void OnAtlasRequested(string tag, Action<SpriteAtlas> callback)
    {
#if UNITY_ADDRESSABLES
        if (handles.TryGetValue(tag, out var existing) && existing.IsDone && existing.Result != null)
        {
            callback(existing.Result);
            return;
        }

        var handle = Addressables.LoadAssetAsync<SpriteAtlas>(tag);
        handles[tag] = handle;
        handle.Completed += op =>
        {
            if (op.Status == AsyncOperationStatus.Succeeded)
                callback(op.Result);
            else
                Debug.LogError($"[UISpriteAtlas] Failed to load addressable atlas '{tag}'.");
        };
#else
        Debug.LogWarning($"[UISpriteAtlas] Addressables not installed; cannot late-bind '{tag}'.");
#endif
    }
}
```

---

## Template 3: Master + Variant Atlas (HD / SD Resolution)

```csharp
static void CreateVariantAtlas(string masterAtlasPath, string variantAtlasPath, float scale = 0.5f)
{
    var master = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(masterAtlasPath);
    if (master == null)
    {
        Debug.LogError($"[UISpriteAtlas] Master atlas not found: {masterAtlasPath}");
        return;
    }

    var variant = new SpriteAtlasAsset();
    variant.SetIsVariant(true);
    variant.SetMasterAtlas(master);
    SpriteAtlasAsset.Save(variant, variantAtlasPath);
    AssetDatabase.ImportAsset(variantAtlasPath);

    var importer = AssetImporter.GetAtPath(variantAtlasPath) as SpriteAtlasImporter;
    if (importer != null)
    {
        importer.variantMultiplier = scale;
        importer.SaveAndReimport();
    }
}
```

---

## Common SpriteAtlas V2 Pitfalls

| Mistake | Fix |
|---|---|
| `new SpriteAtlas()` in editor code | Use `new SpriteAtlasAsset()` + `SpriteAtlasAsset.Save(...)` |
| File ends in `.spriteatlas` | Always use `.spriteatlasv2` for V2 |
| Atlas imports cleanly but never packs | Set `EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2` and verify it is not `Disabled` |
| 9-slice UI buttons look distorted after packing | Set `packingSettings.enableRotation = false` and `packingSettings.enableTightPacking = false` |
| Dark border halo around UI icons | Set `packingSettings.enableAlphaDilation = true` and `padding = 4` |
| Packing built-in Unity sprites or `Packages/` sprites | Filter asset paths with `path.StartsWith("Assets/")` |
