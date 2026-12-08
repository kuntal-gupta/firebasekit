# Firebase Kit

Firebase Analytics, Crashlytics and Cloud Messaging for Unity games, with nothing to set up in a scene. Install the Firebase SDK modules you want, open one setup window, and call `AnalyticsKit`, `CrashlyticsKit` and `MessagingKit` from anywhere.

- **Starts by itself:** Firebase is checked and started before the first scene loads. Calls made before it is ready wait in a queue and run in order once it is.
- **Safe without the SDK:** every call compiles and does nothing when a Firebase module is not installed, so you can add the kit first and the SDK later.
- **Analytics:** events with plain C# values, Google's recommended game events, user properties, Consent Mode v2, and name checks that report mistakes in the Console instead of losing the event.
- **Crashlytics:** custom keys, logs, non-fatal exceptions, and Unity errors added to crash reports as breadcrumbs.
- **Cloud Messaging:** push notifications and topics, the Android 13 permission, and the notification that opened the game delivered even if you subscribe late.
- **Ads & IAP Kit:** logs ad revenue from [Ads & IAP Kit](https://github.com/kuntal-gupta/adsiapkit) 2.5.0+ as `ad_impression`.
- **Main thread:** every callback and event runs on Unity's main thread.

**New here? Follow the [Setup Guide](Documentation~/SetupGuide.md).**

## Requirements

- Unity 2022.3 or newer
- Android or iOS build target
- [Firebase Unity SDK](https://firebase.google.com/download/unity) 12.0.0 or newer: FirebaseApp plus the modules you use (Analytics, Crashlytics, Messaging)
- A Firebase project with `google-services.json` (Android) and `GoogleService-Info.plist` (iOS) in `Assets`

## Installation

**Package Manager → + → Add package from git URL…**

```
https://github.com/kuntal-gupta/firebasekit.git#v1.1.0
```

Or add it to `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.puzzlecraftgames.firebasekit": "https://github.com/kuntal-gupta/firebasekit.git#v1.1.0"
  }
}
```

The `#v1.1.0` tag pins a release; leave it out to follow `main`.

Then add the Firebase SDK (see the [Setup Guide](Documentation~/SetupGuide.md#2-add-the-firebase-sdk)) and open **Tools → Firebase Kit → Setup Window**, which creates the settings asset and shows what is missing.

## Usage

```csharp
using FirebaseKit;

// Analytics
AnalyticsKit.LogEvent("boss_beaten", ("boss", "dragon"), ("time", 42.5f), ("hard_mode", true));
AnalyticsKit.LogLevelStart("level_12");
AnalyticsKit.LogLevelEnd("level_12", success: true);
AnalyticsKit.LogEarnCurrency("coins", 50);
AnalyticsKit.SetUserProperty("favorite_mode", "daily");
AnalyticsKit.SetConsent(analytics: true, ads: false);

// Crashlytics
CrashlyticsKit.SetCustomKey("level", 12);
CrashlyticsKit.Log("Opened shop");
try { LoadSave(); } catch (Exception e) { CrashlyticsKit.RecordException(e); }

// Both
FirebaseManager.SetUserId(playerId);

// Cloud Messaging (turn it on in the settings first)
MessagingKit.OnMessageReceived += message =>
{
    if (message.OpenedFromNotification) GiveReward(message.GetData("reward"));
};
MessagingKit.Subscribe("news");

// Startup
FirebaseManager.OnReady += () => Debug.Log("Firebase is ready");
FirebaseManager.OnInitFailed += reason => Debug.LogWarning(reason);
```

Values can be `int`, `long`, `float`, `double`, `bool` (sent as 1 or 0), `string` or an enum (sent as its name).

## Scripting define

While Firebase Kit is installed, it adds the `FIREBASE_KIT` scripting define for Android, iOS and Standalone, and it removes it just before the package is uninstalled. Wrap your game's Firebase Kit calls in it, so removing the package only turns them off:

```csharp
#if FIREBASE_KIT
using FirebaseKit;
#endif

public static void LevelDone(int level)
{
#if FIREBASE_KIT
    AnalyticsKit.LogLevelEnd($"level_{level}", success: true);
#endif
}
```

## Settings

**Tools → Firebase Kit → Setup Window** edits `Assets/Resources/FirebaseKit/FirebaseKitSettings.asset`:

| Setting | Default | What it does |
|---|---|---|
| Initialize On Start | on | Start Firebase before the first scene. Off: call `FirebaseManager.Initialize()` yourself, for example after a consent screen. |
| Verbose Logs | off | Print every call to the Console, also when the SDK is missing. |
| Analytics → Collection Enabled | on | Collect Analytics data. |
| Analytics → Default Analytics / Ads Consent | on | Consent Mode v2 values sent when Firebase starts. |
| Analytics → Log Ad Revenue | off | Log Ads & IAP Kit ad revenue as `ad_impression`. |
| Crashlytics → Collection Enabled | on | Send crash reports. |
| Crashlytics → Report Uncaught Exceptions As Fatal | on | Uncaught C# exceptions count as crashes. |
| Crashlytics → Breadcrumbs | Error | Unity log messages added to crash reports. |
| Cloud Messaging → Enabled | off | Turn on push notifications. |
| Cloud Messaging → Request Permission On Start | on | Ask for the Android 13+ notification permission when Firebase starts. |
| Cloud Messaging → Default Topics | `all` | Topics every player joins. |

## License

MIT. See [LICENSE.md](LICENSE.md).
