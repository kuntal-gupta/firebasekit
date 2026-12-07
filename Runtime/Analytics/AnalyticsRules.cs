using System;
using System.Collections.Generic;
using System.Globalization;

namespace FirebaseKit
{
    /// <summary>
    /// Google Analytics naming limits, checked before a call is sent so a mistake shows up in the
    /// Console instead of the event silently disappearing.
    /// </summary>
    internal static class AnalyticsRules
    {
        internal const int MaxEventNameLength         = 40;
        internal const int MaxParameterNameLength     = 40;
        internal const int MaxParameterValueLength    = 100;
        internal const int MaxParametersPerEvent      = 25;
        internal const int MaxUserPropertyNameLength  = 24;
        internal const int MaxUserPropertyValueLength = 36;

        private static readonly string[] ReservedPrefixes = { "firebase_", "google_", "ga_" };

        // Events Analytics logs by itself; logging them from the game is rejected.
        private static readonly HashSet<string> ReservedEvents = new HashSet<string>(StringComparer.Ordinal)
        {
            "ad_activeview", "ad_click", "ad_exposure", "ad_query", "ad_reward", "adunit_exposure",
            "app_background", "app_clear_data", "app_exception", "app_remove", "app_store_refund",
            "app_store_subscription_cancel", "app_store_subscription_convert", "app_store_subscription_renew",
            "app_update", "app_upgrade", "dynamic_link_app_open", "dynamic_link_app_update",
            "dynamic_link_first_open", "error", "first_open", "first_visit", "in_app_purchase",
            "notification_dismiss", "notification_foreground", "notification_open", "notification_receive",
            "os_update", "session_start", "session_start_with_rollout", "user_engagement"
        };

        /// <summary>Null when the name is valid, otherwise what is wrong with it.</summary>
        internal static string CheckEventName(string name)
        {
            var problem = CheckName(name, MaxEventNameLength, "Event name");
            if (problem != null) return problem;
            if (ReservedEvents.Contains(name)) return $"Event name '{name}' is reserved by Analytics.";
            return null;
        }

        internal static string CheckParameterName(string name) => CheckName(name, MaxParameterNameLength, "Parameter name");

        internal static string CheckUserPropertyName(string name)
        {
            var problem = CheckName(name, MaxUserPropertyNameLength, "User property name");
            return problem;
        }

        private static string CheckName(string name, int maxLength, string what)
        {
            if (string.IsNullOrEmpty(name)) return $"{what} is empty.";
            if (name.Length > maxLength) return $"{what} '{name}' is longer than {maxLength} characters.";
            if (!IsAsciiLetter(name[0])) return $"{what} '{name}' must start with a letter.";
            foreach (var c in name)
                if (!IsAsciiLetter(c) && !(c >= '0' && c <= '9') && c != '_')
                    return $"{what} '{name}' may only use letters, digits and '_'.";
            foreach (var prefix in ReservedPrefixes)
                if (name.StartsWith(prefix, StringComparison.Ordinal))
                    return $"{what} '{name}' uses the reserved prefix '{prefix}'.";
            return null;
        }

        private static bool IsAsciiLetter(char c) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');

        // ── Values ─────────────────────────────────────────────────────────────
        internal enum ValueKind { String, Long, Double }

        /// <summary>A parameter value in one of the three types Analytics stores.</summary>
        internal readonly struct ParameterValue
        {
            public readonly ValueKind Kind;
            public readonly string    String;
            public readonly long      Long;
            public readonly double    Double;

            private ParameterValue(ValueKind kind, string s, long l, double d)
            {
                Kind = kind; String = s; Long = l; Double = d;
            }

            public static ParameterValue Of(string value) => new ParameterValue(ValueKind.String, value, 0, 0);
            public static ParameterValue Of(long value)   => new ParameterValue(ValueKind.Long, null, value, 0);
            public static ParameterValue Of(double value) => new ParameterValue(ValueKind.Double, null, 0, value);

            public override string ToString() =>
                Kind == ValueKind.String ? $"\"{String}\"" :
                Kind == ValueKind.Long   ? Long.ToString(CultureInfo.InvariantCulture) :
                                           Double.ToString("R", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Turns a C# value into an Analytics value: whole numbers and bools (1 or 0) become integers,
        /// other numbers become doubles, everything else becomes text cut to 100 characters.
        /// Returns false for null, which Analytics cannot store.
        /// </summary>
        internal static bool TryConvert(object value, out ParameterValue converted, out bool truncated)
        {
            truncated = false;
            switch (value)
            {
                case null:
                    converted = default;
                    return false;
                case bool b:    converted = ParameterValue.Of(b ? 1L : 0L); return true;
                case int i:     converted = ParameterValue.Of((long)i); return true;
                case long l:    converted = ParameterValue.Of(l); return true;
                case short s:   converted = ParameterValue.Of((long)s); return true;
                case byte by:   converted = ParameterValue.Of((long)by); return true;
                case uint ui:   converted = ParameterValue.Of((long)ui); return true;
                case float f:   converted = ParameterValue.Of((double)f); return true;
                case double d:  converted = ParameterValue.Of(d); return true;
                case decimal m: converted = ParameterValue.Of((double)m); return true;
                case Enum e:    converted = ParameterValue.Of(Truncate(e.ToString(), MaxParameterValueLength, out truncated)); return true;
                case IFormattable formattable:
                    converted = ParameterValue.Of(Truncate(formattable.ToString(null, CultureInfo.InvariantCulture), MaxParameterValueLength, out truncated));
                    return true;
                default:
                    converted = ParameterValue.Of(Truncate(value.ToString(), MaxParameterValueLength, out truncated));
                    return true;
            }
        }

        internal static string Truncate(string value, int maxLength, out bool truncated)
        {
            truncated = value != null && value.Length > maxLength;
            return truncated ? value.Substring(0, maxLength) : value;
        }

        /// <summary>
        /// Checks and converts an event's parameters. Invalid names and null values are left out, and each
        /// problem is added to <paramref name="problems"/>.
        /// </summary>
        internal static List<KeyValuePair<string, ParameterValue>> PrepareParameters(
            IEnumerable<KeyValuePair<string, object>> parameters, List<string> problems)
        {
            var result = new List<KeyValuePair<string, ParameterValue>>();
            if (parameters == null) return result;
            var seen = new HashSet<string>(StringComparer.Ordinal);

            foreach (var pair in parameters)
            {
                var nameProblem = CheckParameterName(pair.Key);
                if (nameProblem != null) { problems.Add(nameProblem); continue; }
                if (!seen.Add(pair.Key)) { problems.Add($"Parameter '{pair.Key}' is given twice; the first value is kept."); continue; }
                if (!TryConvert(pair.Value, out var value, out var truncated))
                {
                    problems.Add($"Parameter '{pair.Key}' is null and was left out.");
                    continue;
                }
                if (truncated) problems.Add($"Parameter '{pair.Key}' was cut to {MaxParameterValueLength} characters.");
                if (result.Count >= MaxParametersPerEvent)
                {
                    problems.Add($"Only {MaxParametersPerEvent} parameters are kept per event; '{pair.Key}' was left out.");
                    continue;
                }
                result.Add(new KeyValuePair<string, ParameterValue>(pair.Key, value));
            }
            return result;
        }
    }
}
