using System.IO;
using SlotGame.Data;
using SlotGame.Gameplay;
using SlotGame.Hud;
using SlotGame.Visuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Builds everything the game needs from the scripts alone: placeholder art, symbol and
    /// config assets, the cell prefab and Assets/Scenes/Main.unity. It runs once on its own
    /// when the project has no Main scene, and again from Slot Game > Build Project.
    /// Existing symbol, pay table and config assets are kept, so tuning survives a rebuild.
    /// Slot Game > Rebuild Everything deletes them first, which fixes "script missing" errors.
    /// The lever, particles, lights and camera filter draw themselves at runtime, so the scene
    /// only holds empty anchors for them.
    /// </summary>
    public static class SlotProjectBuilder
    {
        private const string ArtDir = "Assets/Art/Symbols";
        private const string ConfigDir = "Assets/Config";
        private const string PrefabDir = "Assets/Prefabs";
        private const string SceneDir = "Assets/Scenes";
        private const string ScenePath = SceneDir + "/Main.unity";
        private const string PrefabPath = PrefabDir + "/SymbolView.prefab";
        private const string AutoBuildKey = "SlotGame.AutoBuildTried";

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        [InitializeOnLoadMethod]
        private static void AutoBuildOnFirstImport()
        {
            EditorApplication.delayCall += () =>
            {
                if (SessionState.GetBool(AutoBuildKey, false)) return;
                if (Application.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
                if (File.Exists(ScenePath)) return;

                SessionState.SetBool(AutoBuildKey, true);
                Build();
            };
        }

        [MenuItem("Slot Game/Rebuild Everything (resets assets)")]
        public static void RebuildEverything()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Slot Game: leave Play mode before rebuilding.");
                return;
            }

            bool go = EditorUtility.DisplayDialog("Rebuild everything",
                "This deletes Assets/Config, Assets/Prefabs and Assets/Scenes and creates them again. " +
                "Your symbol images in Assets/Art are kept, but any weights or payouts you changed go back to the defaults.",
                "Rebuild", "Cancel");
            if (!go) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AssetDatabase.DeleteAsset(ConfigDir);
            AssetDatabase.DeleteAsset(PrefabDir);
            AssetDatabase.DeleteAsset(SceneDir);
            AssetDatabase.Refresh();
            Build();
        }

        [MenuItem("Slot Game/Build Project")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Slot Game: leave Play mode before building.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolder(ArtDir);
            EnsureFolder(ConfigDir);
            EnsureFolder(PrefabDir);
            EnsureFolder(SceneDir);

            SymbolData[] symbols = EnsureSymbols();
            PayTable payTable = EnsurePayTable();
            SlotConfig config = EnsureConfig(symbols, payTable);
            SymbolView cellPrefab = EnsureSymbolPrefab();
            BuildScene(config, cellPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Slot Game: project built. Open " + ScenePath + " and press Play.");
        }

        [MenuItem("Slot Game/Run 1M Spin Simulation")]
        public static void RunSimulation()
        {
            string[] guids = AssetDatabase.FindAssets("t:SlotConfig");
            if (guids.Length == 0)
            {
                Debug.LogError("Slot Game: no SlotConfig found. Run Slot Game > Build Project first.");
                return;
            }

            var config = AssetDatabase.LoadAssetAtPath<SlotConfig>(AssetDatabase.GUIDToAssetPath(guids[0]));
            string error;
            if (!config.Validate(out error))
            {
                Debug.LogError("Slot Game: " + error);
                return;
            }

            int count = config.Symbols.Count;
            var names = new string[count];
            for (int i = 0; i < count; i++) names[i] = config.Symbols[i].Id;
            int[] weights = config.BuildWeights();
            int[] multipliers = config.BuildMultipliers();

            var picker = new SymbolPicker(weights);
            var evaluator = new WinEvaluator(multipliers);
            SimulationResult result = SlotSimulator.Run(1000000, config.ReelCount, picker, evaluator, config.Bet, new RngService());

            string report = SimulationReport.ToMarkdown(result, names, weights, multipliers, config.ReelCount, config.Bet);
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string path = Path.Combine(projectRoot, "SimulationReport.md");
            File.WriteAllText(path, report);
            Debug.Log("Slot Game: simulation finished, report written to " + path + "\n" + report);
        }

        // ---------------------------------------------------------------- assets

        private static SymbolData[] EnsureSymbols()
        {
            int count = SlotDefaults.Names.Length;
            var symbols = new SymbolData[count];

            for (int i = 0; i < count; i++)
            {
                string name = SlotDefaults.Names[i];
                string png = ArtDir + "/" + name + ".png";

                if (!File.Exists(png))
                {
                    Texture2D tex = PlaceholderArt.Draw(name);
                    File.WriteAllBytes(png, tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);
                }
                AssetDatabase.ImportAsset(png, ImportAssetOptions.ForceUpdate);
                ConfigureSprite(png);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(png);

                string assetPath = ConfigDir + "/Symbol_" + name + ".asset";
                var data = AssetDatabase.LoadAssetAtPath<SymbolData>(assetPath);
                bool created = data == null;
                if (created)
                {
                    data = ScriptableObject.CreateInstance<SymbolData>();
                    AssetDatabase.CreateAsset(data, assetPath);
                }

                var so = new SerializedObject(data);
                SerializedProperty id = so.FindProperty("id");
                if (created || string.IsNullOrEmpty(id.stringValue)) id.stringValue = name;
                SerializedProperty spriteProp = so.FindProperty("sprite");
                if (spriteProp.objectReferenceValue == null) spriteProp.objectReferenceValue = sprite;
                if (created) so.FindProperty("weight").intValue = SlotDefaults.Weights[i];
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(data);

                symbols[i] = data;
            }
            return symbols;
        }

        private static void ConfigureSprite(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;

            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; dirty = true; }
            if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (!Mathf.Approximately(importer.spritePixelsPerUnit, 100f)) { importer.spritePixelsPerUnit = 100f; dirty = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
            if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; dirty = true; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; dirty = true; }
            if (dirty) importer.SaveAndReimport();
        }

        private static PayTable EnsurePayTable()
        {
            string path = ConfigDir + "/PayTable.asset";
            var table = AssetDatabase.LoadAssetAtPath<PayTable>(path);
            if (table != null) return table;

            table = ScriptableObject.CreateInstance<PayTable>();
            AssetDatabase.CreateAsset(table, path);

            var so = new SerializedObject(table);
            SerializedProperty entries = so.FindProperty("entries");
            entries.arraySize = SlotDefaults.Names.Length;
            for (int i = 0; i < SlotDefaults.Names.Length; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("symbolId").stringValue = SlotDefaults.Names[i];
                entry.FindPropertyRelative("multiplier").intValue = SlotDefaults.Multipliers[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(table);
            return table;
        }

        private static SlotConfig EnsureConfig(SymbolData[] symbols, PayTable payTable)
        {
            string path = ConfigDir + "/SlotConfig.asset";
            var config = AssetDatabase.LoadAssetAtPath<SlotConfig>(path);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<SlotConfig>();
                AssetDatabase.CreateAsset(config, path);
            }

            var so = new SerializedObject(config);
            SerializedProperty list = so.FindProperty("symbols");
            if (list.arraySize == 0)
            {
                list.arraySize = symbols.Length;
                for (int i = 0; i < symbols.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = symbols[i];
            }
            SerializedProperty table = so.FindProperty("payTable");
            if (table.objectReferenceValue == null) table.objectReferenceValue = payTable;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
            return config;
        }

        private static SymbolView EnsureSymbolPrefab()
        {
            const float padding = 12f;

            var root = new GameObject("SymbolView", typeof(RectTransform), typeof(SymbolView));
            ((RectTransform)root.transform).sizeDelta = new Vector2(SlotLayout.CellSize, SlotLayout.CellSize);

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(root.transform, false);
            var iconRect = (RectTransform)iconGo.transform;
            iconRect.anchorMin = Vector2.zero;
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = new Vector2(padding, padding);
            iconRect.offsetMax = new Vector2(-padding, -padding);

            var icon = iconGo.GetComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            var so = new SerializedObject(root.GetComponent<SymbolView>());
            so.FindProperty("icon").objectReferenceValue = icon;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return saved.GetComponent<SymbolView>();
        }

        // ---------------------------------------------------------------- scene

        private static void BuildScene(SlotConfig config, SymbolView cellPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Hex(0x0B0E1A);
            }

            // Canvas and event system
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            var canvasRect = (RectTransform)canvasGo.transform;

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem));
            AddInputModule(eventSystem);

            // Background
            Image background = NewImage("Background", canvasRect, Hex(0x101528), Vector2.zero, Vector2.zero);
            Stretch(background.rectTransform);

            // Stage: everything that shakes together
            RectTransform stage = NewRect("Stage", canvasRect);
            Stretch(stage);
            var shaker = stage.gameObject.AddComponent<ScreenShaker>();

            // Machine: frame, reels, payline
            int n = config.ReelCount;
            float cell = SlotLayout.CellSize;
            float spacing = SlotLayout.ReelSpacing;
            float frame = SlotLayout.FrameThickness;
            float reelsW = n * cell + (n - 1) * spacing;
            float reelsH = ReelMotion.Rows * cell;
            float machineW = reelsW + 2f * frame;
            float machineH = reelsH + 2f * frame;
            Vector2 machinePos = new Vector2(0f, 30f);

            RectTransform machine = NewRect("Machine", stage);
            Place(machine, Center, Center, machinePos, new Vector2(machineW, machineH));
            Image body = machine.gameObject.AddComponent<Image>();
            body.color = Hex(0x1A1F36);
            body.raycastTarget = false;

            var reels = new ReelController[n];
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) / 2f) * (cell + spacing);
                RectTransform reelRect = NewRect("Reel" + i, machine);
                Place(reelRect, Center, Center, new Vector2(x, 0f), new Vector2(cell, reelsH));
                Image reelBg = reelRect.gameObject.AddComponent<Image>();
                reelBg.color = Hex(0x0A0D1A);
                reelBg.raycastTarget = false;
                reelRect.gameObject.AddComponent<RectMask2D>();

                var controller = reelRect.gameObject.AddComponent<ReelController>();
                var so = new SerializedObject(controller);
                so.FindProperty("cellPrefab").objectReferenceValue = cellPrefab;
                so.ApplyModifiedPropertiesWithoutUndo();
                reels[i] = controller;
            }

            Color gold = Hex(0xC8962E);
            NewImage("FrameTop", machine, gold, new Vector2(0f, machineH / 2f - frame / 2f), new Vector2(machineW, frame));
            NewImage("FrameBottom", machine, gold, new Vector2(0f, -(machineH / 2f - frame / 2f)), new Vector2(machineW, frame));
            NewImage("FrameLeft", machine, gold, new Vector2(-(machineW / 2f - frame / 2f), 0f), new Vector2(frame, machineH));
            NewImage("FrameRight", machine, gold, new Vector2(machineW / 2f - frame / 2f, 0f), new Vector2(frame, machineH));

            Color red = new Color(1f, 0.22f, 0.22f, 0.9f);
            NewImage("Payline", machine, red, Vector2.zero, new Vector2(reelsW, 4f));
            Image arrowL = NewImage("PaylineMarkL", machine, red, new Vector2(-(machineW / 2f - frame / 2f), 0f), new Vector2(26f, 26f));
            Image arrowR = NewImage("PaylineMarkR", machine, red, new Vector2(machineW / 2f - frame / 2f, 0f), new Vector2(26f, 26f));
            arrowL.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            arrowR.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            // Marquee lights along the middle of the frame
            RectTransform marqueeRect = NewRect("Marquee", stage);
            Place(marqueeRect, Center, Center, machinePos, new Vector2(machineW - frame, machineH - frame));
            var marquee = marqueeRect.gameObject.AddComponent<MarqueeLights>();

            // Lever on the right, bracket touching the machine edge
            const float bracketLength = 130f;
            RectTransform leverRect = NewRect("Lever", stage);
            Place(leverRect, Center, Center, new Vector2(machineW / 2f + bracketLength, machinePos.y - 50f), Vector2.zero);
            var lever = leverRect.gameObject.AddComponent<LeverView>();

            // Particle layer, over the machine and the lever
            RectTransform particleRect = NewRect("Particles", stage);
            Stretch(particleRect);
            var particles = particleRect.gameObject.AddComponent<UiParticles>();

            // HUD
            RectTransform hudRect = NewRect("Hud", canvasRect);
            Stretch(hudRect);
            var hud = hudRect.gameObject.AddComponent<HudView>();

            Vector2 topLeft = new Vector2(0f, 1f), topRight = new Vector2(1f, 1f), topCenter = new Vector2(0.5f, 1f), midLeft = new Vector2(0f, 0.5f);
            Color white = Color.white;

            NewText("Title", hudRect, "SLOT GAME", 56, TextAnchor.MiddleCenter, Hex(0xFFC107), topCenter, topCenter, new Vector2(0f, -25f), new Vector2(700f, 70f)).fontStyle = FontStyle.Bold;
            Text credits = NewText("Credits", hudRect, "CREDITS", 52, TextAnchor.MiddleLeft, white, topLeft, topLeft, new Vector2(60f, -40f), new Vector2(700f, 70f));
            Text lastWin = NewText("LastWin", hudRect, "LAST WIN", 52, TextAnchor.MiddleRight, Hex(0xFFD54F), topRight, topRight, new Vector2(-60f, -40f), new Vector2(700f, 70f));
            Text payTable = NewText("PayTable", hudRect, "PAYS", 38, TextAnchor.UpperLeft, Hex(0xD7DDF5), midLeft, midLeft, new Vector2(60f, 40f), new Vector2(480f, 380f));
            Text bet = NewText("Bet", hudRect, "BET", 44, TextAnchor.MiddleCenter, Hex(0xC9D2FF), Center, Center, new Vector2(0f, -345f), new Vector2(500f, 56f));
            Text hint = NewText("Hint", hudRect, "PULL THE LEVER  (or press Space)", 40, TextAnchor.MiddleCenter, Hex(0x8FA0D8), Center, Center, new Vector2(0f, -425f), new Vector2(1000f, 56f));

            RectTransform bannerRect = NewRect("WinBanner", hudRect);
            Place(bannerRect, Center, Center, new Vector2(0f, 405f), new Vector2(900f, 80f));
            var bannerGroup = bannerRect.gameObject.AddComponent<CanvasGroup>();
            bannerGroup.alpha = 0f;
            bannerGroup.interactable = false;
            bannerGroup.blocksRaycasts = false;
            Text bannerText = NewText("BannerText", bannerRect, "WIN", 64, TextAnchor.MiddleCenter, Hex(0xFFD54F), Center, Center, Vector2.zero, new Vector2(900f, 80f));
            bannerText.fontStyle = FontStyle.Bold;
            bannerText.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);

            // Out-of-credits overlay
            RectTransform overlay = NewRect("OutOfCredits", hudRect);
            Stretch(overlay);
            Image overlayBg = overlay.gameObject.AddComponent<Image>();
            overlayBg.color = new Color(0f, 0f, 0f, 0.78f);
            NewText("OutOfCreditsText", overlay, "OUT OF CREDITS", 90, TextAnchor.MiddleCenter, Hex(0xFF6B6B), Center, Center, new Vector2(0f, 60f), new Vector2(1200f, 120f));
            Button restart = NewButton("RestartButton", overlay, "RESTART", Hex(0xC8962E), new Vector2(0f, -70f), new Vector2(420f, 110f));
            overlay.gameObject.SetActive(false);

            var hudSo = new SerializedObject(hud);
            hudSo.FindProperty("creditsText").objectReferenceValue = credits;
            hudSo.FindProperty("betText").objectReferenceValue = bet;
            hudSo.FindProperty("lastWinText").objectReferenceValue = lastWin;
            hudSo.FindProperty("payTableText").objectReferenceValue = payTable;
            hudSo.FindProperty("bannerGroup").objectReferenceValue = bannerGroup;
            hudSo.FindProperty("bannerText").objectReferenceValue = bannerText;
            hudSo.FindProperty("outOfCreditsPanel").objectReferenceValue = overlay.gameObject;
            hudSo.FindProperty("hintText").objectReferenceValue = hint;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            // Camera filter: last, so it sits over everything
            RectTransform filterRect = NewRect("CameraFilter", canvasRect);
            Stretch(filterRect);
            var filter = filterRect.gameObject.AddComponent<CameraFilter>();

            // Game controller
            var game = new GameObject("Game", typeof(SlotMachine), typeof(FeedbackDirector), typeof(AudioSource));
            game.GetComponent<AudioSource>().playOnAwake = false;

            var feedbackSo = new SerializedObject(game.GetComponent<FeedbackDirector>());
            feedbackSo.FindProperty("particles").objectReferenceValue = particles;
            feedbackSo.FindProperty("filter").objectReferenceValue = filter;
            feedbackSo.FindProperty("marquee").objectReferenceValue = marquee;
            feedbackSo.FindProperty("shaker").objectReferenceValue = shaker;
            feedbackSo.FindProperty("lever").objectReferenceValue = lever;
            feedbackSo.FindProperty("machine").objectReferenceValue = machine;
            feedbackSo.ApplyModifiedPropertiesWithoutUndo();

            var gameSo = new SerializedObject(game.GetComponent<SlotMachine>());
            gameSo.FindProperty("config").objectReferenceValue = config;
            SerializedProperty reelList = gameSo.FindProperty("reels");
            reelList.arraySize = n;
            for (int i = 0; i < n; i++) reelList.GetArrayElementAtIndex(i).objectReferenceValue = reels[i];
            gameSo.FindProperty("hud").objectReferenceValue = hud;
            gameSo.FindProperty("lever").objectReferenceValue = lever;
            gameSo.FindProperty("restartButton").objectReferenceValue = restart;
            gameSo.FindProperty("feedback").objectReferenceValue = game.GetComponent<FeedbackDirector>();
            gameSo.FindProperty("audioSource").objectReferenceValue = game.GetComponent<AudioSource>();
            gameSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void AddInputModule(GameObject eventSystem)
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            System.Type type = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (type != null)
            {
                Component module = eventSystem.AddComponent(type);
                System.Reflection.MethodInfo assign = type.GetMethod("AssignDefaultActions");
                if (assign != null) assign.Invoke(module, null);
                return;
            }
#endif
            eventSystem.AddComponent<StandaloneInputModule>();
        }

        // ---------------------------------------------------------------- UI helpers

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Image NewImage(string name, Transform parent, Color color, Vector2 position, Vector2 size)
        {
            RectTransform rt = NewRect(name, parent);
            Place(rt, Center, Center, position, size);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text NewText(string name, Transform parent, string content, int fontSize, TextAnchor align, Color color,
                                    Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            RectTransform rt = NewRect(name, parent);
            Place(rt, anchor, pivot, position, size);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = UiFont.Get();
            text.text = content;
            text.fontSize = fontSize;
            text.alignment = align;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static Button NewButton(string name, Transform parent, string label, Color color, Vector2 position, Vector2 size)
        {
            Image image = NewImage(name, parent, color, position, size);
            image.raycastTarget = true;

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 1f);
            button.colors = colors;

            Text text = NewText(name + "Label", image.transform, label, 56, TextAnchor.MiddleCenter, Color.white, Center, Center, Vector2.zero, size);
            text.fontStyle = FontStyle.Bold;
            Stretch(text.rectTransform);
            return button;
        }

        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
        }
    }
}
