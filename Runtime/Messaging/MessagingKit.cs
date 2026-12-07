using System;
using System.Collections.Generic;
using UnityEngine;

#if FIREBASE_MESSAGING_ENABLED
using Firebase.Messaging;
#endif

namespace FirebaseKit
{
    /// <summary>
    /// Push notifications with Firebase Cloud Messaging. Turn it on in the settings (Cloud Messaging >
    /// Enabled) and install the Firebase Messaging SDK. Events are raised on the main thread. Every call
    /// is safe when Messaging is off or the SDK is missing.
    /// </summary>
    public static class MessagingKit
    {
        private static readonly List<PushMessage> Early = new List<PushMessage>();
        private const int MaxEarlyMessages = 20;
        private static Action<PushMessage> _onMessageReceived;
        private static bool _started;

        /// <summary>True when the Firebase Messaging SDK (com.google.firebase.messaging) is installed.</summary>
        public static bool IsSdkInstalled
        {
            get
            {
#if FIREBASE_MESSAGING_ENABLED
                return true;
#else
                return false;
#endif
            }
        }

        /// <summary>True once Messaging has started (Firebase ready and Messaging enabled in the settings).</summary>
        public static bool IsStarted => _started;

        /// <summary>This device's registration token, for sending to one device from your server. Null until received.</summary>
        public static string Token { get; private set; }

        /// <summary>Raised on the main thread when the registration token arrives or changes.</summary>
        public static event Action<string> OnTokenReceived;

        /// <summary>
        /// Raised on the main thread for each message. A message that arrived before anything listened (for
        /// example the notification that opened the game) is delivered as soon as you subscribe.
        /// </summary>
        public static event Action<PushMessage> OnMessageReceived
        {
            add
            {
                _onMessageReceived += value;
                if (value == null || Early.Count == 0) return;
                var early = Early.ToArray();
                Early.Clear();
                foreach (var message in early) Deliver(value, message);
            }
            remove => _onMessageReceived -= value;
        }

        // Supports Enter Play Mode without a domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Stop();
            Early.Clear();
            _onMessageReceived = null;
            OnTokenReceived = null;
            Token = null;
        }

        // ── Calls ──────────────────────────────────────────────────────────────
        /// <summary>Joins a topic, so messages sent to it from the Firebase console reach this device.</summary>
        public static void Subscribe(string topic)
        {
            if (!IsValidTopic(topic)) { Debug.LogError($"[FirebaseKit] Topic '{topic}' is not valid. Use letters, digits and -_.~%"); return; }
            FirebaseKitSettings.Log($"Messaging subscribe {topic}");
#if FIREBASE_MESSAGING_ENABLED
            FirebaseManager.WhenReady(() =>
            {
                if (!_started) return;
                FirebaseMessaging.SubscribeAsync(topic).ContinueWith(task =>
                {
                    if (task.IsFaulted) FirebaseManager.RunOnMainThread(() =>
                        Debug.LogWarning($"[FirebaseKit] Could not join topic '{topic}': {task.Exception?.GetBaseException().Message}"));
                });
            });
#endif
        }

        /// <summary>Leaves a topic.</summary>
        public static void Unsubscribe(string topic)
        {
            if (!IsValidTopic(topic)) { Debug.LogError($"[FirebaseKit] Topic '{topic}' is not valid."); return; }
            FirebaseKitSettings.Log($"Messaging unsubscribe {topic}");
#if FIREBASE_MESSAGING_ENABLED
            FirebaseManager.WhenReady(() =>
            {
                if (!_started) return;
                FirebaseMessaging.UnsubscribeAsync(topic).ContinueWith(task =>
                {
                    if (task.IsFaulted) FirebaseManager.RunOnMainThread(() =>
                        Debug.LogWarning($"[FirebaseKit] Could not leave topic '{topic}': {task.Exception?.GetBaseException().Message}"));
                });
            });
#endif
        }

