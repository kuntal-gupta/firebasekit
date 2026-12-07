using System;
using System.Threading;
using UnityEngine;

#if FIREBASE_APP_ENABLED
using Firebase;
using Firebase.Extensions;
#endif

namespace FirebaseKit
{
    /// <summary>Where Firebase is in starting up.</summary>
    public enum FirebaseStatus
    {
        /// <summary>Initialize has not been called yet.</summary>
        NotStarted,
        /// <summary>Checking and fixing Google Play services, then starting Firebase.</summary>
        Starting,
        /// <summary>Firebase is running; calls go straight through.</summary>
        Ready,
        /// <summary>Firebase could not start; see <see cref="FirebaseManager.FailureReason"/>. Calls are dropped.</summary>
        Failed,
        /// <summary>The Firebase App SDK is not installed. Calls are logged (with Verbose Logs) and dropped.</summary>
        SdkMissing
    }

    /// <summary>
    /// Starts Firebase once and runs the other Firebase Kit calls when it is ready. With Initialize On
    /// Start on (the default) it starts by itself before the first scene loads, so there is nothing to
    /// set up in a scene. Every call is safe before Firebase is ready and when the SDK is missing.
    /// </summary>
    public static class FirebaseManager
    {
        private static readonly PendingCalls Pending = new PendingCalls();
        private static SynchronizationContext _mainContext;
        private static int _mainThreadId;

        /// <summary>Where Firebase is in starting up.</summary>
        public static FirebaseStatus Status { get; private set; } = FirebaseStatus.NotStarted;

        /// <summary>True once Firebase is running.</summary>
        public static bool IsReady => Status == FirebaseStatus.Ready;

        /// <summary>Why Firebase could not start, when <see cref="Status"/> is Failed or SdkMissing.</summary>
        public static string FailureReason { get; private set; }

        /// <summary>True when the Firebase App SDK (com.google.firebase.app) is installed.</summary>
        public static bool IsSdkInstalled
        {
            get
            {
#if FIREBASE_APP_ENABLED
                return true;
#else
                return false;
#endif
            }
        }

        /// <summary>Raised on the main thread once Firebase is ready.</summary>
        public static event Action OnReady;

        /// <summary>Raised on the main thread when Firebase cannot start, with the reason.</summary>
        public static event Action<string> OnInitFailed;

        // ── Unity lifecycle ────────────────────────────────────────────────────
        // Supports Enter Play Mode without a domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Status = FirebaseStatus.NotStarted;
            FailureReason = null;
            OnReady = null;
            OnInitFailed = null;
            SkipModulesForTests = false;
            Pending.Clear();
            CaptureMainThread();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoInitialize()
        {
            CaptureMainThread();
            var settings = FirebaseKitSettings.OrDefaults();
            ModuleStartup.BeforeFirebase(settings);
            if (settings.initializeOnStart) Initialize();
        }

        private static void CaptureMainThread()
        {
            _mainContext = SynchronizationContext.Current;
            _mainThreadId = Thread.CurrentThread.ManagedThreadId;
        }

        // ── Start ──────────────────────────────────────────────────────────────
        /// <summary>
        /// Starts Firebase. Safe to call more than once. Call it yourself only when Initialize On Start is
        /// off, for example after the player answers your consent screen.
        /// </summary>
        public static void Initialize()
        {
            if (Status == FirebaseStatus.Starting || Status == FirebaseStatus.Ready) return;
            if (_mainContext == null) CaptureMainThread();

#if FIREBASE_APP_ENABLED
            Status = FirebaseStatus.Starting;
            FirebaseKitSettings.Log("Starting Firebase…");
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled)
                {
                    var error = task.Exception != null ? task.Exception.GetBaseException().Message : "the check was canceled";
                    Fail($"Firebase could not check its dependencies: {error}");
                    return;
                }
                if (task.Result != DependencyStatus.Available)
                {
                    Fail($"Firebase dependencies are not available: {task.Result}. On Android, Google Play services may need an update.");
                    return;
                }

