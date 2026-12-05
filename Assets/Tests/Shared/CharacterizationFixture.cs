using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

// Only objects created by this fixture are destroyed. Inactive behaviours never run
// GameManager.Awake (sceneLoaded) or UIController.Start (advertising).
public abstract class CharacterizationFixture
{
    private readonly List<GameObject> owned = new List<GameObject>();
    private readonly Dictionary<FieldInfo, object> original = new Dictionary<FieldInfo, object>();
    private float timeScale, fixedDeltaTime;
    private UnityEngine.Random.State randomState;
    private TMP_FontAsset font;

    [SetUp]
    public void CaptureState()
    {
        var sandbox = Environment.GetEnvironmentVariable("TBH_TEST_ROOT");
        if (!string.IsNullOrEmpty(sandbox))
        {
            var assets = System.IO.Path.GetFullPath(Application.dataPath);
            Assert.That(assets, Is.EqualTo(System.IO.Path.Combine(sandbox, "Assets")).IgnoreCase);
            Assert.That(Application.companyName, Is.EqualTo("BrownHoodFixtureLab"));
            Assert.That(Application.productName, Is.EqualTo("Phase342Offline"));
            Assert.That(Application.identifier, Is.EqualTo("org.brownhoodfixture.phase342"));
            Assert.That(Application.persistentDataPath.Replace('\\', '/'), Does.EndWith("/BrownHoodFixtureLab/Phase342Offline"));
        }

        timeScale = Time.timeScale;
        fixedDeltaTime = Time.fixedDeltaTime;
        randomState = UnityEngine.Random.state;
        foreach (var name in new[] { "GameManager", "UIController", "PlayerHealthController", "AudioManager", "PlayerMovementController" })
        {
            var type = Type.GetType(name + ", Assembly-CSharp", true);
            var field = type.GetField("instance", BindingFlags.Public | BindingFlags.Static);
            original.Add(field, field.GetValue(null));
        }
    }

    protected static void SetSingleton(string type, Component value)
    {
        Type.GetType(type + ", Assembly-CSharp", true).GetField("instance").SetValue(null, value);
    }

    protected GameObject NewObject(string name, bool rect = false)
    {
        var go = rect ? new GameObject(name, typeof(RectTransform)) : new GameObject(name);
        owned.Add(go);
        go.SetActive(false);
        return go;
    }

    protected Component NewLabel()
    {
        if (font == null)
        {
#if UNITY_EDITOR
            // Only read the TMP distribution's source TTF. The SDF, texture and material
            // returned by CreateFontAsset are new for every fixture.
            var source = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
            Assert.That(source, Is.Not.Null, "The TMP source TTF must be available in the test project.");
            font = TMP_FontAsset.CreateFontAsset(source);
#else
            font = TMP_FontAsset.CreateFontAsset("Arial", "Regular");
#endif
            Assert.That(font, Is.Not.Null, "Could not allocate a private TMP font.");
            font.hideFlags = HideFlags.DontSave;
            font.material.hideFlags = HideFlags.DontSave;
            foreach (var atlas in font.atlasTextures) atlas.hideFlags = HideFlags.DontSave;
        }
        var label = NewObject("Test label", true).AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.fontSharedMaterial = font.material;
        return label;
    }

    [TearDown]
    public void RestoreState()
    {
        try
        {
            for (int i = owned.Count - 1; i >= 0; --i)
                if (owned[i] != null) Object.DestroyImmediate(owned[i]);
        }
        finally
        {
            owned.Clear();
            try
            {
                // TMP_FontAsset.OnDestroy releases the privately allocated atlases and material.
                if (font != null) Object.DestroyImmediate(font);
                font = null;
            }
            finally
            {
                foreach (var pair in original) pair.Key.SetValue(null, pair.Value);
                original.Clear();
                Time.timeScale = timeScale;
                Time.fixedDeltaTime = fixedDeltaTime;
                UnityEngine.Random.state = randomState;
            }
        }
    }
}