        /// <summary>
        /// On Android 13 and newer, asks the player to allow notifications (once; Android remembers the
        /// answer). Does nothing on older Android and in the editor. On iOS, the Firebase SDK asks by itself
        /// when Messaging starts.
        /// </summary>
        public static void RequestPermission()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                {
                    if (version.GetStatic<int>("SDK_INT") < 33) return;
                }
                const string permission = "android.permission.POST_NOTIFICATIONS";
                if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(permission))
                    UnityEngine.Android.Permission.RequestUserPermission(permission);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[FirebaseKit] Could not ask for the notification permission: {exception.Message}");
            }
#endif
        }

        // Firebase topic names: [a-zA-Z0-9-_.~%]{1,900}
        internal static bool IsValidTopic(string topic)
        {
            if (string.IsNullOrEmpty(topic) || topic.Length > 900) return false;
            foreach (var c in topic)
            {
                var ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') ||
                         c == '-' || c == '_' || c == '.' || c == '~' || c == '%';
                if (!ok) return false;
            }
            return true;
        }

        // ── Delivery ───────────────────────────────────────────────────────────
        /// <summary>Raises the message to listeners, or keeps it until one subscribes. Main thread only.</summary>
        internal static void Receive(PushMessage message)
        {
            if (message == null) return;
            FirebaseKitSettings.Log($"Messaging received {message}");
            var listeners = _onMessageReceived;
            if (listeners == null)
            {
                if (Early.Count >= MaxEarlyMessages) Early.RemoveAt(0);
                Early.Add(message);
                return;
            }
            Deliver(listeners, message);
        }

        private static void Deliver(Action<PushMessage> listeners, PushMessage message)
        {
            foreach (var d in listeners.GetInvocationList())
            {
                try { ((Action<PushMessage>)d)(message); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
        }

        internal static void ReceiveToken(string token)
        {
            if (string.IsNullOrEmpty(token)) return;
            Token = token;
            FirebaseKitSettings.Log("Messaging token received");
            try { OnTokenReceived?.Invoke(token); }
            catch (Exception exception) { Debug.LogException(exception); }
        }

        internal static int EarlyCount => Early.Count;

        // ── Startup ────────────────────────────────────────────────────────────
        internal static void Start(MessagingSettings settings)
        {
            if (settings == null || !settings.enabled || _started) return;
#if FIREBASE_MESSAGING_ENABLED
            FirebaseMessaging.TokenReceived += OnFirebaseToken;
            FirebaseMessaging.MessageReceived += OnFirebaseMessage;
            _started = true;
            FirebaseKitSettings.Log("Messaging started.");

            if (settings.requestPermissionOnStart) RequestPermission();
            if (settings.defaultTopics != null)
                foreach (var topic in settings.defaultTopics)
                    if (!string.IsNullOrEmpty(topic)) Subscribe(topic.Trim());
#else
            Debug.LogWarning("[FirebaseKit] Cloud Messaging is enabled in the settings, but the Firebase Messaging SDK (com.google.firebase.messaging) is not installed.");
#endif
        }

        private static void Stop()
        {
            if (!_started) return;
#if FIREBASE_MESSAGING_ENABLED
            FirebaseMessaging.TokenReceived -= OnFirebaseToken;
            FirebaseMessaging.MessageReceived -= OnFirebaseMessage;
#endif
            _started = false;
        }

#if FIREBASE_MESSAGING_ENABLED
        // The SDK can raise these on another thread.
        private static void OnFirebaseToken(object sender, TokenReceivedEventArgs args)
        {
            var token = args?.Token;
            FirebaseManager.RunOnMainThread(() => ReceiveToken(token));
        }

        private static void OnFirebaseMessage(object sender, MessageReceivedEventArgs args)
        {
            var m = args?.Message;
            if (m == null) return;
            var message = new PushMessage(m.Notification?.Title, m.Notification?.Body, m.Data,
                                          m.NotificationOpened, m.MessageId, m.From);
            FirebaseManager.RunOnMainThread(() => Receive(message));
        }
#endif
    }
}
