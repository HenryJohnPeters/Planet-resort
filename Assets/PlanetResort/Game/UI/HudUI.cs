using System;
using PlanetResort.Core;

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

        /// <summary>Opens the Resort Passport at a tab: today (daily postcard tasks), stamps or looks; optionally showing one stamp.</summary>
        public static void OpenPassport(string tab = null, string stampId = null)
        {
            if (Hud.I != null) Hud.I.OpenPassport(tab, stampId);
        }

        /// <summary>Opens the Colour Studio, dressing a building in the design being edited (or none).</summary>
        public static void OpenStudio(Placed building = null, int slot = -1)
        {
            if (Hud.I != null) Hud.I.OpenStudio(building, slot);
        }

        /// <summary>Shows a transient message, optionally with an icon and an action button (e.g. Undo).</summary>
        public static void Toast(string text, string icon = null, string actionLabel = null, Action action = null)
        {
            if (Hud.I != null) Hud.I.Toasts.Show(text, icon, actionLabel, action);
        }
    }
}
