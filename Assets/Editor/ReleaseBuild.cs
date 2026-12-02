using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PawType.EditorTools
{
    /// <summary>
    /// Builds the signed Android App Bundle that goes to Google Play. Run by
    /// <c>tools/build-android.sh</c>, which asks for the key's password and passes it in
    /// the environment, so no password is ever written into the project:
    ///
    ///   PAW_KEYSTORE        full path of the upload keystore
    ///   PAW_KEY_ALIAS       the key's alias in it
    ///   PAW_KEYSTORE_PASS   the keystore's password
    ///   PAW_KEY_PASS        the key's password (the keystore's, if not given)
    ///   PAW_OUT             where the .aab goes
    ///
    /// The keystore is set for this build only and cleared again afterwards, so its path
    /// does not end up in ProjectSettings.
    /// </summary>
    public static class ReleaseBuild
    {
        public static void AndroidBundle()
        {
            string keystore = Env("PAW_KEYSTORE"), alias = Env("PAW_KEY_ALIAS");
            string storePass = Env("PAW_KEYSTORE_PASS"), keyPass = Env("PAW_KEY_PASS");
            string output = Env("PAW_OUT");
            if (string.IsNullOrEmpty(keyPass)) keyPass = storePass;
            if (string.IsNullOrEmpty(keystore) || string.IsNullOrEmpty(alias) ||
                string.IsNullOrEmpty(storePass) || string.IsNullOrEmpty(output))
            {
                Debug.LogError("[ReleaseBuild] PAW_KEYSTORE, PAW_KEY_ALIAS, PAW_KEYSTORE_PASS and PAW_OUT must all be set.");
                EditorApplication.Exit(2);
                return;
            }

            bool hadCustom = PlayerSettings.Android.useCustomKeystore;
            string hadStore = PlayerSettings.Android.keystoreName, hadAlias = PlayerSettings.Android.keyaliasName;
            bool hadBundle = EditorUserBuildSettings.buildAppBundle;
            int code = 1;
            try
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = keystore;
                PlayerSettings.Android.keystorePass = storePass;
                PlayerSettings.Android.keyaliasName = alias;
                PlayerSettings.Android.keyaliasPass = keyPass;
                EditorUserBuildSettings.buildAppBundle = true;

                var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                Debug.Log("[ReleaseBuild] " + PlayerSettings.productName + " " + PlayerSettings.bundleVersion +
                          " (" + PlayerSettings.Android.bundleVersionCode + "), " + scenes.Length + " scenes");
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = BuildTarget.Android,
                    options = BuildOptions.None,
                });
                Debug.Log("[ReleaseBuild] result " + report.summary.result + ", errors " + report.summary.totalErrors);
                code = report.summary.result == BuildResult.Succeeded ? 0 : 1;
            }
            catch (Exception e)
            {
                Debug.LogError("[ReleaseBuild] failed: " + e.Message);
            }
            finally
            {
                PlayerSettings.Android.keystorePass = "";
                PlayerSettings.Android.keyaliasPass = "";
                PlayerSettings.Android.keystoreName = hadStore;
                PlayerSettings.Android.keyaliasName = hadAlias;
                PlayerSettings.Android.useCustomKeystore = hadCustom;
                EditorUserBuildSettings.buildAppBundle = hadBundle;
            }
            EditorApplication.Exit(code);
        }

        static string Env(string name)
        {
            return Environment.GetEnvironmentVariable(name);
        }
    }
}
