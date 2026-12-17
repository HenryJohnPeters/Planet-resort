using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Tests
{
    /// <summary>One simulated day's books, captured when the day rolls over.</summary>
    public sealed class DayStats
    {
        public int day, guests, xpGained, level;
        public float happy, rating;
        public float[] income = new float[Ledger.IncomeCount];
        public float[] expense = new float[Ledger.ExpenseCount];
        public float Income => Economy.Sum(income);
        /// <summary>Running costs only: construction is an investment, not an operating expense.</summary>
        public float Running => expense[Ledger.Upkeep] + expense[Ledger.Wages] + expense[Ledger.Advertising] + expense[Ledger.Misc];
        /// <summary>Operating profit: takings minus running costs, without one-off rewards and event windfalls.</summary>
        public float Net => Income - income[Ledger.Other] - Running;
    }

    /// <summary>
    /// A headless resort plus a scripted "player" that builds a plausible layout near the start site. Buildings
    /// are always chosen by category, need and unlock level, never by id, so the helper keeps working while
    /// the content files change.
    /// </summary>
    public sealed class TestResort : IDisposable
    {
        public const float StepSize = 0.25f;
        const float SpiralSpacing = 0.85f, GoldenAngle = 2.39996323f;

        public readonly ResortSim Sim;
        public readonly List<Placed> Built = new List<Placed>();
        public readonly List<DayStats> Days = new List<DayStats>();
        /// <summary>Largest TargetPopulation seen while running, for bounding the head-count.</summary>
        public int PeakTarget;
        public long Steps;
        /// <summary>How many times each thought has occurred since the last ResetCounters.</summary>
        public readonly int[] ThoughtCounts;
        float happySum, guestSum; int samples;

        public GameData Data => Sim.Data;
        public World World => Sim.World;
        public TouristSim Tourists => Sim.Tourists;

        readonly Vector3 east, north;
        readonly List<byte> landFails = new List<byte>(), waterFails = new List<byte>(), decoFails = new List<byte>();
        int landCursor, waterCursor, decoCursor, xpAtDayStart;

        public TestResort(int level = 1, int agentCapacity = 4096, GameData data = null, PlanetSave save = null, bool sandbox = false, PlanetDef planet = null, uint seedSalt = 0)
        {
            data = data ?? TestData.Data;
            Assert.Greater(data.Planets.Length, 0, "no planets in content");
            planet = planet ?? (save != null ? data.Planet(save.planetId) : data.Planets[0]);
            Sim = new ResortSim(data, planet, save, sandbox, agentCapacity, seedSalt);
            if (save == null && level > 1) Sim.Progress.Level = level;
            SphereMath.Basis(Sim.StartSite, out east, out north);
            xpAtDayStart = Sim.Progress.Xp;
            Sim.DayEnded += OnDayEnded;
            ThoughtCounts = new int[data.Thoughts.Length];
            Sim.Tourists.Thought += (i, th) => ThoughtCounts[th]++;
        }

        public void Dispose() => Sim.Dispose();

        void OnDayEnded()
        {
            // Head-count and mood are averaged over the whole day so the time of day at rollover does not skew them.
            var d = new DayStats
            {
                day = Sim.Clock.Day - 1, rating = Sim.Progress.Rating, xpGained = Sim.Progress.Xp - xpAtDayStart, level = Sim.Progress.Level,
                guests = samples > 0 ? Mathf.RoundToInt(guestSum / samples) : Sim.Tourists.Population,
                happy = samples > 0 ? happySum / samples : Sim.Tourists.AvgHappy
            };
            happySum = guestSum = 0f; samples = 0;
            Array.Copy(Sim.Economy.IncomeYesterday, d.income, d.income.Length);
            Array.Copy(Sim.Economy.ExpenseYesterday, d.expense, d.expense.Length);
            xpAtDayStart = Sim.Progress.Xp;
            Days.Add(d);
        }

        // ------------------------------------------------------------------ choosing content

        public int Level => Sim.Progress.Level;

        /// <summary>Buildable (non-wild) definitions in a category the current level allows on this planet, cheapest first.</summary>
        public List<BuildingDef> Available(string cat)
        {
            var list = new List<BuildingDef>();
            foreach (BuildingDef d in Data.Buildings) if (!d.wild && d.cat == cat && d.unlock <= Level && Sim.Offers(d)) list.Add(d);
            list.Sort((a, b) => a.cost != b.cost ? a.cost.CompareTo(b.cost) : string.CompareOrdinal(a.id, b.id));
            return list;
        }

        /// <summary>Facilities that restore a need at the current level (accommodation only for Rest), cheapest first.</summary>
        public List<BuildingDef> AvailableForNeed(int need)
        {
            var list = new List<BuildingDef>();
            foreach (BuildingDef d in Data.Buildings)
                if (!d.wild && !d.IsDeco && !d.IsPort && d.needIndex == need && d.capacity > 0 && d.unlock <= Level && d.IsStay == (need == Need.Rest) && Sim.Offers(d)) list.Add(d);
            list.Sort((a, b) => a.cost != b.cost ? a.cost.CompareTo(b.cost) : string.CompareOrdinal(a.id, b.id));
            return list;
        }

        public BuildingDef Cheapest(string cat) { List<BuildingDef> l = Available(cat); return l.Count > 0 ? l[0] : null; }
        public BuildingDef Priciest(string cat) { List<BuildingDef> l = Available(cat); return l.Count > 0 ? l[l.Count - 1] : null; }

        public static BuildingDef AnyBuilding(GameData data, Func<BuildingDef, bool> match)
        {
            foreach (BuildingDef d in data.Buildings) if (!d.wild && match(d)) return d;
            return null;
        }

        // ------------------------------------------------------------------ building

        Vector3 Candidate(int k)
        {
            float r = SpiralSpacing * Mathf.Sqrt(k + 2f), a = k * GoldenAngle;
            return (Sim.StartSite + (east * Mathf.Cos(a) + north * Mathf.Sin(a)) * (r / World.Radius)).normalized;
        }

        /// <summary>
        /// Places a building on the first free spot of a sunflower spiral around the start site, through the
        /// same command path the game uses. With 'fund' the price is gifted first so layouts are not limited
        /// by starting cash. Returns null if nowhere suitable was found.
        /// </summary>
        public Placed Place(BuildingDef def, bool fund = true, int maxTries = 6000)
        {
            if (def == null) return null;
            List<byte> fails = def.water ? waterFails : def.IsDeco ? decoFails : landFails;
            int cursor = def.water ? waterCursor : def.IsDeco ? decoCursor : landCursor;
            var r = new PlacementResult();
            Placed result = null;
            for (int t = 0; t < maxTries; t++)
            {
                int k = cursor + t;
                while (fails.Count <= k) fails.Add(0);
                if (fails[k] >= 3) continue;
                float yaw = SphereMath.WrapAngle(k * 0.7f);
                Placement.Solve(World, def, Candidate(k), yaw, SnapOptions.Free, 0, r);
                if (!r.valid)
                {
                    // Deep water never becomes land; overlaps might still suit something smaller later.
                    fails[k] = (byte)(r.issue == PlaceIssue.Overlap ? fails[k] + 1 : 3);
                    continue;
                }
                if (fund) Sim.Economy.Money += def.cost;
                var cmd = new PlaceCommand { def = def, dir = r.dir, yaw = r.yaw, height = r.height, cost = def.cost };
                if (!Sim.Execute(cmd)) return null;
                fails[k] = 3;
                result = cmd.Result;
                Built.Add(result);
                break;
            }
            while (cursor < fails.Count && fails[cursor] >= 3) cursor++;
            if (def.water) waterCursor = cursor; else if (def.IsDeco) decoCursor = cursor; else landCursor = cursor;
            return result;
        }

        public Placed PlaceCat(string cat, bool best = false) => Place(best ? Priciest(cat) : Cheapest(cat));

        /// <summary>Lays a gently curved path between two points, snapped to doors and existing paths.</summary>
        public PathEdge Connect(Vector3 from, Vector3 to, bool fund = true)
        {
            Vector3 mid = SphereMath.Slerp(from, to, 0.5f);
            Vector3 side = Vector3.Cross(mid, SphereMath.Heading(mid, to));
            float bend = Mathf.Min(1.2f, SphereMath.Angle(from, to) * World.Radius * 0.15f);
            var raw = new List<Vector3> { from, (mid * World.Radius + side * bend).normalized, to };
            List<Vector3> pts = World.Paths.Process(raw, true, out _);
            if (pts.Count < 2) return null;
            PathStyleDef style = World.Paths.Style(0);
            int cost = Mathf.RoundToInt(PathNetwork.Length(pts, World.Radius) * (style != null ? style.cost : 0));
            if (fund) Sim.Economy.Money += cost;
            var cmd = new PathAddCommand { style = 0, pts = pts, cost = cost };
            return Sim.Execute(cmd) ? World.Paths.Get(cmd.id) : null;
        }

        /// <summary>Joins the first landing pad to up to 'max' other buildings.</summary>
        public int ConnectToPort(int max = 8)
        {
            if (World.Ports.Count == 0) return 0;
            Placed port = World.Ports[0];
            int n = 0;
            foreach (Placed p in new List<Placed>(World.Items))
            {
                if (n >= max) break;
                if (p == port || p.def.IsDeco || p.def.water) continue;
                if (Connect(port.entranceDir, p.entranceDir) != null) n++;
            }
            return n;
        }

        public int Decorate(int count)
        {
            var decos = new List<BuildingDef>();
            foreach (BuildingDef d in Data.Buildings) if (!d.wild && d.IsDeco && d.unlock <= Level && Sim.Offers(d)) decos.Add(d);
            if (decos.Count == 0) return 0;
            int placed = 0;
            for (int i = 0; i < count; i++) if (Place(decos[i % decos.Count]) != null) placed++;
            return placed;
        }

        /// <summary>
        /// Builds a balanced resort for the current level: landing pads, beds for roughly 'beds' guests, and
        /// enough facilities for every other need that the level's content can serve.
        /// </summary>
        /// <param name="newest">Prefer the most advanced unlocked buildings instead of the cheapest.</param>
        /// <param name="skipNeed">Leave one need unserved (for "what if there is no food" scenarios), -1 for none.</param>
        public TestResort Build(int beds, int pads = 1, int decorations = 6, bool newest = false, int skipNeed = -1, int paths = 8, float capacityScale = 1f, int package = 0)
        {
            if (package > 0 && package < Data.Packages.Length) Sim.PackageIndex = package;
            float budget = TypicalCash(Sim.Package);
            List<BuildingDef> ports = Available("port");
            Assert.Greater(ports.Count, 0, "no landing pad available at level " + Level);
            for (int i = 0; i < pads; i++) Assert.NotNull(Place(newest ? ports[ports.Count - 1] : ports[0]), "could not place a landing pad");

            // Seats needed per guest for each need, from how often it comes up and how long a visit takes.
            // Fun is split into daytime attractions and nightlife so a resort is not all bars.
            const int Kinds = Need.Count + 1, Nightlife = Need.Count;
            float[] share = { 0.14f, 0.14f, 1f, 0.16f, 0.06f, 0.07f };
            var options = new List<BuildingDef>[Kinds];
            var target = new float[Kinds]; var have = new float[Kinds]; var placed = new int[Kinds];
            for (int k = 0; k < Kinds; k++)
            {
                int need = k == Nightlife ? Need.Fun : k;
                options[k] = new List<BuildingDef>();
                if (need == skipNeed) continue;
                foreach (BuildingDef d in AvailableForNeed(need)) if (need != Need.Fun || d.night == (k == Nightlife)) options[k].Add(d);
                // A sensible player builds what the guests on the current package can pay for: a third of the
                // holiday money on a room, a tenth on any one treat. (The cheapest option is always allowed.)
                float cap = budget * (need == Need.Rest ? 0.3f : 0.1f);
                for (int i = options[k].Count - 1; i > 0; i--) if (options[k][i].price > cap) options[k].RemoveAt(i);
                if (options[k].Count > 0) target[k] = k == Need.Rest ? beds : Mathf.Max(1f, beds * share[k] * capacityScale);
            }
            // Interleave: always build whatever is furthest behind, so beds, food and fun end up mixed together
            // the way a player grows a resort, instead of a dormitory suburb miles from the nearest burger.
            for (int guard = 0; guard < 6000; guard++)
            {
                int k = -1; float lowest = 1f;
                for (int c = 0; c < Kinds; c++)
                    if (target[c] > 0f && have[c] / target[c] < lowest) { lowest = have[c] / target[c]; k = c; }
                if (k < 0) break;
                int span = Mathf.Min(options[k].Count, 3);
                BuildingDef def = newest ? options[k][options[k].Count - 1 - (placed[k] % span)] : options[k][placed[k] % span];
                Placed p = Place(def);
                if (p == null) { target[k] = 0f; continue; }
                have[k] += p.Capacity; placed[k]++;
            }
            Decorate(decorations);
            ConnectToPort(paths);
            return this;
        }

        /// <summary>Average holiday money of a guest on a package, given the species currently unlocked.</summary>
        public float TypicalCash(PackageDef pkg)
        {
            float total = 0f, wealth = 0f;
            foreach (SpeciesDef sp in Data.Species)
            {
                if (sp.unlock > Level) continue;
                float w = 1f;
                if (pkg != null && pkg.species != null && pkg.weights != null)
                {
                    int k = Array.IndexOf(pkg.species, sp.id);
                    if (k >= 0 && k < pkg.weights.Length) w = pkg.weights[k];
                }
                total += w; wealth += w * sp.wealth;
            }
            float species = total > 0f ? wealth / total : 1f;
            return (TouristSim.CashMin + TouristSim.CashMax) * 0.5f * (pkg != null ? pkg.wealth : 1f) * species;
        }

        public int Beds { get { int b = 0; foreach (Placed s in World.Stays) b += s.Capacity; return b; } }

        public float UpkeepPerDay { get { float u = 0f; foreach (Placed p in World.Items) u += p.def.upkeep; return u; } }

        public int Invested { get { int c = 0; foreach (Placed p in World.Items) c += p.def.cost; return c; } }

        // ------------------------------------------------------------------ running

        /// <summary>Advances the simulation the way the game loop does. 'perMinute' runs once per simulated minute.</summary>
        public void Run(float seconds, Action perMinute = null)
        {
            int steps = Mathf.CeilToInt(seconds / StepSize);
            for (int i = 0; i < steps; i++)
            {
                Sim.Step(StepSize);
                Sim.Flow.Process(4);
                Steps++;
                if (Sim.Ships.TargetPopulation > PeakTarget) PeakTarget = Sim.Ships.TargetPopulation;
                if (Steps % 40 == 0 && Tourists.Population > 0) { happySum += Tourists.AvgHappy; guestSum += Tourists.Population; samples++; }
                if (perMinute != null && Steps % 240 == 0) perMinute();
            }
        }

        public void RunDays(float days, Action perMinute = null) => Run(days * GameClock.DayLength, perMinute);

        public void RunChecked(float days) => RunDays(days, () => AssertInvariants());

        /// <summary>Drops guests straight onto the planet (used to pre-fill big resorts without waiting for ships).</summary>
        public int Seed(int guests)
        {
            if (World.Items.Count == 0) return 0;
            var spots = new List<Placed>();
            foreach (Placed p in World.Items) if (!p.def.IsDeco) spots.Add(p);
            var rng = new Rng(4242u);
            int before = Tourists.Population;
            for (int i = 0; i < guests; i++)
            {
                Placed p = spots[rng.Range(0, spots.Count)];
                int trait = Data.Traits.Length > 0 ? rng.Range(0, Data.Traits.Length) : 0;
                Tourists.Spawn(p.entranceDir, Sim.PickSpecies(ref rng), trait, Sim.Package);
            }
            return Tourists.Population - before;
        }

        public DayStats Average(int lastDays)
        {
            var avg = new DayStats();
            int n = Mathf.Min(lastDays, Days.Count);
            if (n == 0) return avg;
            for (int i = Days.Count - n; i < Days.Count; i++)
            {
                DayStats d = Days[i];
                avg.guests += d.guests; avg.happy += d.happy; avg.rating += d.rating; avg.xpGained += d.xpGained;
                for (int k = 0; k < avg.income.Length; k++) avg.income[k] += d.income[k] / n;
                for (int k = 0; k < avg.expense.Length; k++) avg.expense[k] += d.expense[k] / n;
            }
            avg.guests /= n; avg.happy /= n; avg.rating /= n; avg.xpGained /= n;
            avg.level = Days[Days.Count - 1].level; avg.day = Days[Days.Count - 1].day;
            return avg;
        }

        public void ResetCounters() { Array.Clear(ThoughtCounts, 0, ThoughtCounts.Length); Days.Clear(); }

        /// <summary>A one-paragraph snapshot of what the crowd is doing and feeling, for balance read-outs.</summary>
        public string Describe()
        {
            TouristSim t = Tourists;
            var states = new int[8];
            for (int i = 0; i < t.HighWater; i++) if (t.State[i] != TState.Free) states[t.State[i]]++;
            var sb = new System.Text.StringBuilder();
            sb.Append("pop ").Append(t.Population).Append(" (sim ").Append(t.Count).Append(", pool ").Append(t.AbstractGuests).Append(") target ").Append(Sim.Ships.TargetPopulation);
            sb.Append(" | idle ").Append(states[TState.Idle]).Append(" walk ").Append(states[TState.Walk]).Append(" queue ").Append(states[TState.Queue]).Append(" use ").Append(states[TState.Use])
              .Append(" wander ").Append(states[TState.Wander]).Append(" leave ").Append(states[TState.Leave]).Append(" wait ").Append(states[TState.Wait]);
            sb.Append(" | needs");
            for (int k = 0; k < Need.Count; k++) sb.Append(' ').Append(Need.Names[k]).Append(' ').Append(t.AvgNeeds[k].ToString("F0"));
            sb.Append(" | missing");
            for (int k = 0; k < Need.Count; k++) sb.Append(' ').Append(t.Missing[k].ToString("F1"));
            sb.Append(" | queueP ").Append(t.QueuePressure.ToString("F1")).Append(" priceP ").Append(t.PricePressure.ToString("F1"));
            sb.Append(" | thoughts");
            var order = new List<int>();
            for (int i = 0; i < ThoughtCounts.Length; i++) if (ThoughtCounts[i] > 0) order.Add(i);
            order.Sort((a, b) => ThoughtCounts[b].CompareTo(ThoughtCounts[a]));
            for (int i = 0; i < order.Count && i < 10; i++) sb.Append(' ').Append(Data.Thoughts[order[i]].id).Append(':').Append(ThoughtCounts[order[i]]);
            return sb.ToString();
        }

        // ------------------------------------------------------------------ invariants

        static bool Finite(float f) => !float.IsNaN(f) && !float.IsInfinity(f);
        static bool Finite(Vector3 v) => Finite(v.x) && Finite(v.y) && Finite(v.z);

        /// <summary>Everything that must hold at any instant, however the resort is being abused.</summary>
        /// <param name="strictPopulation">Also require the head-count to stay near demand (off when beds are being demolished).</param>
        public void AssertInvariants(bool strictPopulation = true)
        {
            TouristSim t = Tourists;
            string at = " (t=" + Sim.Clock.Time.ToString("F1") + ")";
            int live = 0;
            var use = new Dictionary<int, int>(); var queue = new Dictionary<int, int>(); var home = new Dictionary<int, int>();
            int vertexCount = World.Terrain.Grid.VertexCount;
            for (int i = 0; i < t.Capacity; i++)
            {
                byte st = t.State[i];
                if (st == TState.Free) continue;
                Assert.Less(i, t.HighWater, "live guest above HighWater" + at);
                live++;
                Assert.IsTrue(Finite(t.Pos[i]), "NaN position for guest " + i + at);
                Assert.AreEqual(1f, t.Pos[i].magnitude, 2e-3f, "guest " + i + " left the surface" + at);
                Assert.IsTrue(Finite(t.Heading[i]), "NaN heading for guest " + i + at);
                Assert.IsTrue(Finite(t.Happy[i]) && t.Happy[i] >= 0f && t.Happy[i] <= 100f, "happiness out of range: " + t.Happy[i] + at);
                Assert.IsTrue(Finite(t.Cash[i]) && t.Cash[i] >= -0.01f, "cash out of range: " + t.Cash[i] + at);
                Assert.IsTrue(Finite(t.Stay[i]) && Finite(t.Timer[i]) && Finite(t.Spent[i]), "NaN timer for guest " + i + at);
                Assert.IsTrue(t.Node[i] >= 0 && t.Node[i] < vertexCount, "guest " + i + " has no grid node" + at);
                for (int k = 0; k < Need.Count; k++)
                {
                    float v = t.Needs[i * Need.Count + k];
                    Assert.IsTrue(Finite(v) && v >= 0f && v <= 100f, "need out of range: " + v + at);
                }
                if (st == TState.Use || st == TState.Queue)
                {
                    Assert.NotNull(World.Get(t.Dest[i]), "guest " + i + " is using a building that no longer exists" + at);
                    Dictionary<int, int> d = st == TState.Use ? use : queue;
                    d[t.Dest[i]] = (d.TryGetValue(t.Dest[i], out int c) ? c : 0) + 1;
                }
                if (t.Home[i] >= 0)
                {
                    Assert.NotNull(World.Get(t.Home[i]), "guest " + i + " is booked into a demolished building" + at);
                    home[t.Home[i]] = (home.TryGetValue(t.Home[i], out int c) ? c : 0) + 1;
                }
                int partner = t.Partner[i];
                if (partner >= 0) Assert.IsTrue(partner < t.Capacity && t.State[partner] != TState.Free && t.Partner[partner] == i, "dangling partner link" + at);
            }
            Assert.AreEqual(live, t.Count, "Count does not match live slots" + at);
            Assert.LessOrEqual(t.Count, t.Capacity);
            Assert.GreaterOrEqual(t.AbstractGuests, 0, "negative statistical pool" + at);
            Assert.GreaterOrEqual(Sim.Ships.Pending, -0.001f, "negative arrivals queue" + at);
            Assert.IsTrue(Finite(t.AvgHappy) && t.AvgHappy >= 0f && t.AvgHappy <= 100f, "average happiness out of range" + at);

            foreach (Placed p in World.Items)
            {
                Assert.GreaterOrEqual(p.occupants, 0, p.def.id + " occupants" + at);
                Assert.GreaterOrEqual(p.queue, 0, p.def.id + " queue" + at);
                Assert.GreaterOrEqual(p.booked, 0, p.def.id + " booked" + at);
                Assert.AreEqual(use.TryGetValue(p.uid, out int u) ? u : 0, p.occupants, p.def.id + " occupant count drifted" + at);
                Assert.AreEqual(queue.TryGetValue(p.uid, out int q) ? q : 0, p.queue, p.def.id + " queue count drifted" + at);
                Assert.AreEqual(home.TryGetValue(p.uid, out int h) ? h : 0, p.booked, p.def.id + " booking count drifted" + at);
                if (p.def.capacity > 0)
                {
                    Assert.LessOrEqual(p.occupants, p.Capacity, p.def.id + " over capacity" + at);
                    Assert.LessOrEqual(p.booked, p.Capacity, p.def.id + " overbooked" + at);
                }
                Assert.IsTrue(Finite(p.cleanliness) && p.cleanliness >= 0f && p.cleanliness <= 1f, p.def.id + " cleanliness" + at);
                Assert.IsTrue(Finite(p.incomeTotal) && p.incomeTotal >= 0f, p.def.id + " income" + at);
            }

            Economy eco = Sim.Economy;
            Assert.IsTrue(!double.IsNaN(eco.Money) && !double.IsInfinity(eco.Money), "money is not finite" + at);
            Assert.IsTrue(Finite(eco.NetRate), "net rate is not finite" + at);
            for (int k = 0; k < Ledger.IncomeCount; k++) Assert.IsTrue(Finite(eco.IncomeToday[k]) && eco.IncomeToday[k] >= 0f, "income ledger" + at);
            Assert.IsTrue(Finite(Sim.Progress.Rating) && Sim.Progress.Rating >= 0f && Sim.Progress.Rating <= 5f, "rating out of range" + at);

            if (strictPopulation)
            {
                int seats = 8;
                foreach (ShipDef s in Data.Ships) seats = Mathf.Max(seats, s.seats);
                Assert.LessOrEqual(t.Population, PeakTarget + seats * Mathf.Max(1, World.Ports.Count) + 12, "population ran away from demand" + at);
            }
        }
    }
}
