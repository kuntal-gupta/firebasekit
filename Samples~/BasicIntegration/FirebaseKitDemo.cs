using FirebaseKit;
using UnityEngine;
using UnityEngine.UI;

namespace FirebaseKit.Samples
{
    /// <summary>
    /// Shows the main Firebase Kit calls. Add it to an object in your scene and assign the buttons and the
    /// status label in the Inspector. Click actions are wired here in code.
    /// </summary>
    public class FirebaseKitDemo : MonoBehaviour
    {
        [SerializeField] private Text statusLabel;
        [SerializeField] private Button logEventButton;
        [SerializeField] private Button levelCompleteButton;
        [SerializeField] private Button nonFatalButton;
        [SerializeField] private Button crashButton;

        private int _level = 1;

        private void Awake()
        {
            if (statusLabel == null) Debug.LogError("[FirebaseKitDemo] Status Label is not assigned.", this);
            Bind(logEventButton, nameof(logEventButton), LogEvent);
            Bind(levelCompleteButton, nameof(levelCompleteButton), CompleteLevel);
            Bind(nonFatalButton, nameof(nonFatalButton), RecordNonFatal);
            Bind(crashButton, nameof(crashButton), Crash);
        }

        private void OnEnable()
        {
            FirebaseManager.OnReady += ShowStatus;
            FirebaseManager.OnInitFailed += OnFailed;
            MessagingKit.OnMessageReceived += OnMessage;
            ShowStatus();
        }

        private void OnDisable()
        {
            FirebaseManager.OnReady -= ShowStatus;
            FirebaseManager.OnInitFailed -= OnFailed;
            MessagingKit.OnMessageReceived -= OnMessage;
        }

        private void LogEvent()
        {
            AnalyticsKit.LogEvent("demo_button", ("level", _level), ("source", "demo"));
            SetStatus("Logged demo_button");
        }

        private void CompleteLevel()
        {
            AnalyticsKit.LogLevelEnd($"level_{_level}", success: true);
            AnalyticsKit.LogEarnCurrency("coins", 25);
            CrashlyticsKit.SetCustomKey("level", ++_level);
            SetStatus($"Level complete, now on level {_level}");
        }

        private void RecordNonFatal()
        {
            try { throw new System.InvalidOperationException("Demo non-fatal error"); }
            catch (System.Exception e) { CrashlyticsKit.RecordException(e); }
            SetStatus("Recorded a non-fatal error");
        }

        // Throws an uncaught exception. With Report Uncaught Exceptions As Fatal on, it shows as a crash
        // in Crashlytics after the app restarts.
        private void Crash() => throw new System.Exception("Firebase Kit demo crash");

        private void OnMessage(PushMessage message) =>
            SetStatus($"Push: {message.Title} {message.Body} (opened: {message.OpenedFromNotification})");

        private void OnFailed(string reason) => SetStatus("Firebase failed: " + reason);

        private void ShowStatus() => SetStatus("Firebase: " + FirebaseManager.Status);

        private void SetStatus(string text)
        {
            if (statusLabel != null) statusLabel.text = text;
            Debug.Log("[FirebaseKitDemo] " + text);
        }

        private void Bind(Button button, string field, UnityEngine.Events.UnityAction action)
        {
            if (button == null) { Debug.LogError($"[FirebaseKitDemo] {field} is not assigned.", this); return; }
            button.onClick.AddListener(action);
        }
    }
}
