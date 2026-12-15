using System;

namespace PlanetResort.Game
{
    // Placeholder: replaced by the real in-game HUD. Signatures are the agreed contract.
    public static class HudUI
    {
        public static void Build(UIRoot root) { }
        /// <summary>Opens the build menu, optionally at a category (port, stay, food, ...).</summary>
        public static void OpenBuildMenu(string category = null) { }
        /// <summary>Opens the management screen at a tab: overview, finance, packages, ads, staff, reviews.</summary>
        public static void OpenManage(string tab = null) { }
        /// <summary>Shows a transient message, optionally with an icon and an action button (e.g. Undo).</summary>
        public static void Toast(string text, string icon = null, string actionLabel = null, Action action = null) { }
    }
}
