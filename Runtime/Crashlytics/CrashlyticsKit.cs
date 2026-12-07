using System;
using System.Globalization;
using UnityEngine;

#if FIREBASE_CRASHLYTICS_ENABLED
using Firebase.Crashlytics;
#endif

namespace FirebaseKit
{
    /// <summary>
    /// Firebase Crashlytics. Crashes and uncaught exceptions are reported by the SDK on its own once
    /// Firebase starts; these calls add context to those reports. Every call is safe before Firebase is
    /// ready and when the Crashlytics SDK is missing.
    /// </summary>
    public static class CrashlyticsKit
    {
        internal const int MaxBreadcrumbLength = 1000;
        private const string KitPrefix = "[FirebaseKit]";

        private static BreadcrumbLevel _breadcrumbLevel = BreadcrumbLevel.None;
        private static bool _listening;

        /// <summary>True when the Firebase Crashlytics SDK (com.google.firebase.crashlytics) is installed.</summary>
        public static bool IsSdkInstalled
        {
            get
            {
#if FIREBASE_CRASHLYTICS_ENABLED
                return true;
#else
                return false;
#endif
            }
        }

        // Supports Enter Play Mode without a domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            StopBreadcrumbs();
            _breadcrumbLevel = BreadcrumbLevel.None;
        }

        // ── Calls ──────────────────────────────────────────────────────────────
        /// <summary>Adds a line to the next crash report, e.g. "Opened shop".</summary>
        public static void Log(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
#if FIREBASE_CRASHLYTICS_ENABLED
            FirebaseManager.WhenReady(() => Crashlytics.Log(message));
#endif
        }

        /// <summary>Reports a caught exception as a non-fatal issue.</summary>
        public static void RecordException(Exception exception)
        {
            if (exception == null) return;
            FirebaseKitSettings.Log($"Crashlytics non-fatal: {exception.GetType().Name}: {exception.Message}");
#if FIREBASE_CRASHLYTICS_ENABLED
            FirebaseManager.WhenReady(() => Crashlytics.LogException(exception));
#endif
        }

        /// <summary>Sets a key shown with every crash report, e.g. ("level", 12). Values are sent as text.</summary>
        public static void SetCustomKey(string key, object value)
        {
            if (string.IsNullOrEmpty(key)) return;
            var text = ToText(value);
            FirebaseKitSettings.Log($"Crashlytics key {key}={text}");
#if FIREBASE_CRASHLYTICS_ENABLED
            FirebaseManager.WhenReady(() => Crashlytics.SetCustomKey(key, text));
#endif
        }

        /// <summary>Sets the player's ID on crash reports. Pass null to clear it.</summary>
        public static void SetUserId(string userId)
        {
            FirebaseKitSettings.Log($"Crashlytics user id {userId ?? "(cleared)"}");
#if FIREBASE_CRASHLYTICS_ENABLED
            FirebaseManager.WhenReady(() => Crashlytics.SetUserId(userId ?? string.Empty));
#endif
        }

        /// <summary>Turns crash reporting on or off. The choice is kept between sessions.</summary>
        public static void SetCollectionEnabled(bool enabled)
        {
            FirebaseKitSettings.Log($"Crashlytics collection {(enabled ? "on" : "off")}");
#if FIREBASE_CRASHLYTICS_ENABLED
            FirebaseManager.WhenReady(() => Crashlytics.IsCrashlyticsCollectionEnabled = enabled);
#endif
        }

        internal static string ToText(object value)
        {
            switch (value)
            {
                case null: return "null";
                case string s: return s;
                case bool b: return b ? "true" : "false";
                case IFormattable f: return f.ToString(null, CultureInfo.InvariantCulture);
                default: return value.ToString();
            }
        }

        // ── Breadcrumbs ────────────────────────────────────────────────────────
        /// <summary>True when a Unity log message of this type is added as a breadcrumb at the given level.</summary>
        internal static bool ShouldRecord(BreadcrumbLevel level, LogType type, string message)
        {
            if (level == BreadcrumbLevel.None) return false;
            // The SDK already reports exceptions; our own messages would only echo the calls.
            if (type == LogType.Exception) return false;
            if (message != null && message.StartsWith(KitPrefix, StringComparison.Ordinal)) return false;
            switch (type)
            {
                case LogType.Error:
                case LogType.Assert:  return true;
                case LogType.Warning: return level >= BreadcrumbLevel.Warning;
                default:              return level >= BreadcrumbLevel.All;
            }
        }

        internal static string FormatBreadcrumb(LogType type, string message)
        {
            var line = $"[{type}] {message}";
            return line.Length > MaxBreadcrumbLength ? line.Substring(0, MaxBreadcrumbLength) : line;
        }

        private static void StartBreadcrumbs(BreadcrumbLevel level)
        {
            _breadcrumbLevel = level;
            if (level == BreadcrumbLevel.None) { StopBreadcrumbs(); return; }
            if (_listening) return;
            Application.logMessageReceivedThreaded += OnLogMessage;
            _listening = true;
        }

        private static void StopBreadcrumbs()
        {
            if (!_listening) return;
            Application.logMessageReceivedThreaded -= OnLogMessage;
            _listening = false;
        }

        private static void OnLogMessage(string message, string stackTrace, LogType type)
        {
            if (!ShouldRecord(_breadcrumbLevel, type, message)) return;
#if FIREBASE_CRASHLYTICS_ENABLED
            // Only once Firebase runs: queuing log lines would fill the startup queue.
            if (!FirebaseManager.IsReady) return;
            try { Crashlytics.Log(FormatBreadcrumb(type, message)); }
            catch (Exception) { /* never let logging break the game */ }
#endif
        }

        // ── Startup ────────────────────────────────────────────────────────────
        internal static void ApplySettings(CrashlyticsSettings settings)
        {
#if FIREBASE_CRASHLYTICS_ENABLED
            if (settings == null) return;
            Crashlytics.IsCrashlyticsCollectionEnabled = settings.collectionEnabled;
            Crashlytics.ReportUncaughtExceptionsAsFatal = settings.reportUncaughtExceptionsAsFatal;
            StartBreadcrumbs(settings.breadcrumbs);
            FirebaseKitSettings.Log($"Crashlytics started (collection {(settings.collectionEnabled ? "on" : "off")}, breadcrumbs {settings.breadcrumbs}).");
#endif
        }
    }
}
