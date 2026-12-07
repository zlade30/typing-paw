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

The real AdMob ids are in (set up 2 December 2026). **Development builds still load
Google's test ads** (`RewardedAds.LoadId`), so trying the game on our own phones never
touches real ads; release builds (`tools/build-android.sh`, or any build without
Development Build ticked) load the real ones.

## 1. AdMob account and apps

- [x] AdMob account (publisher `pub-5178225552865435`), on the developer's Google
      account. Fill in the payments details when AdMob asks (Google pays once
      earnings pass $100).
- [x] Two apps, both named Typing Paw and added as "not listed in a store yet".
      **Once the game is live, link each to its store listing** (Apps > the app > App
      settings > Add store): until then AdMob shows "Requires review / Limited ad
      serving", and the review only starts after the link. Use "Add to an existing
      AdMob app" (the ids below are built into the game), and add the store with "Link
      to Google Play".
- [x] Android app linked to its Google Play listing, 4 December 2026. AdMob's app
      review follows (a few days).
- [ ] iOS app: link it to the App Store listing once Apple approves the game.
- [x] One **Rewarded** ad unit in each, named "Rewarded", reward settings left as they
      are (the game decides the reward itself). New ad units can take an hour to fill.

| What | Id | Where it is |
|---|---|---|
| Android app id | `ca-app-pub-5178225552865435~2269126918` | Unity: Assets > Google Mobile Ads > Settings |
| iOS app id | `ca-app-pub-5178225552865435~1651013963` | the same window |
| Android rewarded ad unit | `ca-app-pub-5178225552865435/3091253990` | `Assets/Resources/Shop.asset` > Ads (AdMob) |
| iOS rewarded ad unit | `ca-app-pub-5178225552865435/1427440656` | the same |

They are not secrets: they ship inside the app. Leaving an ad unit id empty turns ads
off on that platform (the ad buttons then stay hidden or greyed).

## 2. The consent message (Europe)

Players in the EEA, the UK and Switzerland must be asked before ads are loaded. The
game does the asking with Google's own window, but the message has to exist first:

- [x] AdMob > **Privacy & messaging** > European regulations: "Typing Paw consent",
      for both apps, privacy policy https://typingpaw.zalstudio.dev/privacy/, English.
      Buttons: Consent, Do not consent (on in every country), Manage options.
      Published 2 December 2026.
- [ ] Optional: the same for US state regulations.

With Google's sample ids the game skips this step, since they belong to no account. With
the real ids it asks at every launch, shows the message only where it is needed, and adds an
**Ad Privacy** button to Settings for players who have choices to change.

## 3. app-ads.txt

- [x] `site/app-ads.txt` holds AdMob's line, so it is served at
      https://typingpaw.zalstudio.dev/app-ads.txt once the site is hosted.
- [x] The main domain too: AdMob looks for the file at the root domain (zalstudio.dev),
      which has no site of its own. Cloudflare > zalstudio.dev > Rules > Redirect Rules >
      "app-ads.txt to Typing Paw site" sends `zalstudio.dev/app-ads.txt` (http and
      https) to the file above with a 301, and nothing else on the domain. Redirects
      within the same root domain are allowed by the app-ads.txt standard. Added
      4 December 2026. If zalstudio.dev gets a site of its own, put the file there and
      remove the rule.
- [ ] Set https://typingpaw.zalstudio.dev/ as the developer website on both store
      listings, so AdMob can find it. Without it ads still show, but earn less.

## 4. Who the game is for: 13 and over

Decided 2 December 2026: **13 and over**, not made for children. Say the same
everywhere:

- The game: nothing to change. Ads are not marked child-directed.
- The privacy policy's Children section says 13 and over, not directed at children
  under 13.
- Google Play > App content > **Target audience and content**: pick only 13–15, 16–17
  and 18+, and answer that the store listing is not made to appeal to children. Play
  reviews the listing too: cute animals can lead Google to ask for it to be treated as
  appealing to children, so keep the screenshots and description about typing practice.
- App Store Connect: do not pick the Kids category. The age rating questionnaire was
  answered on 3 December 2026: everything None or No, except **Advertising: Yes** and
  **Guns or Other Weapons: Infrequent** (the SLASH power-up's icon is a cartoon sword).
  Those answers alone give 9+ (4+ without the weapons answer). On the last step the
  rating is **overridden to 13+**, to match who the game is for: 13+ in 172 countries,
  with regional equivalents (Vietnam and Korea 12+, Brazil 14+).

Should this ever change to include children, Google Play's Families policy and Apple's
Kids rules apply: ads must then be marked child-directed, one line in
`RewardedAds.StartAds` (`TagForChildDirectedTreatment = TagForChildDirectedTreatment.True`),
and the privacy policy must change to match.

Either way the game only asks for ads rated **G** (general audiences).

## 5. Store forms

- Google Play > App content: **Ads**: yes, the app contains ads. **Data safety**: add
  what AdMob collects (device or other IDs, approximate location, app interactions,
  diagnostics; shared for advertising). **Advertising ID**: yes, used for advertising.
- App Store Connect > App Privacy, entered 3 December 2026 from Google's and
  RevenueCat's own disclosure pages. Every type is **not linked to the user** (no
  account; RevenueCat uses its own random ID) and **not used for tracking** (the game
  does not show Apple's tracking prompt; adding that prompt would change this answer):

  | Data type | Purposes |
  |---|---|
  | Location: Coarse Location | Third-Party Advertising |
  | Identifiers: Device ID | Third-Party Advertising, Analytics |
  | Purchases: Purchase History | App Functionality, Analytics |
  | Usage Data: Product Interaction | Third-Party Advertising |
  | Usage Data: Advertising Data | Third-Party Advertising, Analytics |
  | Diagnostics: Crash Data | Third-Party Advertising, Analytics |
  | Diagnostics: Performance Data | Third-Party Advertising, Analytics |

  Published the same day. After any later change to the answers, **Publish** has to be
  pressed again on that page.

  **Changing with install tracking** (`docs/tracking-setup.md`): the first build with
  Meta's and TikTok's SDKs also shows Apple's tracking prompt, so the advertising data
  above becomes "used to track you". Update and publish these answers before that build
  is submitted.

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
- [ ] The consent message and the Ad Privacy button: the message is published, but
      it shows only to players in Europe, the UK and Switzerland, so it has not been
      seen in the game yet. Settings was only checked for layout with the button
      forced on.
- [ ] Closing an ad before its end gives nothing: Google's test ad has no early close
      button, so this is unchecked.

- Test ads say "Test Ad" in a corner. Never tap through real ads on your own app:
  AdMob can suspend an account for it. Development builds load test ads on their own;
  to try a release build on your phone, first add the phone as a test device (AdMob >
  Settings > Test devices). Emulators always get test ads.
- Check each of the three places: the ad opens, the music stops while it plays, closing
  it early gives nothing, watching to the end gives the reward once.
