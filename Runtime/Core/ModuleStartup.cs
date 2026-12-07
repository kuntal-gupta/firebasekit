using UnityEngine;

namespace FirebaseKit
{
    /// <summary>Starts each Firebase Kit module from the settings, in order.</summary>
    internal static class ModuleStartup
    {
        // Supports Enter Play Mode without a domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => AdRevenueBridge.Stop();

        /// <summary>Before Firebase starts: hooks that must catch events from the first frame.</summary>
        internal static void BeforeFirebase(FirebaseKitSettings settings)
        {
            if (settings == null) return;
            // Revenue that arrives before Firebase is ready waits in the startup queue.
            AdRevenueBridge.Start(settings.analytics);
        }

        /// <summary>Once Firebase is ready, before the queued calls run: collection, consent and Messaging.</summary>
        internal static void AfterFirebase(FirebaseKitSettings settings)
        {
            if (settings == null) return;
            Run(() => AnalyticsKit.ApplySettings(settings.analytics));
            Run(() => CrashlyticsKit.ApplySettings(settings.crashlytics));
            Run(() => MessagingKit.Start(settings.messaging));
        }

        // One module failing must not stop the others.
        private static void Run(System.Action start)
        {
            try { start(); }
            catch (System.Exception exception) { Debug.LogException(exception); }
        }
    }
}
