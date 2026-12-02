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
- [ ] Each of the 12 still needs a **review screenshot** (Review Information, at the
      bottom of its page): a screenshot of the shop showing that item with its price.
      Take it once the RevenueCat keys are in, since deals show SOON until then.
- [ ] Apple reviews the first in-app purchases together with a new app version: on the
      version page, add them under In-App Purchases before submitting the app.
- [x] Users and Access > Integrations > **In-App Purchase** key: the team already has
      one, named "RevenueCat" (key ID `7YC94H7836`), first used for Bondly. Keys work for
      every app on the team, and RevenueCat keeps it, so no new key was made.
- [ ] Create a **Sandbox** tester account for trying purchases.

## 3. Google

- [x] Google Play Console: create the app with that package name. Done 2 December
      2026: "Typing Paw", a free game, English (United States).
- [ ] Set up a **payments profile** (merchant account).
- [x] Make the upload key, once (done 2 December 2026; its password is in the Mac's
      Keychain as `typingpaw-upload-key`). Keep the file and its password backed up somewhere
      safe, outside this repo:
      `keytool -genkeypair -v -keystore ~/keys/typingpaw-upload.jks -alias typingpaw -keyalg RSA -keysize 2048 -validity 10000 -dname "CN=Zal Studio"`
- [x] Build the signed **AAB** with `tools/build-android.sh` (it reads the key's
      password from the Keychain, or asks for it; close the Unity editor first). The bundle lands in
      `Builds/`. Raise Bundle Version Code before every later upload.
- [x] Upload the AAB to **Internal testing** (1.0.0, build 1, published 2 December
      2026; no testers added yet). Google allows creating products only after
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
- [ ] Settings > License testing: add your Google account as a tester.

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
- [ ] Its credentials showed "need attention" right after saving: a new service account
      can take up to about a day before Google accepts it for purchases. Press **Check
      again** on the app's page in RevenueCat until it passes. (Reading the product
      catalog already worked.)
- [x] Play Store products: all 12 imported, each typed as in the table (8 Consumable,
      4 Non-consumable).
- [x] Revenue Cat Google Key in `Shop.asset` holds the public SDK key (`goog_...`).
- [ ] Optional: Google developer notifications (Connect to Google on the Play app's
      page) so RevenueCat hears about purchases and refunds at once.
- [ ] Entitlements and offerings are not needed: the game buys by product ID and
      restores by product ID. Skip RevenueCat's "Get started" suggestions.

## 5. Try it

- iPhone: a real iPhone signed into the Sandbox account (Settings > App Store >
  Sandbox Account), or Xcode's StoreKit testing.
- Android: a real phone, or an emulator **with Google Play** (a "Google Play" system
  image), signed into a license tester account. The plain "Google APIs" emulator image
  has no billing.
- Check:
  - [ ] Each deal and coin pack shows the store's price (in local currency) and buys.
  - [ ] Cancel the payment sheet: nothing is given, nothing breaks.
  - [ ] Buy a coin pack twice.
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
- [ ] The App Store privacy details and Google Play's Data safety form should say the
      same: purchase history, processed by RevenueCat for purchases and restoring.
