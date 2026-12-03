# App Review notes

Apple's first review (4 December 2026) came back with Guideline 2.1, Information
Needed: a screen recording on a physical device plus five answers, all in the **Notes**
field of App Review Information. The text between the lines below is what goes in that
field (under Apple's 4,000-character limit). Keep it current for later versions.

---

SCREEN RECORDING
The recording is attached to this App Review Information section. It was made on an iPhone running the latest iOS with the submitted build, starting from launching the app.

1. PURPOSE AND AUDIENCE
Typing Paw is a typing game. Words fall from the top of the screen and the player types each one on the in-game keyboard before it lands. Clearing words in a row builds a combo; missed words pile up, and the run ends when the pile reaches the Limit. It helps players build typing speed and accuracy in short, relaxed sessions. It is made for players aged 13 and over and is not directed at children.

2. HOW TO USE IT
No account, login or sample files are needed. Open the app and tap Play.
- Type the falling words on the on-screen keyboard. Fill the Goal bar to reach the next level.
- Clear a coloured word to earn a power-up, then type its name (FREEZE, FLAME, SLASH, SLOW) to use it.
- Home > Shop: spend coins earned in play on animal friends and keyboards. The Deals tab has the optional in-app purchases, with the coin packs on its last page.
- Home > Themes: choose the animal friend and keyboard to play with.
- The + next to the coin count opens Get Coins: coin packs (in-app purchases) and an optional rewarded ad.
- Settings (gear): sound, music, Restore Purchases, and Ad Privacy where the player's region needs it.
In-app purchases: 4 non-consumables (Double Coins, Unlimited Saves, All Keyboards, Everything), which come back with Restore Purchases, and 8 consumables (Starter Pack, Friends Pack, Power-up Crate, 5 Save Points and four coin packs). Every purchase gives exactly what its card shows; nothing is random.
Ads are rewarded only: an ad plays only when the player taps to watch one, for coins, to continue a run once, or to double a run's coins. There are no banner or interstitial ads, and the game never requires watching an ad.

3. EXTERNAL SERVICES
- Apple In-App Purchase (StoreKit), through the RevenueCat SDK, which validates purchases and restores them. RevenueCat receives an anonymous ID it creates, not a name or email.
- Google AdMob (Google Mobile Ads SDK) for the optional rewarded ads, and Google's User Messaging Platform for the consent message where the law requires one. The app does not show the App Tracking Transparency prompt and does not track users.
- The Unity engine.
There is no login or authentication service, no AI service and no external data provider. Progress is stored only on the device.

4. REGIONAL DIFFERENCES
The app works the same in every region. The only differences:
- In the EEA, the UK and Switzerland, Google's consent message appears before any ad loads, and Settings shows the Ad Privacy button.
- Prices are shown in the local currency set by the App Store.
- Whether an ad is available at a given moment depends on AdMob. If none is available, the ad button is unavailable and the rest of the game is unchanged.
The app is in English only.

5. REGULATED INDUSTRY OR THIRD-PARTY MATERIAL
Not applicable. The app is not in a regulated industry and contains no protected third-party material such as licensed characters, brands, music or video.

---

## The recording

Apple wants it on a physical iPhone running the latest iOS, starting with launching the
app. Record with the build that is in review (install it from TestFlight), using the
iPhone's own screen recording (Control Center > Screen Recording). In TestFlight,
purchases go through Apple's sandbox and charge nothing.

Shot list, about two to three minutes:

1. Start recording on the Home Screen, then tap the Typing Paw icon. Let the splash and
   the home screen (and the daily coins banner, if it shows) play out.
2. Tap Play. Type several words, let one or two land, and play until a power-up word
   comes; clear it and type the power-up's name to use it.
3. Let the pile reach the Limit to show the "Keep going?" card, then the game over card.
   Don't tap the ad buttons (see below).
4. Back on the home screen, open Shop: show the friends and keyboards shelves, buy
   something with coins.
5. Open Shop > Deals and buy one cheap item, such as Power-up Crate. Show the sandbox
   payment sheet, then the items arriving.
6. Open Themes and pick a different friend or keyboard.
7. Tap + by the coins to show Get Coins, then close it.
8. Open Settings and tap Restore Purchases.
9. Stop recording.

**Don't watch or tap a real ad in the recording.** The TestFlight copy is a release
build and loads real AdMob ads, and AdMob can suspend an account for activity on its
own ads. The notes describe the ads instead.

Attach the video in the **Attachment** field under App Review Information. If Apple
refuses the file, put a private link to it (for example an unlisted video) at the top
of the notes instead.
