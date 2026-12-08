using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.PackageManager;

namespace FirebaseKit.Editor
{
    /// <summary>
    /// Keeps the FIREBASE_KIT scripting define in step with this package: added for Android, iOS and
    /// Standalone while the package is installed, removed just before it is uninstalled. Games wrap
    /// their Firebase Kit calls in <c>#if FIREBASE_KIT</c>, so removing the package only turns them off.
    /// The kit's own code never uses the symbol.
    /// </summary>
    [InitializeOnLoad]
    internal static class KitDefineSymbol
    {
        internal const string Symbol = "FIREBASE_KIT";
        internal const string PackageName = "com.puzzlecraftgames.firebasekit";

        private static readonly NamedBuildTarget[] Targets =
            { NamedBuildTarget.Android, NamedBuildTarget.iOS, NamedBuildTarget.Standalone };

        static KitDefineSymbol()
        {
            Events.registeringPackages -= OnRegisteringPackages;
            Events.registeringPackages += OnRegisteringPackages;
            EditorApplication.delayCall += () => Apply(true);
        }

        // Runs before the removed package's code is unloaded; afterwards nothing of ours is left to do it.
        private static void OnRegisteringPackages(PackageRegistrationEventArgs args)
        {
            if (args == null) return;
            foreach (var package in args.removed)
            {
                if (package != null && package.name == PackageName)
                {
                    Apply(false);
                    return;
                }
            }
        }

        private static void Apply(bool on)
        {
            foreach (var target in Targets)
            {
                PlayerSettings.GetScriptingDefineSymbols(target, out string[] defines);
                var updated = WithSymbol(defines, Symbol, on);
                // Write only on a change, so this never starts a recompile loop.
                if (!SameList(defines, updated)) PlayerSettings.SetScriptingDefineSymbols(target, updated);
            }
        }

        /// <summary>The define list with <paramref name="symbol"/> present once (on) or absent (off), others kept in order.</summary>
        internal static string[] WithSymbol(string[] defines, string symbol, bool on)
        {
            var result = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            if (defines != null)
            {
                foreach (var raw in defines)
                {
                    var define = raw?.Trim();
                    if (string.IsNullOrEmpty(define) || !seen.Add(define)) continue;
                    if (define == symbol && !on) continue;
                    result.Add(define);
                }
            }
            if (on && !string.IsNullOrEmpty(symbol) && !seen.Contains(symbol)) result.Add(symbol);
            return result.ToArray();
        }

        private static bool SameList(string[] a, string[] b)
        {
            a = a ?? Array.Empty<string>();
            if (a.Length != b.Length) return false;
            for (var i = 0; i < a.Length; i++)
                if (a[i] != b[i]) return false;
            return true;
        }
    }
}
