# In-app purchases setup (RevenueCat)

The game buys through [RevenueCat](https://www.revenuecat.com) (Unity SDK
`com.revenuecat.purchases-unity` 10.0.4, from OpenUPM). The code is done:
`Assets/Scripts/Purchases.cs` buys, restores and gives back kept purchases on a new
phone. What is left is setting up the stores and RevenueCat, then pasting two keys.

Until the keys are pasted, real-money deals and coin packs show **SOON**, as before.

Do the steps in order.

## 0. Before anything

- [x] App ID (bundle ID / package name): **`com.zalstudio.typingpaw`**, on both iPhone
      and Android. Set in Unity (Player Settings); it can never change after release.
- [x] App name under the icon: **Typing Paw**. Company: Zal Studio.

## 1. The products

The same 12 product IDs go into App Store Connect, Google Play and RevenueCat. They
come from `Assets/Resources/Shop.asset` (each deal's and coin pack's `productId`).

| Product ID | Name | Price | Type |
|---|---|---|---|
| `pawtype.doublecoins` | Double Coins | $4.99 | Non-consumable |
| `pawtype.unlimitedsaves` | Unlimited Saves | $7.99 | Non-consumable |
| `pawtype.keyboards` | All Keyboards | $9.99 | Non-consumable |
| `pawtype.everything` | Everything | $29.99 | Non-consumable |
| `pawtype.starter` | Starter Pack | $2.99 | Consumable (the game sells it once) |
| `pawtype.rarefriends` | Friends Pack | $9.99 | Consumable |
| `pawtype.powerupcrate` | Power-up Crate | $0.99 | Consumable |
| `pawtype.savepoints5` | Save Points | $1.99 | Consumable |
| `pawtype.coins500` | Handful (500 coins) | $0.99 | Consumable |
| `pawtype.coins1800` | Pouch (1,800 coins) | $2.99 | Consumable |
| `pawtype.coins3500` | Chest (3,500 coins) | $4.99 | Consumable |
| `pawtype.coins8000` | Treasure (8,000 coins) | $9.99 | Consumable |

Non-consumables come back with **Restore Purchases** (Settings) and on their own on a
new phone. Consumables are used up and do not come back.

## 2. Apple

- [x] Apple Developer Program membership.
- [x] Register the app ID (Certificates, Identifiers & Profiles). In-App Purchase is on
      by default. Done 2 December 2026.
- [x] App Store Connect: create the app with that bundle ID. Done 2 December 2026:
      "Typing Paw", English (U.S.), SKU `typingpaw`, Apple ID `6841741380`.
- [x] Agreements, Tax and Banking: the **Paid Apps** agreement, bank account and tax
      forms are all Active.
- [x] Create the 12 in-app purchases from the table. Done 2 December 2026: type,
      product ID, price (base United States, USD), availability in all countries, and an
      English (U.S.) display name and description. All are at **Prepare for
      Submission**. On each product page, the **Save** button at the top must be pressed
      after changing availability, or the change is lost.

      | Product ID | Apple ID | Display name |
      |---|---|---|
      | `pawtype.doublecoins` | 6841753830 | Double Coins |
      | `pawtype.unlimitedsaves` | 6841754483 | Unlimited Saves |
      | `pawtype.keyboards` | 6841755590 | All Keyboards |
      | `pawtype.everything` | 6841756058 | Everything |
      | `pawtype.starter` | 6841756369 | Starter Pack |
      | `pawtype.rarefriends` | 6841756717 | Friends Pack |
      | `pawtype.powerupcrate` | 6841756532 | Power-up Crate |
      | `pawtype.savepoints5` | 6841757009 | 5 Save Points |
      | `pawtype.coins500` | 6841757160 | Handful of Coins |
      | `pawtype.coins1800` | 6841757614 | Pouch of Coins |
      | `pawtype.coins3500` | 6841757745 | Chest of Coins |
      | `pawtype.coins8000` | 6841757789 | Treasure of Coins |
- [x] Each of the 12 has its **review screenshot** (Review Information, at the bottom
      of its page), uploaded 2 December 2026: the shop showing that item with its price.
      They were made (1206 x 2622, one file per product ID) in `Builds/review-screenshots/`,
      which git ignores: Deals page 1 has Starter Pack, Double Coins and Unlimited Saves;
      page 2 Friends Pack, All Keyboards, Power-up Crate and Save Points; page 3
      Everything; the Get Coins window the four coin packs. They stay "Prepare for
      Submission" until they go to review with the first app version.
