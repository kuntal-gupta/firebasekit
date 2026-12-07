using System.Collections.Generic;

#if FIREBASEKIT_ADSIAPKIT
using AdsIAPKit;
#endif

namespace FirebaseKit
{
    /// <summary>
    /// Logs Ads & IAP Kit's paid impressions (AdsManager.OnAdRevenuePaid, 2.5.0 or newer) as Analytics
    /// ad_impression events, when Analytics > Log Ad Revenue is on.
    /// </summary>
    internal static class AdRevenueBridge
    {
        internal const string EventName = "ad_impression";

        /// <summary>True when Ads & IAP Kit 2.5.0 or newer is installed.</summary>
        internal static bool IsAdsKitInstalled
        {
            get
            {
#if FIREBASEKIT_ADSIAPKIT
                return true;
#else
                return false;
#endif
            }
        }

#if FIREBASEKIT_ADSIAPKIT
        private static bool _subscribed;
#endif

        /// <summary>The ad_impression parameters Google uses for ad revenue. Missing values are left out.</summary>
        internal static List<KeyValuePair<string, object>> BuildParameters(
            string adPlatform, string adSource, string adFormat, string adUnitName, string currency, double value)
        {
            var list = new List<KeyValuePair<string, object>>(6);
            void Add(string key, string v) { if (!string.IsNullOrEmpty(v)) list.Add(new KeyValuePair<string, object>(key, v)); }
            Add("ad_platform", adPlatform);
            Add("ad_source", adSource);
            Add("ad_format", adFormat);
            Add("ad_unit_name", adUnitName);
            Add("currency", string.IsNullOrEmpty(currency) ? "USD" : currency);
            list.Add(new KeyValuePair<string, object>("value", value));
            return list;
        }

        internal static void Start(AnalyticsSettings settings)
        {
#if FIREBASEKIT_ADSIAPKIT
            if (settings == null || !settings.logAdRevenue || _subscribed) return;
            AdsManager.OnAdRevenuePaid += OnAdRevenuePaid;
            _subscribed = true;
            FirebaseKitSettings.Log("Logging Ads & IAP Kit ad revenue as ad_impression.");
#endif
        }

        internal static void Stop()
        {
#if FIREBASEKIT_ADSIAPKIT
            if (!_subscribed) return;
            AdsManager.OnAdRevenuePaid -= OnAdRevenuePaid;
            _subscribed = false;
#endif
        }

#if FIREBASEKIT_ADSIAPKIT
        private static void OnAdRevenuePaid(AdRevenueInfo info)
        {
            if (info == null) return;
            var parameters = BuildParameters(info.AdPlatform, info.AdSource, info.FormatName,
                                             info.AdUnitName ?? info.AdUnitId, info.Currency, info.Revenue);
            FirebaseManager.RunOnMainThread(() => AnalyticsKit.LogEvent(EventName, ToDictionary(parameters)));
        }

        private static Dictionary<string, object> ToDictionary(List<KeyValuePair<string, object>> pairs)
        {
            var d = new Dictionary<string, object>(pairs.Count);
            foreach (var p in pairs) d[p.Key] = p.Value;
            return d;
        }
#endif
    }
}
