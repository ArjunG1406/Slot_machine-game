using UnityEngine;

namespace SlotGame.Hud
{
    /// <summary>The built-in font for UI Text, across Unity versions.</summary>
    public static class UiFont
    {
        private static Font _font;

        public static Font Get()
        {
            if (_font != null) return _font;

            try
            {
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            catch (System.Exception)
            {
                _font = null;
            }

            if (_font == null) _font = Font.CreateDynamicFontFromOSFont("Arial", 16);
            return _font;
        }
    }
}