- [ ] Apple reviews the first in-app purchases together with a new app version: on the
      version page, add them under In-App Purchases before submitting the app.
- [x] Users and Access > Integrations > **In-App Purchase** key: the team already has
      one, named "RevenueCat" (key ID `7YC94H7836`), first used for Bondly. Keys work for
      every app on the team, and RevenueCat keeps it, so no new key was made.
- [x] **Sandbox** tester: the team's existing Sandbox account "bondlytest01" (Users and
      Access > Sandbox; Philippines, so prices show in pesos) works for every app on the
      team. No new one.

## 3. Google

- [x] Google Play Console: create the app with that package name. Done 2 December
      2026: "Typing Paw", a free game, English (United States).
- [x] **Payments profile** (merchant account): already on the developer account (Play
      allowed the 12 paid products). Play also offers the 15% service fee: Manage account
      > Payments profile > Enroll (account group plus terms, done by the account owner).
- [x] Make the upload key, once (done 2 December 2026; its password is in the Mac's
      Keychain as `typingpaw-upload-key`). Keep the file and its password backed up somewhere
      safe, outside this repo:
      `keytool -genkeypair -v -keystore ~/keys/typingpaw-upload.jks -alias typingpaw -keyalg RSA -keysize 2048 -validity 10000 -dname "CN=Zal Studio"`
- [x] Build the signed **AAB** with `tools/build-android.sh` (it reads the key's
      password from the Keychain, or asks for it; close the Unity editor first). The bundle lands in
      `Builds/`. Raise Bundle Version Code before every later upload.
- [x] Upload the AAB to **Internal testing** (1.0.0, build 1, published 2 December
      2026). Google allows creating products only after
      a build with billing has been uploaded.
- [x] Monetize with Play > Products > **One-time products**: all 12 created and Active
      on 2 December 2026, each with one purchase option `buy` (Backwards compatible),
      priced in USD and converted by Google for 174 countries. Names in the store:
      Double Coins, Unlimited Saves, All Keyboards, Everything, Starter Pack, Friends
      Pack, Power-up Crate, 5 Save Points, and Handful / Pouch / Chest / Treasure of
      Coins.
- [x] A Google Cloud **service account** with access to the app in Play Console. Done
      2 December 2026: Google Cloud project **Typing Paw** (`typing-paw`) with the Google
      Play Android Developer API and Google Play Developer Reporting API on; service
      account `revenuecat@typing-paw.iam.gserviceaccount.com` with roles Pub/Sub Editor and
      Monitoring Viewer; invited in Play Console to Typing Paw only (view app information,
      view financial data, manage orders and subscriptions). Its JSON key file is with you
      and in RevenueCat; keep it out of this repo.
- [x] License testing: the developer account's own Google account is in the "License
      testers (auto-generated)" list, so its purchases are free test purchases.
- [x] Internal testing > Testers: the same list is ticked, so the track is Active. Join
      and install from https://play.google.com/apps/internaltest/4701168048969010052
      while signed in with that account.
- [x] Internal testing release 2 (1.0.0), with the RevenueCat keys, published 2 December
      2026. (Build 1 was made before the keys, so its deals showed SOON.) Upload a bundle
      in a release and press **Save as draft** right away: an unsaved draft is thrown
      away together with its upload.

## 4. RevenueCat

- [x] Create a project: **Typing Paw** (project ID `38f9c625`).
- [x] Add the **App Store** app. Done 2 December 2026: "Typing Paw (App Store)"
      (`app6f8c37e11c`), bundle ID `com.zalstudio.typingpaw`, reusing the two Apple keys
      RevenueCat already held for Bondly: In-App Purchase key `7YC94H7836` and App Store
      Connect API key `89BBJMU2BJ`. Both show Valid credentials.
- [x] App Store products: all 12 imported. They show "Missing Metadata" until each has
      its review screenshot in App Store Connect.
- [x] In Unity, `Assets/Resources/Shop.asset` > **Stores (RevenueCat)** > Revenue Cat
      Apple Key holds the public SDK key (`appl_...`). It is made to ship inside the app.
