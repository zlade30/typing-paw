# Ads setup (Google AdMob)

The game shows **rewarded ads** only: the player chooses to watch one, and gets
something for it. There are three places:

| Where | What the ad gives |
|---|---|
| Get Coins window | Coins (a few a day) |
| "Keep going?" card | The run carries on, once a game |
| Game over card | That game's coins doubled |

The ads come from Google AdMob through the Google Mobile Ads Unity plugin
(`com.google.ads.mobile` 11.7.0, from OpenUPM). The code is in
`Assets/Scripts/RewardedAds.cs`. In the Unity editor a stand-in "Test ad" panel plays
instead.

**Right now the project holds Google's sample ids, which show test ads only and earn
nothing.** The steps below swap in the real ones. `tools/build-android.sh` warns while
the sample ids are still there.

## 1. AdMob account and apps

- [ ] Create or sign in to an AdMob account at https://admob.google.com with the
      developer's Google account. It is free. Fill in the payments details when asked
      (Google pays once earnings pass $100).
- [ ] Apps > **Add app**, twice: Android and iOS. While the game is not in the stores
      yet, answer "No" to "Is the app listed on a supported app store?" and name it
      Typing Paw. Link each to its store listing later (App settings > App stores), once
      the game is live.
- [ ] In each app: Ad units > Add ad unit > **Rewarded**. Name it "Rewarded". Leave the
      reward settings as they are (the game decides the reward itself).

That gives four ids:

| What | Looks like | Where it goes |
|---|---|---|
| Android app id | `ca-app-pub-…~…` | Unity: Assets > Google Mobile Ads > Settings |
| iOS app id | `ca-app-pub-…~…` | the same window |
| Android rewarded ad unit id | `ca-app-pub-…/…` | `Assets/Resources/Shop.asset` > Ads (AdMob) |
| iOS rewarded ad unit id | `ca-app-pub-…/…` | the same |

They are not secrets: they ship inside the app. Leaving an ad unit id empty turns ads
off on that platform (the ad buttons then stay hidden or greyed).

## 2. The consent message (Europe)

Players in the EEA, the UK and Switzerland must be asked before ads are loaded. The
game does the asking with Google's own window, but the message has to exist first:

- [ ] AdMob > **Privacy & messaging** > European regulations > Create message, for
      both apps. Pick the privacy policy URL
      (https://typingpaw.zalstudio.dev/privacy/) and publish it.
- [ ] Optional: the same for US state regulations.

With the sample ids the game skips this step, since they belong to no account. With
real ids it asks at every launch, shows the message only where it is needed, and adds an
**Ad Privacy** button to Settings for players who have choices to change.

## 3. app-ads.txt

- [ ] AdMob shows a line to publish (Apps > app-ads.txt). Put it in `site/app-ads.txt`
      so it is served at https://typingpaw.zalstudio.dev/app-ads.txt, and set that
      website as the developer website on both store listings. Without it ads still
      show, but earn less.

## 4. Who the game is for

Decide this once, and say the same everywhere (the stores' forms, AdMob, the privacy
policy):

- **13 and over** (not made for children): the simplest. Nothing more to do in the
  game.
- **All ages, children included**: Google Play's Families policy and Apple's Kids rules
  then apply. Ads must be marked child-directed (no advertising ID, no personalised
  ads), which is one line in `RewardedAds.StartAds`
  (`TagForChildDirectedTreatment = TagForChildDirectedTreatment.True`), and the privacy
  policy's Ads section must be changed to match.

Either way the game only asks for ads rated **G** (general audiences).

## 5. Store forms

- Google Play > App content: **Ads**: yes, the app contains ads. **Data safety**: add
  what AdMob collects (device or other IDs, approximate location, app interactions,
  diagnostics; shared for advertising). **Advertising ID**: yes, used for advertising.
- App Store Connect > App Privacy: add the same (Identifiers: Device ID; Usage Data:
  Advertising Data; Location: Coarse; Diagnostics), used for third-party advertising.
  The game does not show Apple's tracking prompt, so "used to track you" stays No.

## 6. Building

- Android: nothing new. The Android libraries (Google Mobile Ads 25.5.0 and the User
  Messaging Platform 4.0.0) are in `Assets/Plugins/Android/mainTemplate.gradle`, put
  there by the External Dependency Manager. Minimum Android is 8.0 (API 26).
- iOS: the Google Mobile Ads and User Messaging Platform SDKs come in as Swift
  packages, like RevenueCat, fetched on the first build. The plugin writes the app id
  and Google's SKAdNetwork ids into Info.plist.

## 7. Try it

Tested with Google's sample ids on 2 December 2026:

- [x] Android (PawPlay emulator, a test build installed beside the Play copy): a test
      ad loads at start-up. Get Coins: three ads, 50 coins each (50 → 200), then
      "That's all for today". Keep going?: the ad carries the run on with the limit
      reset, and the next card in the same game offers no ad. Game over: Double coins
      turns "+1 coin" into "+2 coins" and the button stays as "Doubled!".
- [ ] iPhone (a real iPhone 15 Pro): the build compiles and installs (Xcode, with
      Google's Swift packages), Info.plist carries the app id and 50 SKAdNetwork ids,
      and a test ad loads at start-up (seen in the phone's log). Watching one in each
      of the three places is still to be checked by hand.
- [ ] The consent message and the Ad Privacy button: they need real ids and a
      published message, so they are untested. Settings was only checked for layout
      with the button forced on.
- [ ] Closing an ad before its end gives nothing: Google's test ad has no early close
      button, so this is unchecked.

- Test ads say "Test Ad" in a corner. Never tap through real ads on your own app:
  AdMob can suspend an account for it. With the real ids in, either keep using the
  sample ids for testing or add your phone as a test device (AdMob > Settings > Test
  devices).
- Check each of the three places: the ad opens, the music stops while it plays, closing
  it early gives nothing, watching to the end gives the reward once.
