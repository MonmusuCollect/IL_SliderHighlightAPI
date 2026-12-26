using System.Linq;
using HarmonyLib;

namespace SliderHighlightAPI
{
    /// <summary>Hides highlights while the game renders thumbnails itself.</summary>
    internal static class ThumbnailHooks
    {
        private static Harmony _harmony;

        public static void Apply()
        {
            _harmony = new Harmony(SliderHighlightApiPlugin.GUID);
            // Looked up by name, as each only exists in Studio or in the main game
            Patch("Studio.Studio", "SaveScene");
            Patch("ChaCustom.CustomCapture", "CapCharaCard");
            Patch("ChaCustom.CustomCapture", "CapCoordinateCard");
        }

        public static void Remove()
        {
            if (_harmony != null) _harmony.UnpatchSelf();
        }

        private static void Patch(string typeName, string methodName)
        {
            var type = AccessTools.TypeByName(typeName);
            var methods = type == null ? null : AccessTools.GetDeclaredMethods(type).Where(x => x.Name == methodName).ToList();
            if (methods == null || methods.Count == 0)
            {
                SliderHighlightApiPlugin.Log.LogDebug("Thumbnail hook not found: " + typeName + "." + methodName);
                return;
            }

            foreach (var method in methods)
            {
                _harmony.Patch(method,
                    prefix: new HarmonyMethod(typeof(ThumbnailHooks), "Before"),
                    finalizer: new HarmonyMethod(typeof(ThumbnailHooks), "After"));
                SliderHighlightApiPlugin.Log.LogDebug("Thumbnail hook added: " + typeName + "." + methodName);
            }
        }

        private static void Before()
        {
            HighlightApi.Hide();
        }

        private static void After()
        {
            HighlightApi.Unhide();
        }
    }
}
