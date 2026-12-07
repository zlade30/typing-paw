using System;
using System.Collections.Generic;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// Rewarded ads: the player chooses to watch one and is told whether they earned its
    /// reward. On a phone they come from AdMob (the Google Mobile Ads plugin); the ad unit
    /// ids are on the shop catalog (<see cref="ShopCatalog.adMobAndroidRewardedId"/>,
    /// <see cref="ShopCatalog.adMobIosRewardedId"/>) and the two app ids in
    /// Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset. In the Editor a
    /// stand-in plays instead: a "test ad" panel that counts down and pays out.
    ///
    /// One ad is kept loaded ahead of time, so <see cref="Available"/> is true only when
    /// one can be shown at once; <see cref="Changed"/> says when that changes. Where the
    /// law asks for it (Europe, the UK, Switzerland), Google's consent message is shown
    /// before any ad is requested.
    /// </summary>
    public static class RewardedAds
    {
        /// <summary>Google's sample publisher, whose ids always return test ads.</summary>
        const string SamplePublisher = "ca-app-pub-3940256099942544";

        /// <summary>Raised when an ad becomes ready, is used up, or the privacy choices change.</summary>
        public static event Action Changed;

        static RewardedAd _ad;
        static bool _started, _loading, _showing;
        static float _loadedAt, _retryAt = -1f;
        static int _fails;
        static Runner _runner;

        static bool OnPhone
        {
            get
            {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
                return true;
#else
                return false;
#endif
            }
        }

        /// <summary>
        /// The ad unit ads are loaded from. A development build always loads Google's test
        /// ads, so trying the game on our own phones never touches real ads (AdMob can
        /// suspend an account for that). Release builds load from <see cref="UnitId"/>.
        /// </summary>
        static string LoadId
        {
            get
            {
                if (!Debug.isDebugBuild) return UnitId;
#if UNITY_IOS
                return SamplePublisher + "/1712485313";
#else
                return SamplePublisher + "/5224354917";
#endif
            }
        }

        /// <summary>This platform's rewarded ad unit id; empty when ads are not set up.</summary>
        static string UnitId
        {
            get
            {
                var shop = ShopCatalog.Load();
                if (shop == null) return "";
#if UNITY_IOS
                return shop.adMobIosRewardedId ?? "";
#elif UNITY_ANDROID
                return shop.adMobAndroidRewardedId ?? "";
#else
                return "";
#endif
            }
        }

        /// <summary>Whether an ad can be shown now.</summary>
        public static bool Available
        {
            get
            {
                if (Application.isEditor) return true;
                return OnPhone && !_showing && _ad != null && _ad.CanShowAd();
            }
        }

        /// <summary>Whether none can be shown yet but one is on its way.</summary>
        public static bool Loading
        {
            get { return OnPhone && !Available && (_loading || _showing || (_started && !_ready)); }
        }

        /// <summary>
        /// Whether the player has privacy choices about ads to get back to (Google's
        /// message says so, in Europe): Settings then shows a button for them.
        /// </summary>
        public static bool PrivacyChoicesNeeded
        {
            get
            {
                if (!OnPhone || !_asked) return false;
                return ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
            }
        }

        /// <summary>Opens Google's privacy choices again.</summary>
        public static void ShowPrivacyChoices()
        {
            if (!PrivacyChoicesNeeded) return;
            ConsentForm.ShowPrivacyOptionsForm(delegate (FormError error)
            {
                if (error != null) Debug.LogWarning("[PawType] Ad privacy choices: " + error.Message);
            });
        }

        // ------------------------------------------------------------------ start-up

        static bool _asked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!OnPhone || string.IsNullOrEmpty(UnitId)) return;
            var go = new GameObject("RewardedAds");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _runner = go.AddComponent<Runner>();

            // Google's sample ids belong to no account, so there is no consent message to
            // fetch for them: test ads start straight away.
            if (UnitId.StartsWith(SamplePublisher)) { StartAds(); InstallTracking.ConsentKnown(true); return; }

            // Consent first, where it is needed. Asked at every launch, as Google says to:
            // the answer can run out, and the rules differ by where the player is.
            ConsentInformation.Update(new ConsentRequestParameters(), delegate (FormError error)
            {
                OnMain(delegate
                {
                    _asked = true;
                    if (error != null)
                    {
                        Debug.LogWarning("[PawType] Ad consent: " + error.Message);
                        if (ConsentInformation.CanRequestAds()) StartAds();
                        InstallTracking.ConsentKnown(false);
                        return;
                    }
                    ConsentForm.LoadAndShowConsentFormIfRequired(delegate (FormError formError)
                    {
                        OnMain(delegate
                        {
                            if (formError != null) Debug.LogWarning("[PawType] Ad consent form: " + formError.Message);
                            if (ConsentInformation.CanRequestAds()) StartAds();
                            InstallTracking.ConsentKnown(false);
                            Raise();
                        });
                    });
                });
            });
            // An answer given in an earlier session still stands.
            if (ConsentInformation.CanRequestAds()) StartAds();
        }

        static void StartAds()
        {
            if (_started) return;
            _started = true;
            // Only ads rated for general audiences (G), whoever is playing.
            MobileAds.SetRequestConfiguration(new RequestConfiguration
            {
                MaxAdContentRating = MaxAdContentRating.G
            });
            // On iPhone the game (and its music) pauses while an ad is up, as Android does.
            MobileAds.SetiOSAppPauseOnBackground(true);
            MobileAds.Initialize(delegate (InitializationStatus status) { OnMain(Ready); });
            // Should Google never say it is ready, ask for an ad anyway after a while.
            _readyBy = Time.realtimeSinceStartup + ReadyWait;
        }

        const float ReadyWait = 10f;
        static bool _ready;
        static float _readyBy = -1f;

        static void Ready()
        {
            if (_ready) return;
            _ready = true;
            Debug.Log("[PawType] Ads ready" + (LoadId != UnitId ? " (test ads: development build)" : ""));
            Load();
        }

        // The plugin's answers can come on another thread: they are queued here and run
        // by the Runner on Unity's own.
        static readonly List<Action> Queue = new List<Action>();

        static void OnMain(Action what)
        {
            lock (Queue) Queue.Add(what);
        }

        // ------------------------------------------------------------------ loading

        static void Load()
        {
            if (!_ready || _loading || _ad != null) return;
            _loading = true;
            _retryAt = -1f;
            RewardedAd.Load(LoadId, new AdRequest(), delegate (RewardedAd ad, LoadAdError error)
            {
                OnMain(delegate { Loaded(ad, error); });
            });
        }

        static void Loaded(RewardedAd ad, LoadAdError error)
        {
            _loading = false;
            if (error != null || ad == null)
            {
                // No ad just now (no fill, no network): try again later, and less often
                // each time, never in a tight loop.
                _fails++;
                _retryAt = Time.realtimeSinceStartup + Mathf.Min(300f, 20f * _fails);
                Debug.LogWarning("[PawType] No rewarded ad: " + (error != null ? error.GetMessage() : "none"));
                Raise();
                return;
            }
            Debug.Log("[PawType] Rewarded ad loaded");
            _fails = 0;
            _ad = ad;
            _loadedAt = Time.realtimeSinceStartup;
            Raise();
        }

        static void Drop()
        {
            if (_ad != null) _ad.Destroy();
            _ad = null;
        }

        /// <summary>Keeps one ad ready: retries after a failure, and swaps a stale one (they last an hour).</summary>
        class Runner : MonoBehaviour
        {
            const float Stale = 50f * 60f;
            Action _later;
            float _laterAt;

            public void After(float seconds, Action what)
            {
                _later = what;
                _laterAt = Time.realtimeSinceStartup + seconds;
            }

            readonly List<Action> _run = new List<Action>();

            void Update()
            {
                lock (Queue)
                {
                    _run.AddRange(Queue);
                    Queue.Clear();
                }
                for (int i = 0; i < _run.Count; i++) _run[i]();
                _run.Clear();

                float now = Time.realtimeSinceStartup;
                if (!_ready && _readyBy >= 0f && now >= _readyBy) Ready();
                if (_later != null && now >= _laterAt)
                {
                    var l = _later;
                    _later = null;
                    l();
                }
                if (_showing) return;
                if (_ad != null && now - _loadedAt > Stale) { Drop(); Load(); Raise(); }
                else if (_ad == null && !_loading && _retryAt >= 0f && now >= _retryAt) Load();
            }
        }

        static void Raise()
        {
            var h = Changed;
            if (h != null) h();
        }

        // ------------------------------------------------------------------ showing

        /// <summary>
        /// Shows an ad; <paramref name="done"/> hears true if it was watched to the end and
        /// the reward is earned. In the Editor the stand-in is drawn over
        /// <paramref name="canvas"/>.
        /// </summary>
        public static void Show(RectTransform canvas, Action<bool> done)
        {
            if (Application.isEditor)
            {
                if (canvas == null) { if (done != null) done(false); return; }
                TestAd.Open(canvas, done);
                return;
            }
            if (!Available)
            {
                if (done != null) done(false);
                return;
            }

            var ad = _ad;
            _ad = null;
            _showing = true;
            bool earned = false, over = false;
            Action finish = delegate
            {
                if (over) return;
                over = true;
                // The reward can be told a moment after the ad closes: give it that moment.
                Action end = delegate
                {
                    _showing = false;
                    ad.Destroy();
                    Load();
                    Raise();
                    if (done != null) done(earned);
                };
                if (_runner != null) _runner.After(0.3f, end); else end();
            };
            ad.OnAdFullScreenContentClosed += delegate { OnMain(finish); };
            ad.OnAdFullScreenContentFailed += delegate (AdError error)
            {
                Debug.LogWarning("[PawType] Rewarded ad could not show: " + error.GetMessage());
                OnMain(finish);
            };
            Raise();
            ad.Show(delegate (Reward reward) { earned = true; });
        }

        /// <summary>The Editor's stand-in ad: a dark panel counting down, blocking taps beneath.</summary>
        class TestAd : MonoBehaviour
        {
            const float Seconds = 3f;
            float _left = Seconds;
            TMPro.TMP_Text _label;
            Action<bool> _done;

            public static void Open(RectTransform canvas, Action<bool> done)
            {
                var panel = UiFactory.Panel(canvas, "TestAd", new Color(0.08f, 0.06f, 0.1f, 0.92f), UiFactory.SolidRect());
                panel.raycastTarget = true;
                var rt = panel.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                rt.SetAsLastSibling();
                var ad = panel.gameObject.AddComponent<TestAd>();
                ad._done = done;
                ad._label = UiFactory.Label(rt, "Label", "", 40f, Color.white);
                ad._label.alignment = TMPro.TextAlignmentOptions.Center;
                var l = ad._label.rectTransform;
                l.anchorMin = Vector2.zero;
                l.anchorMax = Vector2.one;
                l.offsetMin = l.offsetMax = Vector2.zero;
                ad.Show();
            }

            void Show()
            {
                _label.text = "Test ad\n<size=60%>A real ad plays here on a phone.\nReward in " +
                              Mathf.CeilToInt(Mathf.Max(0f, _left)) + "...</size>";
            }

            void Update()
            {
                _left -= Time.unscaledDeltaTime;
                if (_left > 0f) { Show(); return; }
                var done = _done;
                _done = null;
                Destroy(gameObject);
                if (done != null) done(true);
            }
        }
    }
}
