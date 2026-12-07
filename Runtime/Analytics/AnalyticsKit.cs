using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

#if FIREBASE_ANALYTICS_ENABLED
using Firebase.Analytics;
#endif

namespace FirebaseKit
{
    /// <summary>
    /// Google Analytics for Firebase. Every call is safe before Firebase is ready (it waits) and when the
    /// Analytics SDK is missing (it is logged with Verbose Logs and dropped). Names are checked against
    /// Google's limits first, and a bad name is reported in the Console.
    /// </summary>
    public static class AnalyticsKit
    {
        /// <summary>True when the Firebase Analytics SDK (com.google.firebase.analytics) is installed.</summary>
        public static bool IsSdkInstalled
        {
            get
            {
#if FIREBASE_ANALYTICS_ENABLED
                return true;
#else
                return false;
#endif
            }
        }

        // ── Events ─────────────────────────────────────────────────────────────
        /// <summary>Logs an event with no parameters.</summary>
        public static void LogEvent(string name) => LogEvent(name, (IEnumerable<KeyValuePair<string, object>>)null);

        /// <summary>
        /// Logs an event. Values can be numbers, bools, strings or enums:
        /// <c>AnalyticsKit.LogEvent("boss_beaten", ("boss", "dragon"), ("time", 42.5f));</c>
        /// </summary>
        public static void LogEvent(string name, params (string name, object value)[] parameters)
        {
            List<KeyValuePair<string, object>> list = null;
            if (parameters != null && parameters.Length > 0)
            {
                list = new List<KeyValuePair<string, object>>(parameters.Length);
                foreach (var p in parameters) list.Add(new KeyValuePair<string, object>(p.name, p.value));
            }
            LogEvent(name, list);
        }

        /// <summary>Logs an event with parameters from a dictionary.</summary>
        public static void LogEvent(string name, IDictionary<string, object> parameters) =>
            LogEvent(name, (IEnumerable<KeyValuePair<string, object>>)parameters);

        private static void LogEvent(string name, IEnumerable<KeyValuePair<string, object>> parameters)
        {
            var nameProblem = AnalyticsRules.CheckEventName(name);
            if (nameProblem != null)
            {
                Debug.LogError($"[FirebaseKit] Analytics event not logged. {nameProblem}");
                return;
            }

            var problems = new List<string>();
            var prepared = AnalyticsRules.PrepareParameters(parameters, problems);
            foreach (var problem in problems) Debug.LogWarning($"[FirebaseKit] Analytics event '{name}': {problem}");

            FirebaseKitSettings.Log($"Analytics event {Describe(name, prepared)}");
#if FIREBASE_ANALYTICS_ENABLED
            FirebaseManager.WhenReady(() =>
            {
                if (prepared.Count == 0)
                {
                    FirebaseAnalytics.LogEvent(name);
                    return;
                }
                var firebaseParameters = new Parameter[prepared.Count];
                for (var i = 0; i < prepared.Count; i++) firebaseParameters[i] = ToFirebase(prepared[i]);
                FirebaseAnalytics.LogEvent(name, firebaseParameters);
            });
#endif
        }

#if FIREBASE_ANALYTICS_ENABLED
        private static Parameter ToFirebase(KeyValuePair<string, AnalyticsRules.ParameterValue> pair)
        {
            var v = pair.Value;
            switch (v.Kind)
            {
                case AnalyticsRules.ValueKind.Long:   return new Parameter(pair.Key, v.Long);
                case AnalyticsRules.ValueKind.Double: return new Parameter(pair.Key, v.Double);
                default:                              return new Parameter(pair.Key, v.String ?? string.Empty);
            }
        }
#endif

        internal static string Describe(string name, List<KeyValuePair<string, AnalyticsRules.ParameterValue>> parameters)
        {
            if (parameters == null || parameters.Count == 0) return name;
            var sb = new StringBuilder(name).Append(" (");
            for (var i = 0; i < parameters.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(parameters[i].Key).Append('=').Append(parameters[i].Value);
            }
            return sb.Append(')').ToString();
        }

        // ── Common game events (Google's recommended names) ────────────────────
        /// <summary>Logs screen_view, so the screen shows in Analytics' Pages and screens report.</summary>
        public static void LogScreen(string screenName, string screenClass = null) =>
            LogEvent("screen_view", ("screen_name", screenName), ("screen_class", screenClass ?? screenName));

        /// <summary>Logs level_start.</summary>
        public static void LogLevelStart(string levelName) => LogEvent("level_start", ("level_name", levelName));

        /// <summary>Logs level_end with whether the player won (success is sent as 1 or 0).</summary>
        public static void LogLevelEnd(string levelName, bool success) =>
            LogEvent("level_end", ("level_name", levelName), ("success", success));

        /// <summary>Logs level_up, for player or character levels.</summary>
        public static void LogLevelUp(long level, string character = null)
        {
            if (string.IsNullOrEmpty(character)) LogEvent("level_up", ("level", level));
            else LogEvent("level_up", ("level", level), ("character", character));
        }

        /// <summary>Logs post_score.</summary>
        public static void LogScore(long score, long? level = null)
        {
            if (level.HasValue) LogEvent("post_score", ("score", score), ("level", level.Value));
            else LogEvent("post_score", ("score", score));
        }

        /// <summary>Logs earn_virtual_currency, e.g. coins from a level or a reward.</summary>
        public static void LogEarnCurrency(string currencyName, double amount) =>
            LogEvent("earn_virtual_currency", ("virtual_currency_name", currencyName), ("value", amount));

        /// <summary>Logs spend_virtual_currency, e.g. coins spent on a hint.</summary>
        public static void LogSpendCurrency(string currencyName, double amount, string itemName) =>
            LogEvent("spend_virtual_currency", ("virtual_currency_name", currencyName), ("value", amount), ("item_name", itemName));

