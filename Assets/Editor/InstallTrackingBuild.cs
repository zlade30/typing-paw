using System.IO;
using System.Xml;
using PawType;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

/// <summary>
/// Puts the install-tracking settings where Meta's and TikTok's SDKs read them
/// (see Assets/Scripts/InstallTracking.cs). The ids come from the shop catalog.
/// <list type="bullet">
/// <item>Android: Meta's app id and client token go into the manifest (through a string
/// resource, as Meta asks), with Meta's own start-up, event logging and advertising id
/// collection switched off. The game turns them on once tracking may start.</item>
/// <item>iPhone: the same in Info.plist, plus the text of Apple's "Allow tracking?" prompt
/// and TikTok's SKAdNetwork ids.</item>
/// </list>
/// TikTok's ids are passed to its SDK at run time, so it needs nothing here.
/// </summary>
public class InstallTrackingBuild : IPostGenerateGradleAndroidProject, IPostprocessBuildWithReport
{
    /// <summary>After the AdMob plugin's own Info.plist changes, so its SKAdNetwork list is already there.</summary>
    public int callbackOrder { get { return 999; } }

    /// <summary>What players read in Apple's prompt, under "Allow Typing Paw to track your activity…?".</summary>
    public const string TrackingPromptText =
        "This lets us see which ads brought you to Typing Paw, and helps show you ads that suit you better.";

    /// <summary>TikTok's SKAdNetwork ids, from TikTok's iOS setup guide.</summary>
    static readonly string[] TikTokSkAdNetworkIds = { "22mmun2rn5.skadnetwork", "238da6jt44.skadnetwork" };

    static ShopCatalog Shop { get { return ShopCatalog.Load(); } }

    static bool Has(string s) { return !string.IsNullOrEmpty(s) && s.Trim().Length > 0; }

    static bool MetaSetUp { get { var s = Shop; return s != null && Has(s.metaAppId) && Has(s.metaClientToken); } }

    // ------------------------------------------------------------------ Android

    public void OnPostGenerateGradleAndroidProject(string unityLibrary)
    {
        var shop = Shop;
        var manifestPath = Path.Combine(unityLibrary, "src/main/AndroidManifest.xml");
        var doc = new XmlDocument();
        doc.Load(manifestPath);
        const string ns = "http://schemas.android.com/apk/res/android";
        var app = doc.SelectSingleNode("/manifest/application") as XmlElement;
        if (app == null) { Debug.LogError("[PawType] Install tracking: no <application> in " + manifestPath); return; }

        if (MetaSetUp)
        {
            var values = Path.Combine(unityLibrary, "src/main/res/values");
            Directory.CreateDirectory(values);
            File.WriteAllText(Path.Combine(values, "paw_install_tracking.xml"),
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<resources>\n" +
                "    <string name=\"facebook_app_id\" translatable=\"false\">" + Escape(shop.metaAppId.Trim()) + "</string>\n" +
                "    <string name=\"facebook_client_token\" translatable=\"false\">" + Escape(shop.metaClientToken.Trim()) + "</string>\n" +
                "</resources>\n");
            MetaData(doc, app, ns, "com.facebook.sdk.ApplicationId", "@string/facebook_app_id");
            MetaData(doc, app, ns, "com.facebook.sdk.ClientToken", "@string/facebook_client_token");
        }
        // Off until the game says otherwise, set or not: without an app id Meta stays idle anyway.
        MetaData(doc, app, ns, "com.facebook.sdk.AutoInitEnabled", "false");
        MetaData(doc, app, ns, "com.facebook.sdk.AutoLogAppEventsEnabled", "false");
        MetaData(doc, app, ns, "com.facebook.sdk.AdvertiserIDCollectionEnabled", "false");
        doc.Save(manifestPath);
        Debug.Log("[PawType] Install tracking (Android): Meta " + (MetaSetUp ? "set up" : "not set up") + " in the manifest");
    }

    static void MetaData(XmlDocument doc, XmlElement app, string ns, string name, string value)
    {
        XmlElement node = null;
        foreach (XmlNode n in app.ChildNodes)
        {
            var e = n as XmlElement;
            if (e != null && e.Name == "meta-data" && e.GetAttribute("name", ns) == name) { node = e; break; }
        }
        if (node == null)
        {
            node = doc.CreateElement("meta-data");
            app.AppendChild(node);
            node.SetAttribute("name", ns, name);
        }
        node.SetAttribute("value", ns, value);
    }

    static string Escape(string s)
    {
        return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("'", "\\'").Replace("\"", "\\\"");
    }

    // ------------------------------------------------------------------ iPhone

    public void OnPostprocessBuild(BuildReport report)
    {
#if UNITY_IOS
        if (report.summary.platform != BuildTarget.iOS) return;
        var shop = Shop;
        var plistPath = Path.Combine(report.summary.outputPath, "Info.plist");
        var plist = new PlistDocument();
        plist.ReadFromFile(plistPath);
        var root = plist.root;

        bool tikTok = shop != null && Has(shop.tikTokIosAppId) && Has(shop.tikTokIosAppSecret);
        if (MetaSetUp)
        {
            root.SetString("FacebookAppID", shop.metaAppId.Trim());
            root.SetString("FacebookClientToken", shop.metaClientToken.Trim());
            root.SetString("FacebookDisplayName", PlayerSettings.productName);
        }
        root.SetBoolean("FacebookAutoLogAppEventsEnabled", false);
        root.SetBoolean("FacebookAdvertiserIDCollectionEnabled", false);

        if (MetaSetUp || tikTok)
        {
            root.SetString("NSUserTrackingUsageDescription", TrackingPromptText);
            var items = root["SKAdNetworkItems"] as PlistElementArray ?? root.CreateArray("SKAdNetworkItems");
            foreach (var id in TikTokSkAdNetworkIds)
            {
                bool found = false;
                foreach (var item in items.values)
                {
                    var d = item as PlistElementDict;
                    var v = d != null ? d["SKAdNetworkIdentifier"] as PlistElementString : null;
                    if (v != null && v.value.ToLowerInvariant() == id) { found = true; break; }
                }
                if (!found) items.AddDict().SetString("SKAdNetworkIdentifier", id);
            }
        }
        plist.WriteToFile(plistPath);
        Debug.Log("[PawType] Install tracking (iPhone): Meta " + (MetaSetUp ? "set up" : "not set up") +
                  ", TikTok " + (tikTok ? "set up" : "not set up"));
#endif
    }
}
