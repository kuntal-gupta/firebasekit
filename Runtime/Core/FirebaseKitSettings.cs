using UnityEngine;

namespace FirebaseKit
{
    /// <summary>
    /// Firebase Kit settings. The setup window (Tools > Firebase Kit > Setup Window) creates one at
    /// Assets/Resources/FirebaseKit/FirebaseKitSettings.asset, so the game finds it with Resources.Load.
    /// </summary>
    [CreateAssetMenu(fileName = "FirebaseKitSettings", menuName = "Firebase Kit/Settings")]
    public class FirebaseKitSettings : ScriptableObject
    {
        internal const string ResourcePath = "FirebaseKit/FirebaseKitSettings";

        [Header("Start")]
        [Tooltip("Start Firebase when the first scene loads, with no scene setup. Off: call FirebaseManager.Initialize() yourself, for example after your consent screen.")]
        public bool initializeOnStart = true;

        [Header("Analytics")]
        public AnalyticsSettings analytics = new AnalyticsSettings();

        [Header("Crashlytics")]
        public CrashlyticsSettings crashlytics = new CrashlyticsSettings();

        [Header("Cloud Messaging")]
        public MessagingSettings messaging = new MessagingSettings();

        [Header("Debug")]
        [Tooltip("Print every Firebase Kit call to the Console. Also shows what would be sent while the Firebase SDK is missing.")]
        public bool verboseLogs = false;

        // ── Loader ─────────────────────────────────────────────────────────────
        private static FirebaseKitSettings _instance;
        private static bool _missingWarned;

        /// <summary>The settings asset, or null when it was never created.</summary>
        public static FirebaseKitSettings Instance
        {
            get
            {
                if (_instance == null) _instance = Resources.Load<FirebaseKitSettings>(ResourcePath);
                if (_instance == null && !_missingWarned)
                {
                    _missingWarned = true;
                    Debug.LogWarning("[FirebaseKit] FirebaseKitSettings not found in Resources. " +
                                     "Open Tools > Firebase Kit > Setup Window once to create it. Using defaults.");
                }
                return _instance;
            }
        }

        // Supports Enter Play Mode without a domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
            _defaults = null;
            _missingWarned = false;
        }

        /// <summary>Lets tests and tools use an asset that is not in Resources.</summary>
        internal static void Override(FirebaseKitSettings settings) => _instance = settings;

        internal static void Log(string message)
        {
            var settings = Instance;
            if (settings != null && settings.verboseLogs) Debug.Log($"[FirebaseKit] {message}");
        }

        /// <summary>The asset's settings, or defaults when there is no asset.</summary>
        internal static FirebaseKitSettings OrDefaults()
        {
            var settings = Instance;
            if (settings != null) return settings;
            if (_defaults == null) _defaults = CreateInstance<FirebaseKitSettings>();
            return _defaults;
        }

        private static FirebaseKitSettings _defaults;
    }

    [System.Serializable]
    public class AnalyticsSettings
    {
        [Tooltip("Collect Analytics data. Off: nothing is sent until you call AnalyticsKit.SetCollectionEnabled(true).")]
        public bool collectionEnabled = true;

        [Tooltip("Consent sent to Google before the first event (Google Consent Mode). Set these from your own consent screen with AnalyticsKit.SetConsent when you have one.")]
        public bool defaultAnalyticsConsent = true;

        [Tooltip("Default for ad_storage, ad_user_data and ad_personalization consent.")]
        public bool defaultAdsConsent = true;

        [Tooltip("Log ad revenue from Ads & IAP Kit (2.5.0 or newer) as ad_impression events. Turn off Ads & IAP Kit's own 'Log Ad Revenue To Firebase' so revenue is not counted twice.")]
        public bool logAdRevenue = false;
    }

    [System.Serializable]
    public class CrashlyticsSettings
    {
        [Tooltip("Send crash reports. Off: nothing is sent until you call CrashlyticsKit.SetCollectionEnabled(true).")]
        public bool collectionEnabled = true;

        [Tooltip("Report uncaught C# exceptions as fatal crashes, as Google recommends. Off: they are reported as non-fatal.")]
        public bool reportUncaughtExceptionsAsFatal = true;

        [Tooltip("Add Unity log messages at this level and above to crash reports as breadcrumbs. None = off.")]
        public BreadcrumbLevel breadcrumbs = BreadcrumbLevel.Error;
    }

    /// <summary>Which Unity log messages become Crashlytics breadcrumbs.</summary>
    public enum BreadcrumbLevel { None, Error, Warning, All }

    [System.Serializable]
    public class MessagingSettings
    {
        [Tooltip("Turn on push notifications (Firebase Cloud Messaging). Needs the Firebase Messaging SDK.")]
        public bool enabled = false;

        [Tooltip("On Android 13 and newer, ask for the notification permission when Firebase starts. Off: call MessagingKit.RequestPermission() at a better moment.")]
        public bool requestPermissionOnStart = true;

        [Tooltip("Topics every player joins when Firebase starts, e.g. 'all' or 'news'. Send to a topic from the Firebase console.")]
        public string[] defaultTopics = { "all" };
    }
}
