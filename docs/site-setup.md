# Website: typingpaw.zalstudio.dev

The game's website is in `site/`: plain HTML and one stylesheet, with no build step
and nothing loaded from other sites.

| Page | Address | Used for |
|---|---|---|
| `site/index.html` | https://typingpaw.zalstudio.dev/ | Landing page; marketing URL |
| `site/privacy/index.html` | https://typingpaw.zalstudio.dev/privacy/ | Privacy policy URL (both stores) |
| `site/support/index.html` | https://typingpaw.zalstudio.dev/support/ | Support URL (App Store requires one) |
| `site/get/index.html` | https://typingpaw.zalstudio.dev/get | One download link for posts and bios |

Unity ignores this folder: it is outside `Assets/`.

`site/app-ads.txt` holds AdMob's line (see `docs/ads-setup.md`) and `site/robots.txt` lets
every crawler in. Without a robots.txt, Cloudflare Pages would answer that address with the
home page, as it does for any address it has no file for.

The pictures in `site/img/` are smaller copies of the game's own art (the animals and
their rooms, keyboard frames, word scrolls, power-up icons) and simulator screenshots.
They do not update on their own: when an animal or keyboard is added or its art changes,
add or replace its picture there and its card in `site/index.html`. The headings use the
game's font, `site/fonts/GoogleSans-Bold.ttf`, with its licence beside it.

## 1. Contact email (done)

Both pages give **support@zalstudio.dev**. Cloudflare dashboard > Email Service >
**Email Routing** > zalstudio.dev has a rule sending `support@zalstudio.dev` to the
studio's own inbox (a verified destination address, kept in Cloudflare only, never in
this repo). Routing needs Cloudflare's MX records, its SPF record
(`v=spf1 include:_spf.mx.cloudflare.net ~all`) and its DKIM record on zalstudio.dev:
Email Routing > Settings > DNS records lists them and adds any that are missing. A
domain can have only one SPF record. To use another address, change it in
`site/privacy/index.html` and `site/support/index.html`.

## 2. Hosting on Cloudflare Pages (done)

Pages project **typing-paw**, connected to the GitHub repo `zlade30/typing-paw`
(Cloudflare's GitHub app can see only the repos picked for it on GitHub: Settings >
Applications > Cloudflare Workers and Pages > Configure). It works with the repo private.

- Production branch `main`, framework preset None, no build command, build output
  directory `site`.
- Settings > Build > **Build watch paths**: include `site/*`, so game-only commits do
  not deploy the site again (the free plan allows 500 deploys a month).
- Live at https://typing-paw.pages.dev/ and, through **Custom domains**, at
  https://typingpaw.zalstudio.dev/ (Cloudflare added the `typingpaw` CNAME itself).

Every push to `main` that changes `site/` updates the website within a minute or two;
the project's Deployments tab shows each one.

## 3. In the stores

- App Store Connect > App Information: Privacy Policy URL `…/privacy/`.
  Version page: Support URL `…/support/`, Marketing URL `…/`.
- Google Play Console > Policy > App content > Privacy policy: `…/privacy/`.
  Store settings > Store listing contact details: website `…/`, plus the email.

## 4. Store buttons (done)

The game is live on both stores (since early December
2026). In `site/index.html`, the two buttons in "Typing on the go!" link to
https://apps.apple.com/app/typing-paw/id6841741380 and
https://play.google.com/store/apps/details?id=com.zalstudio.typingpaw. They are the stores'
official badges, unaltered, in `site/img/badges/`: Apple's "Download on the App Store"
(black, US English, from the
[App Store marketing guidelines](https://developer.apple.com/app-store/marketing/guidelines/))
and Google's "Get it on Google Play" (from [Google Play badges](https://play.google.com/intl/en_us/badges/)).
Both guidelines ask that the badges not be changed, and shown at about the same size. Both
also ask for the trademark lines, which are at the foot of the page under the copyright.

## 5. One download link: /get

https://typingpaw.zalstudio.dev/get is the link to put in social posts, bios and video
descriptions, where there is no store button. A few lines of script in `site/get/index.html`
read the phone's user agent: iPhones and iPads (including iPads that ask for the desktop
site) go straight to the App Store, Android phones to Google Play, before anything shows.
Anything else, such as a computer, sees a small page with both badges. The in-app browsers
of TikTok, Instagram and Facebook say which phone they run on, so they are sent on too.
The page is marked noindex, so search engines keep showing the home page instead.

Paid app-install ads on Meta, TikTok and Google do not need this link: they take both store
links themselves and show each person the right one. If a store link changes, change it in
`site/get/index.html` (twice: the script and the badges) as well as on the home page.

## Keep the privacy policy true

Update `site/privacy/index.html` (and its date) when the game starts using something
new: another ad network, analytics, accounts or cloud saves. (Google AdMob is already
in it: see `docs/ads-setup.md`.)
It must also match the App Store privacy details and Google Play's Data safety form.
