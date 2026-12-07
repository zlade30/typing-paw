# Install tracking (Meta and TikTok)

The game tells Meta (Facebook, Instagram) and TikTok when it is installed and opened, so
their **app install ads** can count installs, show the cost per install, and find more
players like the ones who install. Both tools are free: Meta's SDK and TikTok's App
Events SDK, with no tracking service in between.

The code is `Assets/Scripts/InstallTracking.cs`, with the iPhone side in
`Assets/Plugins/iOS/PawInstallTracking.swift` and the build step in
`Assets/Editor/InstallTrackingBuild.cs`. The SDKs come in through
`Assets/Editor/InstallTrackingDependencies.xml` (Android libraries; Swift packages on
iPhone), like AdMob and RevenueCat.

| SDK | Android | iPhone |
|---|---|---|
| Meta | `com.facebook.android:facebook-core` 19.0.1 (app events only, no Login) | `FacebookCore`, Swift package 19.0.1 |
| TikTok | `com.github.tiktok:tiktok-business-android-sdk` 1.7.1 (from JitPack) | `TikTokBusinessSDK`, Swift package 1.7.2 |

## How it behaves

- The game sends no events of its own. Both SDKs log installs, launches and return
  visits by themselves once started.
- **Never in Europe, the UK or Switzerland.** Tracking starts only where Google's consent
  check (`RewardedAds`) says no consent is needed. Google's message asks about Google's
  own ad partners, not Meta or TikTok, so the game does not start them there at all.
  If the consent check fails (no network), they stay off for that session.
- **iPhone: Apple's "Allow tracking?" prompt.** It is asked once, 1.5 seconds after the
  first game ends (or 3 seconds into a later session if no game was ever finished). The
  SDKs start after the player answers, either way: with "Allow" they get the advertising
  ID; with "Ask App Not to Track" Meta and TikTok count installs only through Apple's own
  private reports (SKAdNetwork, Meta's Aggregated Event Measurement), which are delayed
  and grouped. The prompt's text is in `InstallTrackingBuild.TrackingPromptText`:

  > This lets us see which ads brought you to Typing Paw, and helps show you ads that suit
  > you better.

  The same answer also lets AdMob use the advertising ID, which usually raises what each
  rewarded ad pays.
- **Development builds** start them too, with TikTok in debug mode: its events then show
  under Test Events in TikTok Events Manager rather than in the ad reports.
- **Off until set up.** Each platform starts only when its ids are filled in (below). The
  SDKs are always built in, but without ids they stay idle. Tracking also needs the AdMob
  ad unit id for that phone, since the consent check runs with the ads.

## 1. Set up the Meta app

At [developers.facebook.com](https://developers.facebook.com/apps/) > **Create app**,
signed in with the account that runs the Facebook Page and ad account:

- [ ] Create the app (use case: other / app events or ads; it is not for Facebook Login).
      Name it Typing Paw; contact email support@zalstudio.dev.
- [ ] **App settings > Basic**: privacy policy URL https://typingpaw.zalstudio.dev/privacy/,
      category Games, the app icon. Add two platforms:
      - Android: package name `com.zalstudio.typingpaw`, class name
        `com.unity3d.player.UnityPlayerGameActivity`. Key hashes are only for Facebook
        Login and can be left empty.
      - iOS: bundle id `com.zalstudio.typingpaw`, iPhone Store ID `6841741380`.
- [ ] Switch the app to **Live**.
- [ ] Copy the **App ID** (App settings > Basic) and the **Client Token** (App settings >
      Advanced > Security). Both ship inside the game: they are not secrets.
- [ ] In Ads Manager, the app must be linked to the ad account before App promotion
      campaigns can pick it (Business settings > Data sources > Apps).

## 2. Set up the TikTok apps

In [TikTok Ads Manager](https://ads.tiktok.com/) > **Tools > Events** (Events Manager) >
App events > **Connect data source** > App, once for each store:

- [ ] Android: the Google Play link. Data connection: **TikTok SDK** (App Events SDK).
- [ ] iOS: the App Store link. Data connection: TikTok SDK.
- [ ] For each, copy its **TikTok App ID** and **App Secret**. They ship inside the game.

Using TikTok's SDK means agreeing to the TikTok For Business Commercial Terms and the
TikTok Business Products (Data) Terms; Events Manager shows them when the app is added.

## 3. Put the ids in the game

`Assets/Resources/Shop.asset` > **Install tracking (Meta, TikTok)**: Meta App ID, Meta
Client Token, and the TikTok App ID and App Secret for Android and for iOS. Then build:
Android build 8 (`tools/build-android.sh`) and iPhone build 6.

## 4. Store forms (before each release goes out)

These change with the first build that has tracking in it:

- **App Store Connect > App Privacy.** Data is now **used for tracking**, because of the
  prompt. Mark as "used to track you": Identifiers > Device ID, Usage Data > Advertising
  Data, and Location > Coarse Location (Third-Party Advertising). Add Usage Data > Product
  Interaction for Meta and TikTok if it is not there (it is, for AdMob). Then press
  **Publish** on that page. Apple reviews the build with the prompt in it: the App Review
  notes can say it is shown after the first game.
- **Google Play > App content > Data safety.** Already declares device or other IDs,
  approximate location and app interactions, shared for advertising (AdMob). Check that
  "shared" also covers analytics and advertising for Meta and TikTok; nothing new is
  collected.
- The privacy policy (`site/privacy/`) has the section "Measuring our own ads" (7
  December 2026).

## 5. Check it works

Tried on 7 December 2026 with made-up ids (so Meta and TikTok answered "unknown app"):

- [x] Android test build on the PawPlay emulator: before the consent check Meta sends
      nothing ("GraphRequest can't be used when Facebook SDK isn't fully initialized");
      then the log shows `[PawType] Install tracking: Meta started` and `TikTok started
      (debug mode)`, Meta calls its servers and TikTok queues its install and launch events.
- [x] The same build pretending to be in Europe (UMP debug geography): Google's consent
      message shows, and after "Consent" the log says `Install tracking stays off: consent
      is asked for here`. Ads still load.
- [x] iPhone simulator: the game starts (Meta's frameworks are embedded in the app), the
      prompt shows with the text above, and after "Ask App Not to Track" both SDKs start
      ("TikTok SDK Initialized Successfully!"). On the next launch they start at once.
- [ ] With the real ids: Meta Events Manager > the app shows "App install" and "Launch
      app" within an hour or so of a fresh install.
- [ ] With the real ids: TikTok Events Manager > the app > Test Events (development
      builds) or Overview (release builds) shows Install and Launch.
- [ ] A real iPhone: the prompt comes a moment after the first game ends, once, and the
      game carries on whatever the answer.
