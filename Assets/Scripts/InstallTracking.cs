using System;
using System.Runtime.InteropServices;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace PawType
{
    /// <summary>
    /// Tells Meta (Facebook, Instagram) and TikTok when the game is installed and opened, so
    /// their app-install ads can count installs and find more players like them. Both SDKs
    /// log installs, launches and retention on their own once started: the game sends no
    /// events of its own.
    ///
    /// The ids are on the shop catalog (<see cref="ShopCatalog.metaAppId"/> and the rest);
    /// a platform whose ids are empty is left off. The SDKs are always built in, but stay
    /// quiet until <see cref="TryStart"/> turns them on:
    /// <list type="bullet">
    /// <item>only where Google's consent check (run by <see cref="RewardedAds"/>) says no
    /// consent is needed. In Europe, the UK and Switzerland they never start: Google's
    /// message asks about Google's ad partners, not about Meta or TikTok.</item>
    /// <item>on iPhone, only once the player has answered Apple's "Allow tracking?" prompt.
    /// It is asked a moment after the first game ends, or early in a later session if it
    /// never was. Either answer starts them: without permission they count installs
    /// through Apple's own private reports instead.</item>
    /// </list>
    /// Development builds start them too, with TikTok in debug mode (its events then show
    /// under Test Events in TikTok Events Manager, not in the ad reports).
    /// </summary>
    public static class InstallTracking
    {
        /// <summary>Typing Paw's App Store id: TikTok's name for the app on iPhone.</summary>
        const string AppStoreId = "6841741380";

        static bool _consentKnown, _consentAllows, _started;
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

        // ------------------------------------------------------------------ ids

        static bool Has(string s) { return !string.IsNullOrEmpty(s) && s.Trim().Length > 0; }

        static bool MetaSetUp
        {
            get { var s = ShopCatalog.Load(); return s != null && Has(s.metaAppId) && Has(s.metaClientToken); }
        }

        static string TikTokAppId
        {
            get
            {
                var s = ShopCatalog.Load();
                if (s == null) return "";
#if UNITY_IOS
                return (s.tikTokIosAppId ?? "").Trim();
#else
                return (s.tikTokAndroidAppId ?? "").Trim();
#endif
            }
        }

        static string TikTokSecret
        {
            get
            {
                var s = ShopCatalog.Load();
                if (s == null) return "";
#if UNITY_IOS
                return (s.tikTokIosAppSecret ?? "").Trim();
#else
                return (s.tikTokAndroidAppSecret ?? "").Trim();
#endif
            }
        }

        static bool TikTokSetUp { get { return Has(TikTokAppId) && Has(TikTokSecret); } }

        /// <summary>Whether there is anything to start on this platform.</summary>
        public static bool SetUp { get { return MetaSetUp || TikTokSetUp; } }

        // ------------------------------------------------------------------ start-up

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!OnPhone || !SetUp) return;
            var go = new GameObject("InstallTracking");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _runner = go.AddComponent<Runner>();
            CountSession();
        }

        /// <summary>
        /// Called by <see cref="RewardedAds"/> once Google's consent check has its answer for
        /// this session. With Google's sample ad ids there is no check, and so nothing to wait for.
        /// </summary>
        public static void ConsentKnown(bool noCheck)
        {
            if (_consentKnown) return;
            _consentKnown = true;
            _consentAllows = noCheck || ConsentInformation.ConsentStatus == ConsentStatus.NotRequired;
            if (OnPhone && SetUp && !_consentAllows)
                Debug.Log("[PawType] Install tracking stays off: consent is asked for here");
            TryStart();
        }

        static void TryStart()
        {
            if (!OnPhone || _started || !SetUp || !_consentKnown || !_consentAllows) return;
            if (AppleAskPending) return;
            _started = true;
            if (MetaSetUp) StartMeta();
            if (TikTokSetUp) StartTikTok();
        }

        // ------------------------------------------------------------------ Apple's prompt

        const string SessionsKey = "paw.trackingSessions";
        const float AfterGameDelay = 1.5f, LaterSessionDelay = 3f;
        static int _sessions;
        static float _askAt = -1f;
        static volatile bool _answered;

        static void CountSession()
        {
            _sessions = PlayerPrefs.GetInt(SessionsKey, 0) + 1;
            PlayerPrefs.SetInt(SessionsKey, _sessions);
            PlayerPrefs.Save();
            // Never asked in an earlier session (no game was finished): ask early in this one.
            if (_sessions > 1 && AppleAskPending) _askAt = Time.realtimeSinceStartup + LaterSessionDelay;
        }

        /// <summary>
        /// Whether Apple's prompt still has to be answered before tracking may start: on
        /// iPhone, while the player has not been asked. Always false on Android.
        /// </summary>
        static bool AppleAskPending
        {
            get
            {
#if UNITY_IOS && !UNITY_EDITOR
                return !_answered && PawTrackingAttStatus() == 0;   // 0: not determined
#else
                return false;
#endif
            }
        }

        /// <summary>Called by the game when a game ends: Apple's prompt comes a moment later, once.</summary>
        public static void GameEnded()
        {
            if (!OnPhone || !SetUp || _runner == null || !AppleAskPending || _askAt >= 0f) return;
            _askAt = Time.realtimeSinceStartup + AfterGameDelay;
        }

        static void AskApple()
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (!AppleAskPending) return;
            PawTrackingRequestAtt(OnAppleAnswer);
