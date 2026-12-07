using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;

namespace FirebaseKit.Editor
{
    /// <summary>Checks the Firebase config files you download from the Firebase console.</summary>
    internal static class FirebaseConfigCheck
    {
        internal const string AndroidFile = "google-services.json";
        internal const string IosFile = "GoogleService-Info.plist";

        internal sealed class Result
        {
            public string FileName;
            public string Path;            // the file in use, when there is exactly one
            public readonly List<string> Problems = new List<string>();
            public bool Ok => Path != null && Problems.Count == 0;
        }

        internal static Result Check(string fileName) => Evaluate(fileName, FindCandidates(fileName));

        /// <summary>All files in Assets whose name looks like the config file, including "(2)" download copies.</summary>
        internal static List<string> FindCandidates(string fileName)
        {
            var stem = System.IO.Path.GetFileNameWithoutExtension(fileName);
            return AssetDatabase.FindAssets(stem)
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.StartsWith("Assets/") && System.IO.Path.GetFileName(p).StartsWith(stem))
                .Where(p => !AssetDatabase.IsValidFolder(p))
                .Distinct()
                .ToList();
        }

        /// <summary>Pure check of the found paths, so it can be tested.</summary>
        internal static Result Evaluate(string fileName, IEnumerable<string> candidates)
        {
            var result = new Result { FileName = fileName };
            var all = (candidates ?? Enumerable.Empty<string>()).ToList();
            var exact = all.Where(p => System.IO.Path.GetFileName(p) == fileName).ToList();
            var ext = System.IO.Path.GetExtension(fileName);
            // Firebase writes google-services-desktop.json itself for play mode; that one is fine.
            var copies = all.Except(exact)
                .Where(p => System.IO.Path.GetExtension(p) == ext && !System.IO.Path.GetFileName(p).Contains("-desktop"))
                .ToList();

            if (exact.Count == 0)
            {
                result.Problems.Add(copies.Count > 0
                    ? $"Found {string.Join(", ", copies.Select(System.IO.Path.GetFileName))} but not {fileName}. Rename it to exactly {fileName}; a browser adds \" (2)\" when you download it twice."
                    : $"{fileName} is missing. Download it from the Firebase console (Project settings > Your apps) and put it in Assets.");
                return result;
            }
            if (exact.Count > 1)
            {
                result.Problems.Add($"There are {exact.Count} copies of {fileName} ({string.Join(", ", exact)}). Keep one, or Firebase may use the wrong app.");
                return result;
            }
            result.Path = exact[0];
            foreach (var copy in copies)
                result.Problems.Add($"Remove {copy}: an old download next to {fileName} is confusing and may be picked up by mistake.");
            return result;
        }
    }
}
