using System;

namespace PlanetResort.Game
{
    /// <summary>
    /// Front door of the in-game HUD (the implementation lives in UI/Hud). The rest of the game and the
    /// shell only ever talk to these four calls.
    /// </summary>
    public static class HudUI
    {
        /// <summary>Creates the HUD under the given UI root. Called once by UIRoot.</summary>
        public static void Build(UIRoot root)
        {
            if (root == null || Hud.I != null) return;
            Hud.Create(root);
        }

        /// <summary>Opens the build menu, optionally at a category (port, stay, food, ...).</summary>
        public static void OpenBuildMenu(string category = null)
        {
            if (Hud.I != null) Hud.I.OpenBuildMenu(category);
        }

        /// <summary>Opens the management screen at a tab: overview, finance, packages, ads, staff, reviews, radio.</summary>
        public static void OpenManage(string tab = null)
        {
            if (Hud.I != null) Hud.I.OpenManage(tab);
        }

        /// <summary>Shows a transient message, optionally with an icon and an action button (e.g. Undo).</summary>
        public static void Toast(string text, string icon = null, string actionLabel = null, Action action = null)
        {
            if (Hud.I != null) Hud.I.Toasts.Show(text, icon, actionLabel, action);
        }
    }
}