#endif
        }

        [AOT.MonoPInvokeCallback(typeof(AttAnswer))]
        static void OnAppleAnswer(int status)
        {
            // Can come on another thread: the Runner picks it up.
            _answered = true;
        }

        delegate void AttAnswer(int status);

        class Runner : MonoBehaviour
        {
            bool _seen;

            void Update()
            {
                if (_askAt >= 0f && Time.realtimeSinceStartup >= _askAt)
                {
                    _askAt = -1f;
                    AskApple();
                }
                if (_answered && !_seen)
                {
                    _seen = true;
                    TryStart();
                }
            }
        }

        // ------------------------------------------------------------------ the SDKs

#if UNITY_IOS && !UNITY_EDITOR
        // Assets/Plugins/iOS/PawInstallTracking.swift
        [DllImport("__Internal")] static extern int PawTrackingAttStatus();
        [DllImport("__Internal")] static extern void PawTrackingRequestAtt(AttAnswer done);
        [DllImport("__Internal")] static extern void PawTrackingStartMeta();
        [DllImport("__Internal")] static extern void PawTrackingStartTikTok(string secret, string appId, string tikTokAppId, int debug);
#endif

        static void StartMeta()
        {
            try
            {
#if UNITY_IOS && !UNITY_EDITOR
                PawTrackingStartMeta();
#elif UNITY_ANDROID && !UNITY_EDITOR
                // The app id and client token are in the manifest, with Meta's own start and
                // logging switched off (Assets/Editor/InstallTrackingBuild.cs). Turning them on
                // here is Meta's documented way to start after consent; it logs the install.
                OnUiThread(delegate
                {
                    using (var fb = new AndroidJavaClass("com.facebook.FacebookSdk"))
                    {
                        fb.CallStatic("setAutoInitEnabled", true);
                        fb.CallStatic("fullyInitialize");
                        fb.CallStatic("setAdvertiserIDCollectionEnabled", true);
                        fb.CallStatic("setAutoLogAppEventsEnabled", true);
                    }
                    Debug.Log("[PawType] Install tracking: Meta started");
                });
#endif
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PawType] Install tracking: Meta did not start: " + e.Message);
            }
        }

        static void StartTikTok()
        {
            string secret = TikTokSecret, ttAppId = TikTokAppId;
            bool debug = Debug.isDebugBuild;
            try
            {
#if UNITY_IOS && !UNITY_EDITOR
                PawTrackingStartTikTok(secret, AppStoreId, ttAppId, debug ? 1 : 0);
#elif UNITY_ANDROID && !UNITY_EDITOR
                string package = Application.identifier;
                OnUiThread(delegate
                {
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    using (var context = activity.Call<AndroidJavaObject>("getApplicationContext"))
                    using (var config = new AndroidJavaObject("com.tiktok.TikTokBusinessSdk$TTConfig", context, secret))
                    using (var sdk = new AndroidJavaClass("com.tiktok.TikTokBusinessSdk"))
                    {
                        config.Call<AndroidJavaObject>("setAppId", package).Dispose();
                        config.Call<AndroidJavaObject>("setTTAppId", ttAppId).Dispose();
                        if (debug)
                        {
                            config.Call<AndroidJavaObject>("openDebugMode").Dispose();
                            using (var levels = new AndroidJavaClass("com.tiktok.TikTokBusinessSdk$LogLevel"))
                            using (var level = levels.GetStatic<AndroidJavaObject>("DEBUG"))
                                config.Call<AndroidJavaObject>("setLogLevel", level).Dispose();
                        }
                        sdk.CallStatic("initializeSdk", config);
                    }
                    Debug.Log("[PawType] Install tracking: TikTok started" + (debug ? " (debug mode)" : ""));
                });
#endif
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PawType] Install tracking: TikTok did not start: " + e.Message);
            }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static void OnUiThread(Action what)
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                activity.Call("runOnUiThread", new AndroidJavaRunnable(delegate
                {
                    try { what(); }
                    catch (Exception e) { Debug.LogWarning("[PawType] Install tracking: " + e.Message); }
                }));
            }
        }
#endif
    }
}