- [x] Add the **Play Store** app. Done 2 December 2026: "Typing Paw (Play Store)"
      (`app42dc30a3ee`), package `com.zalstudio.typingpaw`, with the service account JSON.
- [x] Its credentials show **Valid credentials** (they showed "need attention" for the
      first few hours, as a new service account does).
- [x] Play Store products: all 12 imported, each typed as in the table (8 Consumable,
      4 Non-consumable).
- [x] Revenue Cat Google Key in `Shop.asset` holds the public SDK key (`goog_...`).
- [ ] Optional: Google developer notifications (Connect to Google on the Play app's
      page) so RevenueCat hears about purchases and refunds at once.
- [ ] Entitlements and offerings are not needed: the game buys by product ID and
      restores by product ID. Skip RevenueCat's "Get started" suggestions.

## 5. Try it

- iPhone: build from Unity, open `Unity-iPhone.xcworkspace`, run on a real iPhone. On
  the phone, turn on Developer Mode, then Settings > Developer > Sandbox Apple Account
  (Settings > App Store on older iOS) and sign in with the Sandbox tester. Don't sign
  the Sandbox account into the normal App Store or iCloud. App Store Connect may hold the
  products back while they show "Missing Metadata", so upload the review screenshots
  first.
- Android: install from the Internal testing link above on a phone signed in with the
  license tester account (or an emulator **with Google Play**, like the PawPlay AVD; the
  plain "Google APIs" image has no billing). A brand-new app can take about half an hour
  after the first release before Play shows it to testers ("Item not found" until then). The payment sheet says it is a test card and charges nothing.
  RevenueCat must show the Play credentials as valid first.
- Check:
  - [x] Each deal and coin pack shows the store's price (in local currency) and buys.
        Android, 2 December 2026 (PawPlay emulator, test card, prices in pesos): bought
        and given correctly: Starter Pack (+1,000 coins, picked an animal and a keyboard,
        then gone from Deals), Double Coins (a run of 444 points paid +10 coins, twice
        the usual 5 at 84 points a coin), Unlimited Saves (Save Points show ∞), Friends
        Pack (5 animal picks), All Keyboards, Power-up Crate (+5 of each), Everything (all
        animals), and the Pony coin deal. Not tested: 5 Save Points, because the Deals
        page hides it once Unlimited Saves is owned. iPhone, 2 December 2026 (a real
        iPhone 15 Pro, Sandbox tester "Paw Tester", prices in pesos): 5 Save Points
        (0 → 5), Starter Pack and Double Coins bought and given with Claude watching;
        the rest tested by the developer, who reports all working.
  - [ ] Cancel the payment sheet: nothing is given, nothing breaks. iPhone: seen on
        2 December 2026 (a cancelled password prompt gave nothing and the shop carried
        on). Android: not tried.
  - [ ] Buy a coin pack twice. Android: done 2 December 2026 on the PawPlay emulator
        (Google Play image) with the test card, 500 coins each time (50 → 550 → 1,050).
        iPhone: not confirmed separately.
  - [ ] Delete the app, install again: Double Coins, Unlimited Saves, All Keyboards and
        Everything come back on their own, and with Settings > Restore Purchases.

## 6. Building

- iOS: Unity now makes `Unity-iPhone.xcworkspace`. Open **the workspace**, not the
  `.xcodeproj`. RevenueCat comes in as a Swift package (fetched from GitHub on the
  first build).
- Android: target API level must be 35 or higher (it is set to the newest installed).
  If you turn on Minify, add `-keep class com.revenuecat.** { *; }` to
  `Assets/Plugins/Android/proguard-user.txt`.

## 7. Privacy

- [x] The privacy policy mentions purchases and RevenueCat:
      `site/privacy/index.html`, at https://typingpaw.zalstudio.dev/privacy/ once
      hosted (see `docs/site-setup.md`).
- [x] The App Store privacy details list Purchase History (App Functionality and
      Analytics, not linked to the user, not used for tracking), entered 3 December 2026;
      the full table is in `docs/ads-setup.md`, section 5.
- [ ] Google Play's Data safety form should say the same: purchase history, processed
      by RevenueCat for purchases and restoring.
