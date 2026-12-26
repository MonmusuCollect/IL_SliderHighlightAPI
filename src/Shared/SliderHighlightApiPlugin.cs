using System;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using KKAPI;
using KKAPI.Utilities;
using Screencap;
using UnityEngine;

namespace SliderHighlightAPI
{
    [BepInPlugin(GUID, "SliderHighlightAPI", Version)]
    [BepInDependency(KoikatuAPI.GUID, "1.34")]
    [BepInDependency("com.bepis.bepinex.screenshotmanager", "19.0.2")]
#if KKS
    [BepInProcess("KoikatsuSunshine")]
#else
    [BepInProcess("Koikatu")]
    [BepInProcess("Koikatsu Party")]
#endif
    [BepInProcess("CharaStudio")]
    public class SliderHighlightApiPlugin : BaseUnityPlugin
    {
        public const string GUID = "SliderHighlightAPI";
        public const string Version = "1.0.0";

        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<Color> DefaultColor;
        internal static Material Material;

        private void Awake()
        {
            Log = Logger;
            Enabled = Config.Bind("Highlights", "Enabled", true, "Show highlights requested by other plugins.");
            DefaultColor = Config.Bind("Highlights", "Default color", Color.green, "Used when a plugin does not set its own color.");
            Enabled.SettingChanged += (s, e) => HighlightApi.RefreshAll();
            DefaultColor.SettingChanged += (s, e) => HighlightApi.RefreshAll();

            ScreenshotManager.OnPreCapture += HighlightApi.Hide;
            ScreenshotManager.OnPostCapture += HighlightApi.Unhide;
            ThumbnailHooks.Apply();
        }

        private void LateUpdate()
        {
            HighlightApi.Tick();
        }

        private void OnDestroy()
        {
            ScreenshotManager.OnPreCapture -= HighlightApi.Hide;
            ScreenshotManager.OnPostCapture -= HighlightApi.Unhide;
            ThumbnailHooks.Remove();
            HighlightApi.DisposeAll();
        }

        internal static void LoadShader()
        {
            if (Material != null) return;

            var bytes = ResourceUtils.GetEmbeddedResource("bonelyfans.unity3d", Assembly.GetExecutingAssembly());
            var bundle = AssetBundle.LoadFromMemory(bytes);
            if (bundle == null) throw new InvalidOperationException("Could not load the highlight asset bundle");
            try
            {
                var name = bundle.GetAllAssetNames().First(x => x.Contains("bonelyfans"));
                Material = new Material(bundle.LoadAsset<Shader>(name));
                Material.SetInt("_UseMaterialColor", 0);
            }
            finally
            {
                // Free the bundle at once so SliderHighlight can load its own copy
                bundle.Unload(false);
            }
        }
    }
}
