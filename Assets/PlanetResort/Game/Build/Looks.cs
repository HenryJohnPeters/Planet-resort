using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// The single answer to "may the player use this look?" for colour schemes, themes and path styles, and
    /// the friendly explanation when they may not: it needs a pack, a resort level, a Passport stamp, or (for
    /// a Colour Studio slot) designing first.
    /// </summary>
    public static class Looks
    {
        public enum Lock { None, Pack, Level, Stamp, Empty }

        static Career Career => App.Career;

        public static Lock VariantLock(VariantDef v)
        {
            if (v == null) return Lock.Empty;
            if (v.custom) return Career != null && Career.SchemeReady(v.slot) ? Lock.None : Lock.Empty;
            if (App.Store != null && !App.Store.Owns(v.pack)) return Lock.Pack;
            if (Career != null && !Career.Unlocked(v.earn)) return Lock.Stamp;
            return Lock.None;
        }

        public static Lock ThemeLock(ThemeDef t, ResortSim sim)
        {
            if (t == null) return Lock.Empty;
            if (App.Store != null && !App.Store.Owns(t.pack)) return Lock.Pack;
            if (sim != null && !sim.Progress.Unlocked(t.unlock, sim.Sandbox)) return Lock.Level;
            if (Career != null && !Career.Unlocked(t.earn)) return Lock.Stamp;
            return Lock.None;
        }

        public static Lock PathLock(PathStyleDef p, ResortSim sim)
        {
            if (p == null) return Lock.Empty;
            if (sim != null && !sim.Progress.Unlocked(p.unlock, sim.Sandbox)) return Lock.Level;
            if (Career != null && !Career.Unlocked(p.earn)) return Lock.Stamp;
            return Lock.None;
        }

        public static string StampTitle(string id)
        {
            StampDef s = App.Data != null ? App.Data.Stamp(id) : null;
            if (s == null) return "a Passport stamp";
            return s.secret && (Career == null || !Career.Has(s.id)) ? "a secret stamp" : "the " + s.title + " stamp";
        }

        /// <summary>Tells the player how to earn a stamp-locked look, with a shortcut to the stamp.</summary>
        public static void ExplainStamp(string stampId, string what)
        {
            Audio.Play(Sfx.Deny, 0.6f);
            HudUI.Toast("Earn " + StampTitle(stampId) + " to unlock " + what + ".", "local_activity", "Passport", () => HudUI.OpenPassport("stamps", stampId));
        }

        /// <summary>A pack-locked look was tapped: the First Class collection opens the First Class offer, any other pack the shop.</summary>
        public static void OpenPack(string pack, string styleName)
        {
            if (pack == FirstClass.Pack) ShellUI.OpenFirstClass(styleName + " is part of the Grand Hotel collection, which comes only with First Class.", "palette");
            else ShellUI.OpenShop();
        }

        /// <summary>How a pack lock is labelled: the First Class collection by name, any other as a pack.</summary>
        public static string PackWord(string pack) => pack == FirstClass.Pack ? "First Class" : "Pack";

        /// <summary>Key for "the player has seen this reward" markers.</summary>
        public static string SeenKey(VariantDef v) => "variant:" + v.id;
        public static string SeenKey(ThemeDef t) => "theme:" + t.id;
        public static string SeenKey(PathStyleDef p) => "path:" + p.id;

        /// <summary>An earned look the player has not looked at yet (shows a little dot).</summary>
        public static bool IsNew(VariantDef v) => v != null && !string.IsNullOrEmpty(v.earn) && Career != null && Career.Has(v.earn) && !Career.Seen(SeenKey(v));
        public static bool IsNew(ThemeDef t) => t != null && !string.IsNullOrEmpty(t.earn) && Career != null && Career.Has(t.earn) && !Career.Seen(SeenKey(t));
        public static bool IsNew(PathStyleDef p) => p != null && !string.IsNullOrEmpty(p.earn) && Career != null && Career.Has(p.earn) && !Career.Seen(SeenKey(p));
    }
}