                try
                {
                    var app = FirebaseApp.DefaultInstance; // creates the default app from the config file
                    FirebaseKitSettings.Log($"Firebase ready ({app.Name}).");
                }
                catch (Exception exception)
                {
                    Fail($"Firebase could not start: {exception.Message}. Check google-services.json / GoogleService-Info.plist in Assets.");
                    return;
                }
                BecomeReady();
            });
#else
            Status = FirebaseStatus.SdkMissing;
            FailureReason = "The Firebase App SDK (com.google.firebase.app) is not installed.";
            FirebaseKitSettings.Log(FailureReason + " Firebase Kit calls are logged and dropped.");
            Pending.Clear();
#endif
        }

        private static void BecomeReady()
        {
            Status = FirebaseStatus.Ready;
            FailureReason = null;
            var settings = FirebaseKitSettings.OrDefaults();

            // Settings first (consent, collection), then the calls the game made while waiting.
            if (!SkipModulesForTests)
            {
                try { ModuleStartup.AfterFirebase(settings); }
                catch (Exception exception) { Debug.LogException(exception); }
            }

            if (Pending.Dropped > 0)
                Debug.LogWarning($"[FirebaseKit] {Pending.Dropped} call(s) made before Firebase was ready were dropped (queue limit {Pending.Capacity}).");
            Pending.RunAll(Debug.LogException);

            try { OnReady?.Invoke(); }
            catch (Exception exception) { Debug.LogException(exception); }
        }

        private static void Fail(string reason)
        {
            Status = FirebaseStatus.Failed;
            FailureReason = reason;
            Debug.LogError($"[FirebaseKit] {reason}");
            if (Pending.Count > 0)
                Debug.LogWarning($"[FirebaseKit] {Pending.Count} call(s) made before Firebase started were dropped.");
            Pending.Clear();
            try { OnInitFailed?.Invoke(reason); }
            catch (Exception exception) { Debug.LogException(exception); }
        }

        // ── Calls ──────────────────────────────────────────────────────────────
        /// <summary>
        /// Runs the action now when Firebase is ready, or queues it until it is. Dropped when Firebase
        /// fails to start or its SDK is missing.
        /// </summary>
        public static void WhenReady(Action action)
        {
            if (action == null) return;
            switch (Status)
            {
                case FirebaseStatus.Ready:
                    RunOnMainThread(action);
                    break;
                case FirebaseStatus.NotStarted:
                case FirebaseStatus.Starting:
                    RunOnMainThread(() =>
                    {
                        if (IsReady) action();
                        else if (Status == FirebaseStatus.NotStarted || Status == FirebaseStatus.Starting) Pending.Add(action);
                    });
                    break;
            }
        }

        /// <summary>Sets the player's ID for both Analytics and Crashlytics. Pass null to clear it.</summary>
        public static void SetUserId(string userId)
        {
            AnalyticsKit.SetUserId(userId);
            CrashlyticsKit.SetUserId(userId);
        }

        /// <summary>Runs the action on Unity's main thread: now when already on it, otherwise as soon as possible.</summary>
        public static void RunOnMainThread(Action action)
        {
            if (action == null) return;
            if (_mainContext == null || Thread.CurrentThread.ManagedThreadId == _mainThreadId)
            {
                action();
                return;
            }
            _mainContext.Post(_ =>
            {
                try { action(); }
                catch (Exception exception) { Debug.LogException(exception); }
            }, null);
        }

        // ── Tests ──────────────────────────────────────────────────────────────
        internal static int PendingCount => Pending.Count;

        // Tests drive the status by hand; this keeps them from calling into a real Firebase SDK.
        internal static bool SkipModulesForTests;

        /// <summary>Puts the manager in a state without starting the SDK, for tests.</summary>
        internal static void SetStatusForTests(FirebaseStatus status)
        {
            if (status == FirebaseStatus.Ready) BecomeReady();
            else if (status == FirebaseStatus.Failed) Fail("test failure");
            else Status = status;
        }

        internal static void ResetForTests() => ResetStatics();
    }
}
