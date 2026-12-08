using System.IO;
using NUnit.Framework;
using UnityEditor.PackageManager;
using FirebaseKit.Editor;

namespace FirebaseKit.Tests
{
    public class KitDefineSymbolTests
    {
        [Test]
        public void AddsOnceAtTheEnd()
        {
            CollectionAssert.AreEqual(new[] { "A", "B", "FIREBASE_KIT" },
                KitDefineSymbol.WithSymbol(new[] { "A", " B " }, "FIREBASE_KIT", true));
            CollectionAssert.AreEqual(new[] { "FIREBASE_KIT", "A" },
                KitDefineSymbol.WithSymbol(new[] { "FIREBASE_KIT", "A", "FIREBASE_KIT" }, "FIREBASE_KIT", true));
            CollectionAssert.AreEqual(new[] { "FIREBASE_KIT" }, KitDefineSymbol.WithSymbol(null, "FIREBASE_KIT", true));
        }

        [Test]
        public void RemovesAndLeavesOthersAlone()
        {
            CollectionAssert.AreEqual(new[] { "A", "ADS_IAP_KIT" },
                KitDefineSymbol.WithSymbol(new[] { "A", "FIREBASE_KIT", "", "ADS_IAP_KIT" }, "FIREBASE_KIT", false));
            CollectionAssert.AreEqual(new[] { "A" }, KitDefineSymbol.WithSymbol(new[] { "A" }, "FIREBASE_KIT", false));
        }

        [Test]
        public void PackageNameMatchesPackageJson()
        {
            var info = PackageInfo.FindForAssembly(typeof(KitDefineSymbol).Assembly);
            Assert.IsNotNull(info, "Firebase Kit is not loaded as a package.");
            var json = File.ReadAllText(Path.Combine(info.resolvedPath, "package.json"));
            StringAssert.Contains($"\"name\": \"{KitDefineSymbol.PackageName}\"", json);
            Assert.AreEqual(KitDefineSymbol.PackageName, info.name);
        }
    }
}
