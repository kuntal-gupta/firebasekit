using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FirebaseKit.Editor
{
    /// <summary>Tools > Firebase Kit > Setup Window: SDK status, config files and settings in one place.</summary>
    public class FirebaseKitWindow : EditorWindow
    {
        internal const string SettingsFolder = "Assets/Resources/FirebaseKit";
        internal const string SettingsPath = SettingsFolder + "/FirebaseKitSettings.asset";

        private FirebaseKitSettings _settings;
        private SerializedObject _serialized;
        private Vector2 _scroll;
        private FirebaseConfigCheck.Result _android;
        private FirebaseConfigCheck.Result _ios;

        [MenuItem("Tools/Firebase Kit/Setup Window", priority = 1)]
        public static void Open()
        {
            var window = GetWindow<FirebaseKitWindow>("Firebase Kit");
            window.minSize = new Vector2(420, 480);
            window.Show();
        }

        [MenuItem("Tools/Firebase Kit/Select Settings", priority = 2)]
        public static void SelectSettings()
        {
            Selection.activeObject = LoadOrCreateSettings();
            EditorGUIUtility.PingObject(Selection.activeObject);
        }

        private void OnEnable()
        {
            _settings = LoadOrCreateSettings();
            _serialized = new SerializedObject(_settings);
            RefreshChecks();
        }

        private void OnFocus() => RefreshChecks();

        private void RefreshChecks()
        {
            _android = FirebaseConfigCheck.Check(FirebaseConfigCheck.AndroidFile);
            _ios = FirebaseConfigCheck.Check(FirebaseConfigCheck.IosFile);
        }

        private void OnGUI()
        {
            if (_settings == null || _serialized == null || _serialized.targetObject == null) OnEnable();
            _serialized.Update();

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            DrawSdkStatus();
            EditorGUILayout.Space(8);
            DrawConfigFiles();
            EditorGUILayout.Space(8);
            DrawSettings();
            EditorGUILayout.Space(8);
            DrawNotes();
            EditorGUILayout.EndScrollView();

            _serialized.ApplyModifiedProperties();
        }

        // ── SDK ────────────────────────────────────────────────────────────────
        private void DrawSdkStatus()
        {
            EditorGUILayout.LabelField("Firebase SDK", EditorStyles.boldLabel);
            foreach (var module in FirebaseKitModules.All)
            {
                var state = FirebaseKitModules.StateOf(module);
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(module.Name, GUILayout.Width(130));
                    string text;
                    switch (state)
                    {
                        case ModuleState.Active:      text = "✔ Installed"; break;
                        case ModuleState.NeedsDefine: text = "⚠ Found, define not set"; break;
                        default:                      text = module.Required ? "✖ Missing (required)" : "– Not installed"; break;
                    }
                    EditorGUILayout.LabelField(text);
                }
            }

            var needing = FirebaseKitModules.NeedingDefines();
            if (needing.Count > 0)
            {
                EditorGUILayout.HelpBox(
                    "These Firebase DLLs were found (a .unitypackage install), but Firebase Kit only turns a module on " +
                    "by itself for package installs. Add the scripting defines to use them:\n• " +
                    string.Join("\n• ", needing.Select(m => m.Define)), MessageType.Warning);
                if (GUILayout.Button("Add Scripting Defines (Android, iOS, Standalone)"))
                    FirebaseKitModules.AddDefines(needing);
            }

            if (FirebaseKitModules.StateOf(FirebaseKitModules.App) == ModuleState.Missing)
            {
                EditorGUILayout.HelpBox(
                    "Download the Firebase Unity SDK and add FirebaseApp plus the modules you want (Analytics, Crashlytics, " +
                    "Messaging) with Window > Package Manager > + > Add package from tarball, or import the .unitypackage files. " +
                    "Until then every Firebase Kit call is safe and does nothing.", MessageType.Info);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Download Firebase Unity SDK")) Application.OpenURL(FirebaseKitModules.DownloadUrl);
                    if (GUILayout.Button("Setup Guide")) Application.OpenURL(FirebaseKitModules.SetupDocsUrl);
                }
            }
        }

        // ── Config files ───────────────────────────────────────────────────────
        private void DrawConfigFiles()
        {
            EditorGUILayout.LabelField("Config Files", EditorStyles.boldLabel);
            DrawConfig("Android", _android);
            DrawConfig("iOS", _ios);
            if (GUILayout.Button("Check Again")) RefreshChecks();
        }

        private static void DrawConfig(string platform, FirebaseConfigCheck.Result result)
        {
            if (result == null) return;
            if (result.Path != null)
                EditorGUILayout.LabelField($"{platform}: ✔ {result.Path}");
            foreach (var problem in result.Problems)
                EditorGUILayout.HelpBox($"{platform}: {problem}", result.Path != null ? MessageType.Warning : MessageType.Error);
        }

        // ── Settings ───────────────────────────────────────────────────────────
        private void DrawSettings()
        {
            EditorGUILayout.LabelField("Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_serialized.FindProperty(nameof(FirebaseKitSettings.initializeOnStart)));
            EditorGUILayout.PropertyField(_serialized.FindProperty(nameof(FirebaseKitSettings.verboseLogs)));

            EditorGUILayout.Space(4);
            DrawSection(nameof(FirebaseKitSettings.analytics), "Analytics", AnalyticsKit.IsSdkInstalled);
            DrawAdRevenueNotes();
            DrawSection(nameof(FirebaseKitSettings.crashlytics), "Crashlytics", CrashlyticsKit.IsSdkInstalled);
            DrawSection(nameof(FirebaseKitSettings.messaging), "Cloud Messaging", MessagingKit.IsSdkInstalled);

            if (_settings.messaging.enabled && !MessagingKit.IsSdkInstalled)
                EditorGUILayout.HelpBox("Cloud Messaging is on, but the Firebase Messaging SDK is not installed.", MessageType.Warning);
        }

        private void DrawSection(string field, string label, bool sdkInstalled)
        {
            var property = _serialized.FindProperty(field);
            property.isExpanded = EditorGUILayout.Foldout(property.isExpanded,
                sdkInstalled ? label : label + " (SDK not installed)", true);
            if (!property.isExpanded) return;
            EditorGUI.indentLevel++;
            var end = property.GetEndProperty();
            var child = property.Copy();
            if (child.NextVisible(true))
            {
                while (!SerializedProperty.EqualContents(child, end))
                {
                    EditorGUILayout.PropertyField(child, true);
                    if (!child.NextVisible(false)) break;
                }
            }
            EditorGUI.indentLevel--;
        }

        private void DrawAdRevenueNotes()
        {
            if (!_settings.analytics.logAdRevenue) return;
            EditorGUI.indentLevel++;
            if (!AdRevenueBridge.IsAdsKitInstalled)
            {
                EditorGUILayout.HelpBox("Log Ad Revenue needs Ads & IAP Kit 2.5.0 or newer; it is not installed, so nothing is logged.", MessageType.Info);
            }
            else
            {
#if FIREBASEKIT_ADSIAPKIT
                var ads = Resources.Load<AdsIAPKit.AdsIAPSettings>("AdsIAPKit/AdsIAPSettings");
                if (ads != null && ads.adsConfig != null && ads.adsConfig.logAdRevenueToFirebase)
                    EditorGUILayout.HelpBox("Ads & IAP Kit's own 'Log Ad Revenue To Firebase' is also on, so every impression would be " +
                                            "counted twice. Turn one of them off.", MessageType.Warning);
#endif
                EditorGUILayout.HelpBox("If your AdMob app is linked to Firebase, AdMob already sends ad_impression for AdMob ads. " +
                                        "Leave this off in that case, or AdMob revenue is counted twice.", MessageType.None);
            }
            EditorGUI.indentLevel--;
        }

        // ── Notes ──────────────────────────────────────────────────────────────
        private static void DrawNotes()
        {
            EditorGUILayout.LabelField("Before You Ship", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Crashlytics on Android with IL2CPP: set Build Settings > Create symbols.zip, then upload the symbols after each " +
                "build so crashes show file and line:\n" +
                "firebase crashlytics:symbols:upload --app=<your Android app ID> <path to symbols>\n" +
                "On iOS the SDK's build step uploads the dSYM files for you.", MessageType.None);
            EditorGUILayout.HelpBox(
                "Cloud Messaging on iOS: upload an APNs key in the Firebase console (Project settings > Cloud Messaging), and in " +
                "Xcode add the Push Notifications capability and Background Modes > Remote notifications.", MessageType.None);
        }

        // ── Asset ──────────────────────────────────────────────────────────────
        internal static FirebaseKitSettings LoadOrCreateSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<FirebaseKitSettings>(SettingsPath);
            if (settings != null) return settings;
            settings = Resources.Load<FirebaseKitSettings>(FirebaseKitSettings.ResourcePath);
            if (settings != null) return settings;

            if (!Directory.Exists(SettingsFolder)) Directory.CreateDirectory(SettingsFolder);
            AssetDatabase.Refresh();
            settings = CreateInstance<FirebaseKitSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[FirebaseKit] Created settings at " + SettingsPath);
            return settings;
        }
    }
}
