# Website: typingpaw.zalstudio.dev

The game's website is in `site/`: plain HTML and one stylesheet, with no build step
and nothing loaded from other sites.

| Page | Address | Used for |
|---|---|---|
| `site/index.html` | https://typingpaw.zalstudio.dev/ | Landing page; marketing URL |
| `site/privacy/index.html` | https://typingpaw.zalstudio.dev/privacy/ | Privacy policy URL (both stores) |
| `site/support/index.html` | https://typingpaw.zalstudio.dev/support/ | Support URL (App Store requires one) |

Unity ignores this folder: it is outside `Assets/`.

## 1. Contact email

Both pages give **support@zalstudio.dev**. Make it reach your inbox: Cloudflare
dashboard > zalstudio.dev > Email > **Email Routing**, which is free, then add
`support@zalstudio.dev` and forward it to your own address. To use another address,
change it in `site/privacy/index.html` and `site/support/index.html`.

## 2. Host it on Cloudflare (free)

This works with the GitHub repo private.

1. Cloudflare dashboard > **Workers & Pages** > Create > Pages > **Connect to Git**, and
   pick the `typing-paw` repo. Allow Cloudflare's GitHub app access to that repo only.
2. Build settings:
   - Production branch: `main`
   - Framework preset: None
   - Build command: *(leave empty)*
   - Build output directory: `site`
3. Settings > Build > **Build watch paths**: include `site/*`. Without it every game
   commit deploys the site again (the free plan allows 500 deploys a month).
4. Deploy. It goes live at `<project>.pages.dev`.
5. The project's **Custom domains** > Set up a domain > `typingpaw.zalstudio.dev`. If
   zalstudio.dev's DNS is on Cloudflare, it adds the record itself. If not, add a
   `CNAME` for `typingpaw` pointing to `<project>.pages.dev` where the DNS lives.

After that, every push to `main` that changes `site/` updates the website.

## 3. In the stores

- App Store Connect > App Information: Privacy Policy URL `…/privacy/`.
  Version page: Support URL `…/support/`, Marketing URL `…/`.
- Google Play Console > Policy > App content > Privacy policy: `…/privacy/`.
  Store settings > Store listing contact details: website `…/`, plus the email.

## 4. When the game is live

In `site/index.html`, the two store buttons are marked "Coming soon". Put each store's
link in its `href`, remove `aria-disabled="true"`, and swap in the official badges
([Apple](https://developer.apple.com/app-store/marketing/guidelines/),
[Google](https://play.google.com/intl/en_us/badges/)).

## Keep the privacy policy true

Update `site/privacy/index.html` (and its date) when the game starts using something
new: an ad network (needed before ads go live), analytics, accounts or cloud saves.
It must also match the App Store privacy details and Google Play's Data safety form.
