using System;

namespace PlanetResort.Core
{
    /// <summary>Why a planet cannot be opened yet, when the reason is something sold rather than earned.</summary>
    public enum PlanetGate { Open, FirstClass, Expansion }

    /// <summary>
    /// First Class: the one-off purchase that turns the free game into the full game. Every rule about what it
    /// includes lives here, engine-free, so it is covered by tests and the UI only ever asks.
    ///
    /// Free game: six planets (Paradiso Prime, Leonis Plains, Glacia Minor, Verdantia, Scorchio and Citrine Coast), the
    /// whole build catalogue and career progression, with occasional adverts at natural breaks and optional rewarded adverts.
    /// First Class adds: every planet (including the Frontier expansion), sandbox mode, no adverts of any kind
    /// (rewards arrive without watching), every cosmetic pack plus its own collection, 5× speed, eight hours of
    /// welcome-back earnings instead of two, and a one-time grand-opening gift.
    ///
    /// Nothing ever taken away: a planet or sandbox resort a player already has stays playable without it.
    /// </summary>
    public static class FirstClass
    {
        /// <summary>Store product id (non-consumable).</summary>
        public const string ProductId = "first_class";
        /// <summary>Cosmetic pack id of the First Class collection (colour schemes and a theme in styles.json).</summary>
        public const string Pack = "first_class";

        /// <summary>
        /// Planets open to everyone, in the order a player reaches them (they must be the first base-game planets by unlock
        /// level). Every other base-game planet, and every expansion planet, comes with First Class.
        /// </summary>
        public static readonly string[] FreePlanets = { "paradiso", "leonis", "glacia", "verdantia", "scorchio", "citrine" };

        public const int FreeOfflineHours = 2, OfflineHours = 8;
        public const int FreeMaxSpeed = 3, MaxSpeed = 5;
        /// <summary>One-time gift paid into the next career resort after First Class is bought.</summary>
        public const int GrandOpeningGift = 25000;

        /// <summary>Set at boot by the paid edition (PLANETRESORT_PREMIUM_EDITION): First Class from the first launch.</summary>
        public static bool Edition;

        public static bool Has(SaveGame g) => Edition || (g != null && g.firstClass);

        /// <summary>No interstitials and every rewarded offer pays out without an advert.</summary>
        public static bool AdsRemoved(SaveGame g) => Has(g) || (g != null && g.adsRemoved);

        /// <summary>True for an empty pack id (base game), a pack bought on its own, or any pack with First Class.</summary>
        public static bool OwnsPack(SaveGame g, string pack) => string.IsNullOrEmpty(pack) || Has(g) || (g != null && g.Owns(pack));

        public static bool IsFreePlanet(string planetId) => Array.IndexOf(FreePlanets, planetId) >= 0;

        /// <summary>
        /// Whether something sold stands between the player and this planet. Level and price requirements still
        /// apply on top for career play; a planet the player already unlocked is never closed again.
        /// </summary>
        public static PlanetGate Gate(SaveGame g, PlanetDef def)
        {
            if (def == null || Has(g)) return PlanetGate.Open;
            if (g != null && g.PlanetUnlocked(def.id)) return PlanetGate.Open;
            if (!string.IsNullOrEmpty(def.pack)) return OwnsPack(g, def.pack) ? PlanetGate.Open : PlanetGate.Expansion;
            return IsFreePlanet(def.id) ? PlanetGate.Open : PlanetGate.FirstClass;
        }

        /// <summary>Sandbox mode comes with First Class. A sandbox resort that already exists stays playable.</summary>
        public static bool SandboxOpen(SaveGame g)
        {
            if (Has(g)) return true;
            if (g?.planets == null) return false;
            foreach (PlanetSave p in g.planets) if (p != null && p.sandbox) return true;
            return false;
        }

        /// <summary>Whether a sandbox version of this planet can be opened (any planet, once sandbox is open, but not one still behind a sale).</summary>
        public static bool SandboxPlanetOpen(SaveGame g, PlanetDef def)
        {
            if (def == null) return false;
            if (Has(g)) return true;
            return g?.Find(def.id, true) != null;
        }

        public static double OfflineCapSeconds(SaveGame g) => (Has(g) ? OfflineHours : FreeOfflineHours) * 3600.0;

        public static int TopSpeed(SaveGame g) => Has(g) ? MaxSpeed : FreeMaxSpeed;

        /// <summary>The speed pill cycles pause → 1× → 2× → 3× (→ 5× with First Class) → pause.</summary>
        public static int NextSpeed(int current, SaveGame g)
        {
            int top = TopSpeed(g);
            if (current <= 0) return 1;
            if (current >= top) return 0;
            if (current >= FreeMaxSpeed) return top;
            return current + 1;
        }

        /// <summary>
        /// Records the purchase. Idempotent: restoring or re-delivering it never pays the gift twice.
        /// Returns true the first time, so the UI can celebrate exactly once.
        /// </summary>
        public static bool Grant(SaveGame g)
        {
            if (g == null || g.firstClass) return false;
            g.firstClass = true;
            if (!g.firstClassGiftPaid) g.firstClassGiftPending = true;
            return true;
        }

        /// <summary>
        /// Pays the grand-opening gift into a career resort, once. Sandbox money is unlimited, so the gift waits
        /// for the next career resort instead. Returns the amount to add (0 when nothing is due).
        /// </summary>
        public static int TakeGift(SaveGame g, bool sandbox)
        {
            if (g == null || sandbox || !g.firstClassGiftPending || !Has(g)) return 0;
            g.firstClassGiftPending = false;
            g.firstClassGiftPaid = true;
            return GrandOpeningGift;
        }
    }

    /// <summary>
    /// When the free game may show an interstitial advert. Only ever at a natural break the caller picks
    /// (leaving a resort, switching planets), never during the tutorial or the first quarter of an hour of
    /// play, never more often than every eight minutes of play, and never for anyone who removed adverts.
    /// Watching a rewarded advert resets the clock, so nobody sees two adverts back to back.
    /// </summary>
    public static class AdPacing
    {
        public const double GraceSeconds = 15 * 60;
        public const double GapSeconds = 8 * 60;
        /// <summary>After this many interstitials the game mentions First Class once more (never more than once per advert).</summary>
        public const int NudgeEvery = 3;

        public static bool InterstitialDue(SaveGame g, double playSeconds)
        {
            if (g == null || FirstClass.AdsRemoved(g) || !g.tutorialDone) return false;
            if (playSeconds < GraceSeconds) return false;
            return playSeconds - g.lastAdPlaySeconds >= GapSeconds;
        }

        public static void InterstitialShown(SaveGame g, double playSeconds)
        {
            if (g == null) return;
            g.lastAdPlaySeconds = playSeconds;
            g.interstitialsSeen++;
        }

        public static void RewardedShown(SaveGame g, double playSeconds)
        {
            if (g != null) g.lastAdPlaySeconds = Math.Max(g.lastAdPlaySeconds, playSeconds);
        }

        /// <summary>True right after every NudgeEvery-th interstitial: the moment to say First Class ends them.</summary>
        public static bool ShouldNudge(SaveGame g) => g != null && g.interstitialsSeen > 0 && g.interstitialsSeen % NudgeEvery == 0;
    }
}
