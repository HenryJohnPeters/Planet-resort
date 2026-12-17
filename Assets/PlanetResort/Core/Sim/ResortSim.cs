using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlanetResort.Core
{
    public sealed class ActiveAd { public AdDef def; public float left; }

    /// <summary>
    /// One running planet: world, economy, guests, ships, weather, events and the commentary on top.
    /// Completely independent of rendering, so the same class runs headless in tests.
    /// </summary>
    public sealed class ResortSim
    {
        public readonly GameData Data;
        public readonly PlanetDef Planet;
        public readonly PlanetTerrain Terrain;
        public readonly World World;
        public readonly BuildHistory History;
        public readonly GameClock Clock = new GameClock();
        public readonly Economy Economy = new Economy();
        public readonly Progression Progress;
        public readonly StaffManager Staff = new StaffManager();
        public readonly Weather Weather;
        /// <summary>The planet's climate: what its weather brings and what guests make of it.</summary>
        public readonly ClimateDef Climate;
        public readonly FlowFieldCache Flow;
        public readonly TouristSim Tourists;
        public readonly ShipSim Ships;
        public readonly EventDirector Events;
        public readonly RadioDJ Radio;
        public readonly AlertCenter Alerts = new AlertCenter();
        public readonly SeasonAwards Awards;
        public readonly PlanetStars Stars;
        public readonly ChallengeBoard Challenges;
        public readonly List<ActiveAd> Ads = new List<ActiveAd>();
        public readonly HashSet<string> Seen = new HashSet<string>();

        public int PackageIndex;
        public PackageDef Package => Data.Packages.Length == 0 ? null : Data.Packages[Mathf.Clamp(PackageIndex, 0, Data.Packages.Length - 1)];
        public bool Sandbox => Economy.Sandbox;
        /// <summary>
        /// The best level the player has reached on any planet. Buildings unlocked there are unlocked here too, so a
        /// new planet never means earning the basics all over again; money is the only thing that has to be rebuilt.
        /// </summary>
        public int CarriedLevel;
        public float AdBoost { get; private set; }
        /// <summary>Roughly where the resort is: the first port, else the generated start site.</summary>
        public Vector3 ResortCentre { get; private set; }
        public Vector3 StartSite { get; }

        public const float CleanPerSecond = 0.005f;

        public event Action<int> LevelUp;
        public event Action<ObjectiveDef> ObjectiveDone;
        public event Action DayEnded;
        public event Action<string> Toast;
        public event Action<AdDef> AdStarted;

        Rng rng;
        readonly float[] climateLiking;
        float slowTimer, buildingTimer;
        int lastDay, lastMilestone;
        bool wasNight;
        static readonly int[] Milestones = { 10, 25, 50, 100, 200, 350, 500, 750, 1000, 1500, 2000, 3000, 5000 };

        /// <param name="seedSalt">Varies the simulation's randomness (guests, ships, events) without changing the planet; 0 = default.</param>
        /// <param name="simCap">
        /// Guests the device can afford to simulate individually (0 = agentCapacity). Applied before the save is
        /// restored, so a big resort loads straight into the statistical pool instead of overloading a slow phone.
        /// </param>
        public ResortSim(GameData data, PlanetDef planet, PlanetSave save = null, bool sandbox = false, int agentCapacity = 4096, uint seedSalt = 0, int simCap = 0)
        {
            Data = data; Planet = planet;
            uint seed = (uint)planet.seed * 7919u + 13u + seedSalt * 2654435761u;
            rng = new Rng(seed);
            Terrain = new PlanetTerrain(planet);
            World = new World(data, Terrain);
            Progress = new Progression(data);
            Climate = data.ClimateFor(planet);
            Weather = new Weather(planet, Climate, seed + 1);
            climateLiking = new float[data.Buildings.Length];
            foreach (BuildingDef b in data.Buildings)
            {
                // loves/hates name a category ("pool") or one building ("glacia_cocoa_chalet").
                if (Names(Climate.loves, b)) climateLiking[b.index] += ClimateBonus;
                if (Names(Climate.hates, b)) climateLiking[b.index] -= ClimateBonus;
            }
            Flow = new FlowFieldCache(Terrain.Grid, World.Nav);
            Economy.Sandbox = sandbox || (save != null && save.sandbox);
            Economy.Money = planet.startMoney;
            // Undo is for second thoughts, not a free demolition later: outside the sandbox it expires (see BuildHistory).
            History = new BuildHistory(World, (amount, label) => Economy.Spend(amount, Ledger.Construction), Economy.Sandbox ? (Func<double>)null : () => Clock.Time);
            Tourists = new TouristSim(this, agentCapacity, seed + 2);
            if (simCap > 0) Tourists.SimCap = Mathf.Min(simCap, Tourists.Capacity);
            Ships = new ShipSim(this, seed + 3);
            Events = new EventDirector(this, seed + 4);
            Radio = new RadioDJ(this, seed + 5);
            Awards = new SeasonAwards(this);
            Stars = new PlanetStars(this);
            Challenges = new ChallengeBoard(this, seed + 6);
            StartSite = Terrain.FindStartSite();
            ResortCentre = StartSite;

            Progress.LevelUp += OnLevelUp;
            Progress.ObjectiveDone += o => ObjectiveDone?.Invoke(o);
            Ships.VipLanded += Events.NotifyVipLanded;
            Ships.Landed += s =>
            {
                // A ship that only came to collect departing guests gets its own line ("0 new arrivals" reads badly).
                if (rng.Chance(0.25f)) Radio.Say(s.toUnload > 0 ? "ship.arrive" : "ship.pickup", s.def.name, s.toUnload.ToString(), 120f);
            };
            Weather.RainChanged += starting => Radio.Say(Weather.RadioKey(starting), null, null, 30f);
            Tourists.Bonded += (a, b, bond) => { if (bond == TBond.Love) Radio.Say("bond.love", Tourists.NameOf(a), Tourists.NameOf(b), 180f); else if (bond == TBond.Rival) Radio.Say("bond.rival", Tourists.NameOf(a), Tourists.NameOf(b), 240f); };
            Progress.Reviewed += r => { if (r.stars >= 5) Radio.Say("review.good", r.author, r.text, 150f); else if (r.stars <= 2) Radio.Say("review.bad", r.author, r.text, 150f); };
            World.Added += OnBuilt;
            World.Removed += p => { Staff.Recount(World); UpdateCentre(); };
            World.Changed += p => Staff.Recount(World); // upgrades change how many staff a building needs
            World.Paths.Added += e => { if (Seen.Add("path")) Radio.Say("build.path"); };

            if (save != null) Restore(save);
            if (!Awards.State.started) Awards.Begin();
            Staff.Recount(World);
            lastDay = Clock.Day;
            wasNight = Clock.IsNight(ResortCentre);
        }

        // ------------------------------------------------------------------ ticking

        /// <summary>Advances the simulation by real seconds, honouring the game speed.</summary>
        public void Tick(float realDt)
        {
            if (Clock.Speed <= 0) return;
            float remaining = Mathf.Min(realDt, 0.5f) * Clock.Speed;
            while (remaining > 1e-5f)
            {
                float dt = Mathf.Min(remaining, 0.25f);
                remaining -= dt;
                Step(dt);
            }
        }

        /// <summary>One fixed-size simulation step (also used directly by tests).</summary>
        public void Step(float dt)
        {
            Clock.Time += dt;
            World.Nav.SyncTerrain();
            Weather.Tick(dt, ResortCentre);
            Ships.Tick(dt);
            Tourists.Tick(dt);
            Events.Tick(dt);
            Challenges.Tick(dt);
            Radio.Tick(dt);
            Alerts.Tick(this, dt);
            Economy.Tick(dt);

            // Continuous running costs.
            float perDay = dt / GameClock.DayLength;
            float upkeep = 0f;
            for (int i = 0; i < World.Items.Count; i++) upkeep += World.Items[i].def.upkeep;
            if (upkeep > 0f) Economy.Spend(upkeep * perDay, Ledger.Upkeep);
            if (Staff.Employed > 0) Economy.Spend(Staff.WagesPerDay * perDay, Ledger.Wages);

            AdBoost = 0f;
            for (int i = Ads.Count - 1; i >= 0; i--)
            {
                Ads[i].left -= dt;
                if (Ads[i].left <= 0f) { Toast?.Invoke(Ads[i].def.name + " campaign has finished"); Ads.RemoveAt(i); }
                else AdBoost += Ads[i].def.boost;
            }

            buildingTimer += dt;
            if (buildingTimer >= 1f) { TickBuildings(buildingTimer); buildingTimer = 0f; }
            slowTimer += dt;
            if (slowTimer >= 1.5f) { slowTimer = 0f; SlowTick(); }

            if (Clock.Day != lastDay)
            {
                lastDay = Clock.Day;
                Economy.EndDay();
                foreach (Placed p in World.Items) { p.incomeToday = 0f; p.visitsToday = 0; }
                if (!Sandbox) History.Clear(); // a new day: yesterday's building work is settled
                Awards.DayEnded();
                DayEnded?.Invoke();
            }
        }

        void TickBuildings(float dt)
        {
            // Balanced staffing keeps up with about 10 visits a minute per venue and a skeleton crew with under 6,
            // so typical venues (6-8 a minute) get grubby on the cheap; generous staffing copes with about 14.
            float clean = CleanPerSecond * Staff.ServiceQuality * Staff.ServiceQuality * dt;
            for (int i = 0; i < World.Items.Count; i++)
            {
                Placed p = World.Items[i];
                if (p.def.IsDeco) continue;
                p.cleanliness = Mathf.Min(1f, p.cleanliness + clean);
                if (p.buzz > 0f) p.buzz -= dt;
                p.localAppeal = World.Appeal.Sample01(p.dir);
            }
        }

        void SlowTick()
        {
            Staff.Population = Tourists.Population;
            Staff.Recount(World);
            CheckObjectives();
            Stars.Check();
            Awards.Sample();
            int pop = Tourists.Population;
            if (lastMilestone < Milestones.Length && pop >= Milestones[lastMilestone])
            {
                while (lastMilestone < Milestones.Length && pop >= Milestones[lastMilestone]) lastMilestone++;
                Radio.Say("guests.milestone", Milestones[lastMilestone - 1].ToString(), null, 10f);
            }
            bool night = Clock.IsNight(ResortCentre);
            if (night != wasNight) { wasNight = night; Radio.Say(night ? "dusk" : "dawn", null, null, 120f); }
            for (int k = 0; k < Need.Count; k++) if (Tourists.Missing[k] > 4f) Radio.Say("missing." + Need.Names[k], null, null, 200f);
            if (Tourists.QueuePressure > 6f) Radio.Say("queue.long", null, null, 200f);
            if (Economy.Money < 0) Radio.Say("money.low", null, null, 240f);
        }

        // ------------------------------------------------------------------ hooks from sub-systems

        void OnBuilt(Placed p)
        {
            Staff.Recount(World);
            UpdateCentre();
            if (restoring) return;
            BuildingDef d = p.def;
            if (Seen.Add("first." + d.id) && !d.IsDeco)
            {
                int reward = Progress.AddXp(15);
                if (reward > 0) Economy.Earn(reward, Ledger.Other);
            }
            if (Seen.Add("cat." + d.cat)) { if (!Radio.Say("first." + d.cat, d.name)) Radio.Say("build." + d.cat, d.name); }
            else if (rng.Chance(d.IsDeco ? 0.08f : 0.35f)) Radio.Say("build." + d.cat, d.name, null, 90f);
            if (World.DecoCount == 25 && Seen.Add("deco25")) Radio.Say("deco.lots");
        }

        void UpdateCentre()
        {
            ResortCentre = World.Ports.Count > 0 ? World.Ports[0].dir : (World.Items.Count > 0 ? World.Items[0].dir : StartSite);
        }

        void OnLevelUp(int level)
        {
            Radio.Say("level.up", level.ToString(), Progress.LevelTitle, 5f);
            LevelUp?.Invoke(level);
        }

        internal void OnGuestServed(Placed p)
        {
            int reward = Progress.AddXp(1);
            if (reward > 0) Economy.Earn(reward, Ledger.Other);
        }

        /// <summary>Visits made by guests in the statistical pool earn experience like anyone else's, so progress
        /// does not depend on how many guests a device can afford to simulate individually.</summary>
        internal void OnPoolServed(int visits)
        {
            int reward = Progress.AddXp(visits);
            if (reward > 0) Economy.Earn(reward, Ledger.Other);
        }

        internal void OnGuestDeparted(Review r, float spent)
        {
            Progress.LifetimeGuests++;
            Progress.AddReview(r);
            int reward = Progress.AddXp(r.stars * 2);
            if (reward > 0) Economy.Earn(reward, Ledger.Other);
        }

        // ------------------------------------------------------------------ player actions

        /// <summary>
        /// Sold on this planet (even in sandbox): the shared catalogue, minus anything the planet leaves out, plus its own
        /// local specialities. See <see cref="GameData.Sells"/>. Independent of level: check IsUnlocked too.
        /// </summary>
        public bool Offers(BuildingDef d) => Data.Sells(Planet, d);

        public bool IsUnlocked(BuildingDef d) => Offers(d) && (Progress.Unlocked(d.unlock, Sandbox) || d.unlock <= CarriedLevel);

        /// <summary>How much guests on this planet like a building because of the climate (a pool in the heat, a spa in the snow).</summary>
        public float ClimateLiking(BuildingDef d) => d != null && d.index >= 0 && d.index < climateLiking.Length ? climateLiking[d.index] : 0f;

        /// <summary>Quality a building gains (or loses) when the climate makes guests love (or hate) its category.</summary>
        public const float ClimateBonus = 0.25f;

        static bool Names(string[] list, BuildingDef b) => list != null && (Array.IndexOf(list, b.cat) >= 0 || Array.IndexOf(list, b.id) >= 0);

        /// <summary>Air temperature at the resort right now, in degrees Celsius.</summary>
        public float Temperature => Weather.TemperatureAt(ResortCentre, Clock.Daylight(ResortCentre));

        /// <summary>Unlocked only because another planet got there first (for "carried over" labels).</summary>
        public bool IsCarried(BuildingDef d) => !Progress.Unlocked(d.unlock, Sandbox) && d.unlock <= CarriedLevel;

        /// <summary>Runs a build command if the player can pay for it. Returns false (and leaves the world untouched) otherwise.</summary>
        public bool Execute(BuildCommand cmd)
        {
            if (cmd.cost > 0 && !Economy.CanAfford(cmd.cost)) return false;
            History.Execute(cmd);
            return true;
        }

        public bool SetPrice(Placed p, int tier)
        {
            if (p == null) return false;
            p.priceTier = Mathf.Clamp(tier, 0, 2);
            World.NotifyChanged(p);
            return true;
        }

        public bool Upgrade(Placed p)
        {
            if (p == null || p.level >= Placed.MaxLevel) return false;
            return Execute(new UpgradeCommand { uid = p.uid, cost = p.UpgradeCost });
        }

        public bool StartAd(AdDef ad)
        {
            if (ad == null || !Progress.Unlocked(ad.unlock, Sandbox) || !Economy.CanAfford(ad.cost)) return false;
            foreach (ActiveAd a in Ads) if (a.def == ad) return false;
            Economy.Spend(ad.cost, Ledger.Advertising);
            Ads.Add(new ActiveAd { def = ad, left = ad.days * GameClock.DayLength });
            Radio.Say("ad.start", ad.name, null, 5f);
            AdStarted?.Invoke(ad);
            return true;
        }

        public bool SetPackage(int index)
        {
            if (index < 0 || index >= Data.Packages.Length || !Progress.Unlocked(Data.Packages[index].unlock, Sandbox)) return false;
            PackageIndex = index;
            Radio.Say("package.change", Data.Packages[index].name, null, 30f);
            return true;
        }

        public void SetStaffPolicy(int policy)
        {
            Staff.Policy = Mathf.Clamp(policy, 0, 2);
            Staff.Recount(World);
        }

        /// <summary>Picks a species index weighted by the active package and what the player has unlocked.</summary>
        public int PickSpecies(ref Rng r)
        {
            SpeciesDef[] sp = Data.Species;
            if (sp.Length == 0) return 0;
            PackageDef pkg = Package;
            float total = 0f; int pick = 0;
            for (int i = 0; i < sp.Length; i++)
            {
                if (!Progress.Unlocked(sp[i].unlock, Sandbox)) continue;
                float w = 1f;
                if (pkg != null && pkg.species != null && pkg.weights != null)
                {
                    int k = Array.IndexOf(pkg.species, sp[i].id);
                    if (k >= 0 && k < pkg.weights.Length) w = pkg.weights[k];
                }
                if (w <= 0f) continue;
                total += w;
                if (r.Value * total < w) pick = i;
            }
            return pick;
        }

        // ------------------------------------------------------------------ objectives

        /// <summary>
        /// The current value of something objectives, star goals and challenges are measured on:
        /// build (by id), buildCat, guests, money, rating (stars x 10), happiness, paths (metres), deco, level,
        /// income (best of today and yesterday), served (guests waved off) and earned (lifetime takings).
        /// </summary>
        public double Measure(string kind, string target)
        {
            switch (kind)
            {
                case "build": return World.CountOfId(target);
                case "buildCat": return World.CountOf(target);
                case "guests": return Tourists.Population;
                case "money": return Math.Max(0.0, Economy.Money);
                case "rating": return Mathf.RoundToInt(Progress.Rating * 10f);
                case "happiness": return Tourists.Population >= 5 ? Mathf.RoundToInt(Tourists.AvgHappy) : 0;
                case "paths": return Mathf.RoundToInt(World.Paths.TotalLength);
                case "deco": return World.DecoCount;
                case "level": return Progress.Level;
                // Takings from guests only: a reward or the welcome-back bonus is not a good day's trading.
                case "income": return Mathf.RoundToInt(Mathf.Max(Economy.TakingsToday, Economy.TakingsYesterday));
                case "served": return Progress.LifetimeGuests;
                case "earned": return Economy.LifetimeIncome;
            }
            return 0.0;
        }

        public static bool IsMeasure(string kind) =>
            kind == "build" || kind == "buildCat" || kind == "guests" || kind == "money" || kind == "rating" || kind == "happiness" ||
            kind == "paths" || kind == "deco" || kind == "level" || kind == "income" || kind == "served" || kind == "earned";

        public float ObjectiveProgress(ObjectiveDef o, out int current)
        {
            current = 0;
            if (o == null) return 0f;
            current = (int)Math.Min(int.MaxValue, Measure(o.kind, o.target));
            return Mathf.Clamp01(current / (float)Mathf.Max(1, o.amount));
        }

        void CheckObjectives()
        {
            for (int guard = 0; guard < 3; guard++)
            {
                ObjectiveDef o = Progress.CurrentObjective;
                if (o == null || ObjectiveProgress(o, out _) < 1f) return;
                Progress.CompleteObjective();
                // The reward is earned: the building work that won it can no longer be undone for a full refund.
                if (!Sandbox) History.Clear();
                if (o.reward > 0) Economy.Earn(o.reward, Ledger.Other);
                int bonus = Progress.AddXp(o.xp);
                if (bonus > 0) Economy.Earn(bonus, Ledger.Other);
                Radio.Say("objective.done", o.title, null, 5f);
            }
        }

        // ------------------------------------------------------------------ offline progress

        /// <summary>Longest absence that still earns in the free game (real seconds); First Class raises it.</summary>
        public const double OfflineCapSeconds = FirstClass.FreeOfflineHours * 3600.0;
        /// <summary>Share of the operating rate paid while away.</summary>
        public const float OfflineShare = 0.3f;

        /// <summary>
        /// A modest welcome-back bonus for time spent away (capped, no timers to wait on). Returns the amount paid.
        /// The bonus is a windfall: it does not feed the income rate, so it can never compound on the next visit.
        /// The cap is two hours in the free game and eight with First Class (FirstClass.OfflineCapSeconds).
        /// </summary>
        public int ApplyOffline(double secondsAway, double capSeconds = OfflineCapSeconds)
        {
            float rate = OfflineRate;
            if (Sandbox || secondsAway < 60 || rate <= 0f) return 0;
            double capped = Math.Min(secondsAway, Math.Max(0, capSeconds));
            int amount = (int)(capped * rate * OfflineShare);
            if (amount <= 0) return 0;
            Economy.Earn(amount, Ledger.Other);
            return amount;
        }

        /// <summary>
        /// Net income per in-game second that offline earnings are paid at: the smoothed rate, but never more than the
        /// operating books show the resort made over the last day or so, nor more than its guests could be spending.
        /// </summary>
        public float OfflineRate
        {
            get
            {
                float rate = Economy.NetRate;
                if (Economy.OperatingSeconds >= 60f) rate = Mathf.Min(rate, Economy.OperatingRate);
                return Mathf.Max(0f, Mathf.Min(rate, GuestSpendCeiling()));
            }
        }

        /// <summary>
        /// The most the current guests could take in per in-game second: everyone of the richest species with a full
        /// wallet, plus their fare, spread over the package's stay. Far above real takings; it only reins in a rate
        /// restored from a save written before windfalls were kept out of it.
        /// </summary>
        public float GuestSpendCeiling()
        {
            PackageDef pkg = Package;
            float species = 1f;
            foreach (SpeciesDef sp in Data.Species) species = Mathf.Max(species, sp.wealth);
            float wealth = pkg != null ? pkg.wealth : 1f, fare = pkg != null ? pkg.fare : 0f;
            float stay = (pkg != null && pkg.stay > 0f ? pkg.stay : 1.5f) * GameClock.DayLength;
            return Tourists.Population * (TouristSim.CashMax * wealth * species + fare) / stay;
        }

        // ------------------------------------------------------------------ persistence

        bool restoring;

        public PlanetSave ToSave()
        {
            var s = new PlanetSave
            {
                planetId = Planet.id, sandbox = Sandbox, money = Economy.Money, time = Clock.Time,
                level = Progress.Level, xp = Progress.Xp, objective = Progress.ObjectiveIndex,
                rating = Progress.Rating, ratingCount = Progress.RatingCount,
                lifetimeGuests = Progress.LifetimeGuests, lifetimeIncome = Economy.LifetimeIncome,
                package = Package != null ? Package.id : null, staffPolicy = Staff.Policy,
                guests = Tourists.Population, netRate = Economy.NetRate,
                recentStars = Progress.RecentStars(), books = Economy.SaveBooks(), objectivesDone = Progress.ObjectivesDone(),
                stars = Stars.Mask, awards = Awards.State.Clone(), challenge = Challenges.ToSave()
            };
            var items = new List<ItemSave>(World.Items.Count);
            foreach (Placed p in World.Items)
                items.Add(new ItemSave
                {
                    uid = p.uid, id = p.def.id, x = p.dir.x, y = p.dir.y, z = p.dir.z, yaw = p.yaw, h = p.baseHeight, variant = p.variant, theme = p.theme, level = p.level, price = p.priceTier,
                    vid = p.variant >= 0 && p.variant < Data.Variants.Length ? Data.Variants[p.variant].id : null,
                    tid = p.theme >= 0 && p.theme < Data.Themes.Length ? Data.Themes[p.theme].id : null
                });
            s.items = items.ToArray();
            var paths = new List<PathSave>(World.Paths.Edges.Count);
            foreach (PathEdge e in World.Paths.Edges)
            {
                var pts = new float[e.pts.Count * 3];
                for (int i = 0; i < e.pts.Count; i++) { pts[i * 3] = e.pts[i].x; pts[i * 3 + 1] = e.pts[i].y; pts[i * 3 + 2] = e.pts[i].z; }
                paths.Add(new PathSave { id = e.id, style = e.style, pts = pts });
            }
            s.paths = paths.ToArray();
            var sv = new List<int>(); var sh = new List<float>(); var pv = new List<int>(); var pb = new List<int>();
            Terrain.GetSculpt(sv, sh, pv, pb);
            s.sculptV = sv.ToArray(); s.sculptH = sh.ToArray(); s.paintV = pv.ToArray(); s.paintB = pb.ToArray();
            s.cleared = World.Vegetation.ClearedList();
            s.reviews = Progress.Reviews.ToArray();
            var ads = new List<AdSave>();
            foreach (ActiveAd a in Ads) ads.Add(new AdSave { id = a.def.id, left = a.left });
            s.ads = ads.ToArray();
            s.seen = new List<string>(Seen).ToArray();
            return s;
        }

        void Restore(PlanetSave s)
        {
            restoring = true;
            try
            {
                Economy.Money = s.money; Economy.LifetimeIncome = s.lifetimeIncome; Economy.NetRate = s.netRate;
                Clock.Time = s.time;
                Progress.Level = Mathf.Max(1, s.level); Progress.Xp = s.xp;
                Progress.RestoreObjectives(SaveMigration.ObjectivesDone(s));
                Progress.LifetimeGuests = s.lifetimeGuests;
                Progress.RestoreRating(s.rating, s.ratingCount, s.recentStars);
                Economy.RestoreBooks(s.books);
                if (s.reviews != null) foreach (Review r in s.reviews) if (r != null) Progress.Reviews.Add(r);
                Staff.Policy = Mathf.Clamp(s.staffPolicy, 0, 2);
                for (int i = 0; i < Data.Packages.Length; i++) if (Data.Packages[i].id == s.package) PackageIndex = i;
                if (s.seen != null) foreach (string k in s.seen) Seen.Add(k);
                Stars.Mask = s.stars;
                if (s.awards != null && s.awards.started) Awards.State = s.awards.Clone();
                Challenges.Restore(s.challenge);

                Terrain.ApplySculpt(s.sculptV, s.sculptH, s.paintV, s.paintB);
                World.Nav.RecomputeAll();
                if (s.cleared != null) World.Vegetation.SetCleared(s.cleared, true);

                if (s.items != null)
                {
                    foreach (ItemSave it in s.items)
                    {
                        BuildingDef def = Data.Building(it.id);
                        if (def == null) continue; // content removed in an update: skip rather than fail the load
                        // Looks are restored by id, so adding or reordering colour schemes and themes in an update
                        // never repaints a resort; saves from before ids were stored fall back to the index.
                        int variant = Data.VariantIndex(it.vid), theme = Data.FindTheme(it.tid);
                        if (variant < 0) variant = string.IsNullOrEmpty(it.vid) ? Mathf.Clamp(it.variant, 0, Mathf.Max(0, Data.AuthoredVariants - 1)) : 0;
                        if (theme < 0) theme = string.IsNullOrEmpty(it.tid) ? Mathf.Clamp(it.theme, 0, Mathf.Max(0, Data.Themes.Length - 1)) : 0;
                        Placed p = World.Add(def, new Vector3(it.x, it.y, it.z), it.yaw, variant, theme, it.level, it.uid, it.h);
                        p.priceTier = Mathf.Clamp(it.price, 0, 2);
                    }
                }
                if (s.paths != null)
                {
                    foreach (PathSave ps in s.paths)
                    {
                        if (ps.pts == null || ps.pts.Length < 3) continue;
                        var pts = new List<Vector3>(ps.pts.Length / 3);
                        for (int i = 0; i + 2 < ps.pts.Length; i += 3) pts.Add(new Vector3(ps.pts[i], ps.pts[i + 1], ps.pts[i + 2]).normalized);
                        World.Paths.Add(ps.style, pts, ps.id);
                    }
                }
                if (s.ads != null)
                    foreach (AdSave a in s.ads)
                    {
                        AdDef def = Data.Find(Data.Ads, d => d.id == a.id);
                        if (def != null && a.left > 0f) Ads.Add(new ActiveAd { def = def, left = a.left });
                    }
                UpdateCentre();
                while (lastMilestone < Milestones.Length && s.guests >= Milestones[lastMilestone]) lastMilestone++;
                Rng pickRng = rng;
                Tourists.Repopulate(Mathf.Min(s.guests, Tourists.SimCap), () => PickSpecies(ref pickRng));
                Tourists.AbstractGuests += Mathf.Max(0, s.guests - Tourists.Count);
                rng = pickRng;
                // Older saves could hold a rate inflated by windfalls; never resume above what the guests could spend.
                if (float.IsNaN(Economy.NetRate) || float.IsInfinity(Economy.NetRate)) Economy.NetRate = 0f;
                Economy.NetRate = Mathf.Min(Economy.NetRate, GuestSpendCeiling());
            }
            finally { restoring = false; }
        }

        public void Dispose()
        {
            Flow.StopWorker();
        }
    }
}