        /// <summary>Logs tutorial_begin.</summary>
        public static void LogTutorialBegin() => LogEvent("tutorial_begin");

        /// <summary>Logs tutorial_complete.</summary>
        public static void LogTutorialComplete() => LogEvent("tutorial_complete");

        // ── Player ─────────────────────────────────────────────────────────────
        /// <summary>Sets a user property, such as "favorite_mode". Pass null to clear it.</summary>
        public static void SetUserProperty(string name, string value)
        {
            var problem = AnalyticsRules.CheckUserPropertyName(name);
            if (problem != null)
            {
                Debug.LogError($"[FirebaseKit] User property not set. {problem}");
                return;
            }
            if (value != null)
            {
                value = AnalyticsRules.Truncate(value, AnalyticsRules.MaxUserPropertyValueLength, out var truncated);
                if (truncated)
                    Debug.LogWarning($"[FirebaseKit] User property '{name}' was cut to {AnalyticsRules.MaxUserPropertyValueLength} characters.");
            }
            FirebaseKitSettings.Log($"Analytics user property {name}={value ?? "(cleared)"}");
#if FIREBASE_ANALYTICS_ENABLED
            FirebaseManager.WhenReady(() => FirebaseAnalytics.SetUserProperty(name, value));
#endif
        }

        /// <summary>Sets the player's ID in Analytics. Pass null to clear it. Never use personal data such as an email.</summary>
        public static void SetUserId(string userId)
        {
            FirebaseKitSettings.Log($"Analytics user id {userId ?? "(cleared)"}");
#if FIREBASE_ANALYTICS_ENABLED
            FirebaseManager.WhenReady(() => FirebaseAnalytics.SetUserId(userId));
#endif
        }

        // ── Privacy ────────────────────────────────────────────────────────────
        /// <summary>Turns Analytics data collection on or off. The choice is kept between sessions.</summary>
        public static void SetCollectionEnabled(bool enabled)
        {
            FirebaseKitSettings.Log($"Analytics collection {(enabled ? "on" : "off")}");
#if FIREBASE_ANALYTICS_ENABLED
            FirebaseManager.WhenReady(() => FirebaseAnalytics.SetAnalyticsCollectionEnabled(enabled));
#endif
        }

        /// <summary>
        /// Sends the player's consent (Google Consent Mode v2). <paramref name="analytics"/> sets
        /// analytics_storage; <paramref name="ads"/> sets ad_storage, ad_user_data and ad_personalization.
        /// </summary>
        public static void SetConsent(bool analytics, bool ads)
        {
            FirebaseKitSettings.Log($"Analytics consent: analytics {(analytics ? "granted" : "denied")}, ads {(ads ? "granted" : "denied")}");
#if FIREBASE_ANALYTICS_ENABLED
            FirebaseManager.WhenReady(() =>
            {
                var a = analytics ? ConsentStatus.Granted : ConsentStatus.Denied;
                var d = ads ? ConsentStatus.Granted : ConsentStatus.Denied;
                FirebaseAnalytics.SetConsent(new Dictionary<ConsentType, ConsentStatus>
                {
                    { ConsentType.AnalyticsStorage, a },
                    { ConsentType.AdStorage, d },
                    { ConsentType.AdUserData, d },
                    { ConsentType.AdPersonalization, d }
                });
            });
#endif
        }

        /// <summary>Deletes this device's Analytics data and starts a new app instance ID.</summary>
        public static void ResetData()
        {
            FirebaseKitSettings.Log("Analytics data reset");
#if FIREBASE_ANALYTICS_ENABLED
            FirebaseManager.WhenReady(FirebaseAnalytics.ResetAnalyticsData);
#endif
        }

        /// <summary>
        /// Gets this install's Analytics app instance ID, for example to show in a support screen.
        /// The callback runs on the main thread, with null when the ID is not available.
        /// </summary>
        public static void GetAppInstanceId(Action<string> callback)
        {
            if (callback == null) return;
#if FIREBASE_ANALYTICS_ENABLED
            var waiting = true;
            FirebaseManager.WhenReady(() =>
            {
                waiting = false;
                FirebaseAnalytics.GetAnalyticsInstanceIdAsync().ContinueWith(task =>
                {
                    var id = task.IsFaulted || task.IsCanceled ? null : task.Result;
                    FirebaseManager.RunOnMainThread(() => callback(id));
                });
            });
            if (waiting && (FirebaseManager.Status == FirebaseStatus.Failed || FirebaseManager.Status == FirebaseStatus.SdkMissing))
                callback(null);
#else
            callback(null);
#endif
        }

        // ── Startup ────────────────────────────────────────────────────────────
        internal static void ApplySettings(AnalyticsSettings settings)
        {
#if FIREBASE_ANALYTICS_ENABLED
            if (settings == null) return;
            FirebaseAnalytics.SetAnalyticsCollectionEnabled(settings.collectionEnabled);
            var a = settings.defaultAnalyticsConsent ? ConsentStatus.Granted : ConsentStatus.Denied;
            var d = settings.defaultAdsConsent ? ConsentStatus.Granted : ConsentStatus.Denied;
            FirebaseAnalytics.SetConsent(new Dictionary<ConsentType, ConsentStatus>
            {
                { ConsentType.AnalyticsStorage, a },
                { ConsentType.AdStorage, d },
                { ConsentType.AdUserData, d },
                { ConsentType.AdPersonalization, d }
            });
            FirebaseKitSettings.Log($"Analytics started (collection {(settings.collectionEnabled ? "on" : "off")}).");
#endif
        }
    }
}
