# Firebase Kit Setup Guide

This guide takes you from an empty project to Analytics, Crashlytics and push notifications working on a device.

## 1. Add the package

**Package Manager → + → Add package from git URL…**

```
https://github.com/kuntal-gupta/firebasekit.git#v1.0.0
```

Or in `Packages/manifest.json`:

```json
"com.puzzlecraftgames.firebasekit": "https://github.com/kuntal-gupta/firebasekit.git#v1.0.0"
```

The kit compiles without Firebase. Until the SDK is in, every call is safe and does nothing.

## 2. Add the Firebase SDK

1. Download the [Firebase Unity SDK](https://firebase.google.com/download/unity) (12.0.0 or newer) and unzip it.
2. Add the packages you need. Either way works:
   - **Tarballs (recommended):** copy the `.tgz` files into a folder in your project (for example `Packages/firebase/`) and add each with **Package Manager → + → Add package from tarball…**: first `com.google.external-dependency-manager`, then `com.google.firebase.app`, then `com.google.firebase.analytics`, `com.google.firebase.crashlytics` and `com.google.firebase.messaging` as you need them.
   - **.unitypackage:** import `FirebaseAnalytics.unitypackage` and the others with **Assets → Import Package → Custom Package**.
3. Open **Tools → Firebase Kit → Setup Window**. Each module shows **✔ Installed**.
   - With tarballs the kit turns each module on by itself.
   - With .unitypackage files the window shows **Found, define not set**. Press **Add Scripting Defines** once; Unity recompiles and the modules turn on.

## 3. Add the config files

1. In the [Firebase console](https://console.firebase.google.com/), open **Project settings → Your apps** and add an Android and an iOS app with your package name / bundle ID.
2. Download `google-services.json` (Android) and `GoogleService-Info.plist` (iOS) and put both anywhere in `Assets`.
3. The setup window's **Config Files** section shows **✔** for each. It also tells you when a file is named `google-services (2).json` (a browser adds that when you download twice) or when there are two copies.

## 4. Settings

The setup window creates `Assets/Resources/FirebaseKit/FirebaseKitSettings.asset`. The defaults suit most games:

- **Initialize On Start** starts Firebase before the first scene. If you show your own consent screen first, turn it off and call `FirebaseManager.Initialize()` once the player answers, after `AnalyticsKit.SetConsent(...)`.
- **Verbose Logs** prints every call, which helps while you add events.

## 5. Analytics

```csharp
AnalyticsKit.LogEvent("shop_opened");
AnalyticsKit.LogEvent("item_bought", ("item", "hint_pack"), ("price", 100));
AnalyticsKit.LogLevelStart("level_3");
AnalyticsKit.LogLevelEnd("level_3", success: false);
AnalyticsKit.LogScreen("Main Menu");
```

Names must start with a letter, use only letters, digits and `_`, be at most 40 characters (24 for user properties), and must not start with `firebase_`, `google_` or `ga_`. A bad name is reported in the Console and the event is not sent. Text values are cut to 100 characters, and an event keeps at most 25 parameters.

To see events right away, turn on DebugView: on Android run `adb shell setprop debug.firebase.analytics.app <package name>`, on iOS add `-FIRDebugEnabled` to the Xcode scheme's arguments. Then open **Analytics → DebugView** in the console. Normal reports take up to a day.

**Consent (GDPR):** `AnalyticsKit.SetConsent(analytics, ads)` sets Google Consent Mode v2 (`analytics_storage`, and `ad_storage`, `ad_user_data`, `ad_personalization`). The defaults come from the settings and are sent when Firebase starts.

## 6. Crashlytics

Crashes and uncaught exceptions are reported by themselves. Add context:

```csharp
CrashlyticsKit.SetCustomKey("level", 12);
CrashlyticsKit.Log("Started daily challenge");
CrashlyticsKit.RecordException(caughtException);
```

**Breadcrumbs** adds Unity log messages (errors by default) to the next crash report.

**Test it:** build to a device, throw an exception from a button (`throw new System.Exception("test crash");`), restart the app, and the report shows in the console within a few minutes.

**Android IL2CPP symbols:** to see file names and lines in native crashes, tick **Build Settings → Create symbols.zip**, then after each release build run:

```bash
firebase crashlytics:symbols:upload --app=<your Android app ID> <path to the unzipped symbols>
```

The app ID is `mobilesdk_app_id` in `google-services.json`. On iOS the SDK uploads the dSYM files during the Xcode build.

## 7. Cloud Messaging (push notifications)

1. Add `com.google.firebase.messaging` (step 2).
2. In the settings turn on **Cloud Messaging → Enabled**.
3. Listen for messages:

   ```csharp
   MessagingKit.OnMessageReceived += message =>
   {
       Debug.Log($"{message.Title}: {message.Body}");
       if (message.OpenedFromNotification && message.GetData("reward") != null)
           GiveCoins(int.Parse(message.GetData("reward")));
   };
   ```

   A message that arrived before you subscribed (for example the notification the player tapped to open the game) is delivered as soon as you subscribe.
4. Send a test from **Engage → Messaging → New campaign → Notifications** in the console, to a topic (every player joins `all` by default) or to one device's token (`MessagingKit.Token`).

**Android:** Android 13 and newer need the notification permission. With **Request Permission On Start** on, the kit asks when Firebase starts; turn it off and call `MessagingKit.RequestPermission()` at a better moment, for example after the first level. A notification shows in the system tray only while the game is in the background; while it is open you get `OnMessageReceived` instead.

**iOS:**
1. In the [Apple Developer site](https://developer.apple.com/account/resources/authkeys/list) create an APNs key and upload it in the Firebase console under **Project settings → Cloud Messaging**.
2. In Xcode add the **Push Notifications** capability and **Background Modes → Remote notifications**.
3. The SDK asks the player for permission when Messaging starts.

## 8. Ad revenue from Ads & IAP Kit

With [Ads & IAP Kit](https://github.com/kuntal-gupta/adsiapkit) 2.5.0 or newer installed, turn on **Analytics → Log Ad Revenue**. Every paid impression is logged as `ad_impression` with `ad_platform`, `ad_source`, `ad_format`, `ad_unit_name`, `currency` and `value`, which Firebase uses for ad revenue reports.

Avoid counting revenue twice:
- Turn **off** Ads & IAP Kit's own **Log Ad Revenue To Firebase** (Ads tab → General Settings). The setup window warns when both are on.
- If your AdMob app is linked to Firebase, AdMob already sends `ad_impression` for AdMob ads. Leave this setting off in that case.

## 9. Scripting define

Firebase Kit adds the `FIREBASE_KIT` scripting define for Android, iOS and Standalone when it is installed, and removes it just before it is uninstalled. You never set it by hand. Put every line of game code that names a Firebase Kit type (the `using FirebaseKit;` too) inside `#if FIREBASE_KIT`, with a fallback in `#else` where a value is returned. Then removing the package turns those calls off and the game still compiles.

## Troubleshooting

| Problem | Fix |
|---|---|
| Setup window shows a module as **Not installed** | Add its package (step 2). After a .unitypackage import, press **Add Scripting Defines**. |
| Console: `Firebase dependencies are not available` | On Android, the device's Google Play services is missing or out of date. Test on a device with the Play Store. |
| Console: `Firebase could not start` | A config file is missing or has the wrong name. Check the setup window's **Config Files** section. |
| No events in Analytics | Reports take up to a day. Use DebugView (step 5). Check that collection and consent are on. |
| No push notifications on iOS | Check the APNs key and the two Xcode capabilities (step 7). |
| Calls do nothing in the editor | Firebase runs in the editor only partly. Test Analytics, Crashlytics and Messaging on a device. |
