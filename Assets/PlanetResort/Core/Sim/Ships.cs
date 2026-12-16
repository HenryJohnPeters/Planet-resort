using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlanetResort.Core
{
    public static class ShipPhase { public const byte Approach = 0, Landed = 1, Depart = 2; }

    public sealed class Ship
    {
        public int id;
        public ShipDef def;
        public int defIndex;
        public int portUid;
        public Vector3 padDir;
        public float padHeight;
        public byte phase;
        /// <summary>0..1 progress through the current phase.</summary>
        public float t;
        public int toUnload, unloaded, boarded;
        public bool carriesVip;
        internal float timer, dwell;
        internal int groupLeader = -1, groupLeft;
    }

    public static class Reviews
    {
        /// <summary>Scores a departing guest's holiday and, when asked, writes it up in their own words.</summary>
        public static Review Write(ResortSim sim, TouristSim t, int i, bool withText, ref Rng rng)
        {
            GameData data = sim.Data;
            int stars = Mathf.Clamp(Mathf.RoundToInt(1f + t.Happy[i] / 25f), 1, 5);
            var r = new Review { stars = stars, day = sim.Clock.Day };
            if (!withText || data.Reviews.Length == 0) return r;

            uint exp = t.Experience[i];
            ReviewTemplate pick = null, generic = null; int seen = 0, seenGeneric = 0;
            foreach (ReviewTemplate tpl in data.Reviews)
            {
                if (tpl.lines == null || tpl.lines.Length == 0 || stars < tpl.minStars || stars > tpl.maxStars) continue;
                if (tpl.tag == "generic" || string.IsNullOrEmpty(tpl.tag)) { if (rng.Range(0, ++seenGeneric) == 0) generic = tpl; continue; }
                int th = data.ThoughtIndex(tpl.tag);
                if (th < 0 || th >= 32 || (exp & (1u << th)) == 0) continue;
                if (rng.Range(0, ++seen) == 0) pick = tpl; // reservoir sample
            }
            if (pick == null || (generic != null && rng.Chance(0.2f))) pick = generic ?? pick;
            if (pick == null) return r;

            SpeciesDef sp = data.Species.Length > 0 ? data.Species[t.Species[i]] : null;
            string building = t.Fav[i] >= 0 ? data.Buildings[t.Fav[i]].name : "the scenery";
            int partner = t.Partner[i];
            string text = rng.Pick(pick.lines)
                .Replace("{planet}", sim.Planet.name)
                .Replace("{building}", building)
                .Replace("{species}", sp != null ? sp.name : "guest")
                .Replace("{partner}", partner >= 0 && t.State[partner] != TState.Free ? t.NameOf(partner) : "a stranger");
            r.text = text; r.author = t.NameOf(i); r.species = sp != null ? sp.name : "";
            return r;
        }
    }

    /// <summary>
    /// Decides how many guests want to come, and flies them in and out. Ships are real objects with phases
    /// so the view can show them descending, unloading passenger by passenger, and leaving.
    /// </summary>
    public sealed class ShipSim
    {
        public const float ApproachTime = 9f, DepartTime = 8f, UnloadPerSecond = 3f, BoardPerSecond = 4f;

        public readonly List<Ship> Ships = new List<Ship>();
        /// <summary>Guests in orbit waiting for a seat down.</summary>
        public float Pending;
        public float ArrivalRate;
        public int TargetPopulation;
        public int VipQueued;
        /// <summary>Guests at the pads waiting to fly home, and how long the longest of them has waited (s).</summary>
        public int WaitingTotal;
        public float LongestWait;
        /// <summary>Share of beds the resort can currently fill, 0..1.</summary>
        public float Occupancy;
        /// <summary>Guests who would come if there were a bed for every one of them.</summary>
        public float Demand;
        /// <summary>A few curious day-trippers turn up before the first room is built, so a new planet is not deserted.</summary>
        public const int DayTrippers = 6;

        /// <summary>How many holidaymakers have heard of a resort of this level. Grows with every level-up.</summary>
        public static float MarketSize(int level) => 20f + 0.95f * Mathf.Pow(Mathf.Max(1, level), 2.6f);

        /// <summary>
        /// Guests who want to visit. An unreviewed resort trades on curiosity; after that one star keeps 40% of
        /// the market interested, 4.2 stars all of it, and five stars a little more. Adverts and popular
        /// packages multiply it. Sandbox planets have no limit.
        /// </summary>
        /// <param name="rating">Average review in stars, or a negative value when there are no reviews yet.</param>
        /// <summary>Average price multiplier across everything that charges guests (0.7 cheap .. 1.45 premium).</summary>
        public float PriceLevel = 1f;

        public static float AveragePriceLevel(World w)
        {
            float sum = 0f; int n = 0;
            foreach (Placed p in w.Items) if (p.def.price > 0) { sum += Placed.PriceMultiplier(p.priceTier); n++; }
            return n == 0 ? 1f : sum / n;
        }

        /// <summary>
        /// Word gets around about prices: a cheap resort draws about 1.7 times the interest, a premium one a little
        /// over half. Premium therefore pays when a resort is clearly overbooked and hurts when it is not.
        /// </summary>
        public static float PriceAppeal(float priceLevel) => Mathf.Pow(1f / Mathf.Clamp(priceLevel, 0.5f, 2f), 1.5f);

        public static float DemandFor(int level, float rating, float adBoost, float packageDemand, bool sandbox = false)
        {
            if (sandbox) return 1e9f;
            float reputation = rating < 0f ? 0.85f : 0.4f + 0.75f * Mathf.Clamp01((rating - 1f) / 4f);
            return MarketSize(level) * reputation * (1f + Mathf.Max(0f, adBoost)) * Mathf.Max(0.1f, packageDemand);
        }

        /// <summary>Beds that sell: nearly all of them while demand clearly exceeds supply, about the demand itself when it does not.</summary>
        public static int Bookings(int beds, float demand)
        {
            if (beds <= 0 || demand <= 0f) return 0;
            // Smooth minimum of demand and beds: half the interest fills about half the rooms, matching interest
            // fills about 80%, and double the interest all but fills the place. Sharp enough that advertising
            // visibly fills spare rooms, soft enough that an overbuilt resort still has empty ones.
            float d = demand / beds;
            float occupancy = d / Mathf.Pow(1f + d * d * d, 1f / 3f);
            return Mathf.Min(beds, Mathf.RoundToInt(beds * occupancy));
        }

        public event Action<Ship> Arriving, Landed, Departing, Gone;
        public event Action<int> VipLanded; // tourist index

        readonly ResortSim sim;
        readonly Dictionary<int, float> portCooldown = new Dictionary<int, float>();
        readonly Dictionary<int, int> waiting = new Dictionary<int, int>();
        /// <summary>Guests waiting at or walking to each port (refreshed every second, topped up as guests choose).</summary>
        readonly Dictionary<int, int> load = new Dictionary<int, int>();

        public int LoadAt(int portUid) => load.TryGetValue(portUid, out int n) ? n : 0;

        /// <summary>Counts a guest who has just chosen this port, so others deciding in the same second see the queue grow.</summary>
        public void NoteHeading(int portUid) => load[portUid] = LoadAt(portUid) + 1;
        float scanTimer;
        int nextId = 1;
        Rng rng;

        public ShipSim(ResortSim sim, uint seed) { this.sim = sim; rng = new Rng(seed); }

        public void Tick(float dt)
        {
            World w = sim.World;
            TouristSim t = sim.Tourists;

            // Demand: how many guests want to come is set by how famous the resort is (its level), what the
            // reviews say, advertising and the package on sale. Bookings then follow the beds on offer with
            // diminishing returns, so a small resort fills up while an overbuilt one has rooms standing empty
            // until its reputation catches up. Never more guests than beds: everyone needs somewhere to sleep.
            int beds = 0;
            foreach (Placed s in w.Stays) beds += s.Capacity;
            PackageDef pkg = sim.Package;
            PriceLevel = AveragePriceLevel(w);
            Demand = DemandFor(sim.Progress.Level, sim.Progress.RatingCount == 0 ? -1f : sim.Progress.Rating, sim.AdBoost, pkg != null ? pkg.demand : 1f, sim.Sandbox)
                * PriceAppeal(PriceLevel);
            TargetPopulation = w.Ports.Count == 0 ? 0 : beds == 0 ? DayTrippers : Mathf.Max(Mathf.Min(beds, DayTrippers), Bookings(beds, Demand));
            Occupancy = beds > 0 ? Mathf.Clamp01(TargetPopulation / (float)beds) : 0f;
            float maxRate = (0.12f + 0.55f * sim.Progress.Rating01) * (1f + sim.AdBoost) * (pkg != null ? pkg.demand : 1f) * (1f + 0.5f * Mathf.Max(0, w.Ports.Count - 1));
            float want = TargetPopulation - t.Population - Pending;
            ArrivalRate = Mathf.Clamp(want / 45f, 0f, maxRate);
            Pending += ArrivalRate * dt;

            // Count guests waiting at each port (cheap periodic scan).
            scanTimer -= dt;
            if (scanTimer <= 0f)
            {
                scanTimer = 1f;
                waiting.Clear(); load.Clear();
                float longest = 0f; int total = 0;
                for (int i = 0; i < t.HighWater; i++)
                {
                    byte st = t.State[i];
                    if (st == TState.Leave && t.Dest[i] >= 0) load[t.Dest[i]] = (load.TryGetValue(t.Dest[i], out int l) ? l : 0) + 1;
                    if (st != TState.Wait) continue;
                    total++;
                    if (t.Timer[i] > longest) longest = t.Timer[i];
                    if (t.Dest[i] >= 0)
                    {
                        waiting[t.Dest[i]] = (waiting.TryGetValue(t.Dest[i], out int c) ? c : 0) + 1;
                        load[t.Dest[i]] = (load.TryGetValue(t.Dest[i], out int l2) ? l2 : 0) + 1;
                    }
                }
                LongestWait = longest; WaitingTotal = total;
            }

            // Dispatch.
            foreach (Placed port in w.Ports)
            {
                if (HasShip(port.uid)) continue;
                float cd = portCooldown.TryGetValue(port.uid, out float c) ? c - dt : 0f;
                portCooldown[port.uid] = cd;
                if (cd > 0f) continue;
                ShipDef def = PickShip(port, out int defIndex);
                if (def == null) continue;
                int queued = waiting.TryGetValue(port.uid, out int q) ? q : 0;
                bool arrivals = Pending >= Mathf.Min(4f, def.seats * 0.5f) || (VipQueued > 0);
                if (!arrivals && queued == 0) continue;
                int n = Mathf.Min(def.seats, Mathf.FloorToInt(Pending));
                Pending -= n;
                var ship = new Ship
                {
                    id = nextId++, def = def, defIndex = defIndex, portUid = port.uid, padDir = port.dir, padHeight = port.baseHeight,
                    phase = ShipPhase.Approach, toUnload = n
                };
                if (VipQueued > 0) { ship.carriesVip = true; VipQueued--; }
                Ships.Add(ship);
                Arriving?.Invoke(ship);
            }

            for (int s = Ships.Count - 1; s >= 0; s--) TickShip(Ships[s], dt);
        }

        bool HasShip(int portUid)
        {
            foreach (Ship s in Ships) if (s.portUid == portUid) return true;
            return false;
        }

        ShipDef PickShip(Placed port, out int index)
        {
            index = -1; ShipDef best = null;
            ShipDef[] ships = sim.Data.Ships;
            int maxSeats = port.Capacity > 0 ? port.Capacity : 8;
            // Largest unlocked ship the pad can take; failing that, the smallest unlocked ship.
            for (int i = 0; i < ships.Length; i++)
            {
                ShipDef d = ships[i];
                if (!sim.Progress.Unlocked(d.unlock, sim.Economy.Sandbox)) continue;
                bool fits = d.seats <= maxSeats, bestFits = best != null && best.seats <= maxSeats;
                bool better = best == null || (fits && !bestFits) || (fits == bestFits && (fits ? d.seats > best.seats : d.seats < best.seats));
                if (better) { best = d; index = i; }
            }
            return best;
        }

        void TickShip(Ship ship, float dt)
        {
            World w = sim.World;
            TouristSim t = sim.Tourists;
            Placed port = w.Get(ship.portUid);
            switch (ship.phase)
            {
                case ShipPhase.Approach:
                    if (port == null) { ship.phase = ShipPhase.Depart; ship.t = 0.5f; Pending += ship.toUnload; ship.toUnload = 0; break; }
                    ship.padDir = port.dir; ship.padHeight = port.baseHeight;
                    ship.t += dt / ApproachTime;
                    if (ship.t >= 1f) { ship.t = 0f; ship.phase = ShipPhase.Landed; Landed?.Invoke(ship); }
                    break;

                case ShipPhase.Landed:
                    ship.dwell += dt;
                    if (port == null) { ship.phase = ShipPhase.Depart; ship.t = 0f; Departing?.Invoke(ship); break; }
                    ship.timer += dt;
                    if (ship.unloaded < ship.toUnload || ship.carriesVip)
                    {
                        while (ship.timer >= 1f / UnloadPerSecond && (ship.unloaded < ship.toUnload || ship.carriesVip))
                        {
                            ship.timer -= 1f / UnloadPerSecond;
                            Unload(ship, port);
                        }
                    }
                    else
                    {
                        bool anyone = false;
                        while (ship.timer >= 1f / BoardPerSecond && ship.boarded < ship.def.seats)
                        {
                            ship.timer -= 1f / BoardPerSecond;
                            int who = FindWaiting(port.uid);
                            if (who < 0) break;
                            anyone = true;
                            t.Depart(who);
                            ship.boarded++;
                        }
                        if (!anyone && ship.timer > 1f) ship.timer = 1f;
                        bool full = ship.boarded >= ship.def.seats;
                        if (ship.dwell > 5f && (full || FindWaiting(port.uid) < 0))
                        {
                            ship.phase = ShipPhase.Depart; ship.t = 0f;
                            portCooldown[port.uid] = 4f;
                            Departing?.Invoke(ship);
                        }
                    }
                    break;

                case ShipPhase.Depart:
                    ship.t += dt / DepartTime;
                    if (ship.t >= 1f) { Ships.Remove(ship); Gone?.Invoke(ship); }
                    break;
            }
        }

        int FindWaiting(int portUid)
        {
            TouristSim t = sim.Tourists;
            for (int i = 0; i < t.HighWater; i++)
                if (t.State[i] == TState.Wait && t.Dest[i] == portUid) return i;
            return -1;
        }

        void Unload(Ship ship, Placed port)
        {
            TouristSim t = sim.Tourists;
            PackageDef pkg = sim.Package;
            int trait = sim.Data.Traits.Length > 0 ? rng.Range(0, sim.Data.Traits.Length) : 0;
            if (ship.carriesVip)
            {
                ship.carriesVip = false;
                int vip = t.Spawn(port.entranceDir, sim.PickSpecies(ref rng), trait, pkg, -1, true);
                if (vip >= 0) VipLanded?.Invoke(vip);
                return;
            }
            // Guests travel in little groups that stay together.
            int leader = -1;
            if (ship.groupLeft > 0 && ship.groupLeader >= 0 && t.State[ship.groupLeader] != TState.Free) { leader = ship.groupLeader; ship.groupLeft--; }
            int species = leader >= 0 && rng.Chance(0.8f) ? t.Species[leader] : sim.PickSpecies(ref rng);
            int i = t.Spawn(port.entranceDir, species, trait, pkg, leader);
            ship.unloaded++;
            if (pkg != null && pkg.fare > 0) sim.Economy.Earn(pkg.fare, Ledger.Fares, port.dir, true);
            if (leader < 0 && i >= 0)
            {
                ship.groupLeader = i;
                float roll = rng.Value;
                ship.groupLeft = roll < 0.35f ? 0 : roll < 0.7f ? 1 : roll < 0.9f ? 2 : 3;
            }
        }
    }
}
