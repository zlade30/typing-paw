using System;
using UnityEngine;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// Rewarded ads: the player watches one and is told whether they earned its reward.
    ///
    /// No ad network is wired in yet, so this plays a stand-in instead: a "test ad" panel
    /// that counts down a few seconds and then pays out. It only does so in the Editor and
    /// development builds; a release build has no ads until a network is added here, and
    /// <see cref="Available"/> says so. Wire the network into <see cref="Show"/> and the
    /// rest of the game needs no change.
    /// </summary>
    public static class RewardedAds
    {
        /// <summary>Whether an ad's reward can be had now: always once ads are removed.</summary>
        public static bool Available
        {
            get { return Progress.AdsRemoved || Application.isEditor || Debug.isDebugBuild; }
        }

        /// <summary>
        /// Shows an ad over <paramref name="canvas"/>; <paramref name="done"/> hears true if
        /// it was watched to the end and the reward is earned.
        /// </summary>
        public static void Show(RectTransform canvas, Action<bool> done)
        {
            // Ads removed: the reward, with no ad to watch.
            if (Progress.AdsRemoved)
            {
                if (done != null) done(true);
                return;
            }
            if (!Available || canvas == null)
            {
                if (done != null) done(false);
                return;
            }
            TestAd.Open(canvas, done);
        }

        /// <summary>The stand-in ad: a dark panel counting down, blocking taps beneath.</summary>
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
                _label.text = "Test ad\n<size=60%>An ad plays here once ads are set up.\nReward in " +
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
