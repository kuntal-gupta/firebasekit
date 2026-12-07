using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;

namespace FirebaseKit.Editor
{
    /// <summary>One Firebase SDK module Firebase Kit can use.</summary>
    internal sealed class FirebaseModule
    {
        public readonly string Name;        // "Analytics"
        public readonly string PackageId;   // "com.google.firebase.analytics"
        public readonly string AssemblyName; // "Firebase.Analytics"
        public readonly string Define;      // "FIREBASE_ANALYTICS_ENABLED"
        public readonly bool Required;

        public FirebaseModule(string name, string packageId, string assemblyName, string define, bool required)
        {
            Name = name; PackageId = packageId; AssemblyName = assemblyName; Define = define; Required = required;
        }
    }

    internal enum ModuleState
    {
        /// <summary>The SDK is installed and Firebase Kit uses it.</summary>
        Active,
        /// <summary>The SDK's DLL is in the project (a .unitypackage install), but its scripting define is not set.</summary>
        NeedsDefine,
        /// <summary>The SDK is not installed.</summary>
        Missing
    }

    internal static class FirebaseKitModules
    {
        internal const string DownloadUrl = "https://firebase.google.com/download/unity";
        internal const string SetupDocsUrl = "https://firebase.google.com/docs/unity/setup";

        internal static readonly FirebaseModule App = new FirebaseModule("App (core)", "com.google.firebase.app", "Firebase.App", "FIREBASE_APP_ENABLED", true);
        internal static readonly FirebaseModule Analytics = new FirebaseModule("Analytics", "com.google.firebase.analytics", "Firebase.Analytics", "FIREBASE_ANALYTICS_ENABLED", false);
        internal static readonly FirebaseModule Crashlytics = new FirebaseModule("Crashlytics", "com.google.firebase.crashlytics", "Firebase.Crashlytics", "FIREBASE_CRASHLYTICS_ENABLED", false);
        internal static readonly FirebaseModule Messaging = new FirebaseModule("Cloud Messaging", "com.google.firebase.messaging", "Firebase.Messaging", "FIREBASE_MESSAGING_ENABLED", false);

        internal static readonly FirebaseModule[] All = { App, Analytics, Crashlytics, Messaging };

        // The build targets a define is added to.
        private static readonly NamedBuildTarget[] Targets = { NamedBuildTarget.Android, NamedBuildTarget.iOS, NamedBuildTarget.Standalone };

        /// <summary>True when this module's code is compiled into Firebase Kit right now.</summary>
        internal static bool IsCompiledIn(FirebaseModule module)
        {
            if (module == App) return FirebaseManager.IsSdkInstalled;
            if (module == Analytics) return AnalyticsKit.IsSdkInstalled;
            if (module == Crashlytics) return CrashlyticsKit.IsSdkInstalled;
            if (module == Messaging) return MessagingKit.IsSdkInstalled;
            return false;
        }

        internal static bool IsAssemblyLoaded(string assemblyName) =>
            AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == assemblyName);

        internal static ModuleState StateOf(FirebaseModule module)
        {
            if (IsCompiledIn(module)) return ModuleState.Active;
            return IsAssemblyLoaded(module.AssemblyName) ? ModuleState.NeedsDefine : ModuleState.Missing;
        }

        internal static List<FirebaseModule> NeedingDefines() =>
            All.Where(m => StateOf(m) == ModuleState.NeedsDefine).ToList();

        /// <summary>Adds the scripting defines of these modules to Android, iOS and Standalone. Unity recompiles after.</summary>
        internal static void AddDefines(IEnumerable<FirebaseModule> modules)
        {
            var defines = modules.Select(m => m.Define).ToArray();
            if (defines.Length == 0) return;
            foreach (var target in Targets)
            {
                var current = PlayerSettings.GetScriptingDefineSymbols(target);
                var updated = WithDefines(current, defines);
                if (updated != current) PlayerSettings.SetScriptingDefineSymbols(target, updated);
            }
        }

        /// <summary>The define list with the new defines added once each, keeping the order of the old ones.</summary>
        internal static string WithDefines(string current, IEnumerable<string> add)
        {
            var list = (current ?? string.Empty).Split(';').Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
            foreach (var define in add)
                if (!string.IsNullOrEmpty(define) && !list.Contains(define)) list.Add(define);
            return string.Join(";", list);
        }
    }
}
