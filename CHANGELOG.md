# Changelog

All notable changes to this package are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [1.1.0] - 2026-12-08

### Added
- The `FIREBASE_KIT` scripting define is added for Android, iOS and Standalone while the package is installed and removed just before it is uninstalled, so game code can wrap Firebase Kit calls in `#if FIREBASE_KIT`.

## [1.0.0] - 2026-12-07

### Added
- `FirebaseManager` starts Firebase before the first scene (or when you call `Initialize()`), checks Google Play services, and runs calls made before it is ready in order once it is. `Status`, `IsReady`, `OnReady`, `OnInitFailed`, `WhenReady(action)` and `SetUserId(id)`.
- `AnalyticsKit`: events with C# values, recommended game events (`LogLevelStart`, `LogLevelEnd`, `LogLevelUp`, `LogScore`, `LogEarnCurrency`, `LogSpendCurrency`, `LogScreen`, `LogTutorialBegin`, `LogTutorialComplete`), user properties, user ID, collection on/off, Consent Mode v2, `ResetData` and `GetAppInstanceId`. Names and values are checked against Google's limits, and problems are reported in the Console.
- `CrashlyticsKit`: `Log`, `RecordException`, `SetCustomKey`, `SetUserId`, collection on/off, fatal uncaught exceptions, and Unity log messages as breadcrumbs.
- `MessagingKit`: push messages as `PushMessage` on the main thread, the registration token, topics, the Android 13 notification permission, and default topics.
- Logging Ads & IAP Kit (2.5.0+) ad revenue as `ad_impression`.
- Setup window (**Tools → Firebase Kit → Setup Window**): SDK status per module, scripting defines for .unitypackage installs, config file checks, settings, and notes on Crashlytics symbols and iOS push setup.
- Every call is safe when a Firebase module is not installed.
