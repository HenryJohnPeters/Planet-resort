using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlanetResort.Core
{
    public sealed class ActiveEvent
    {
        public EventDef def;
        public float timeLeft;
        public bool awaitingChoice;
        public int vip = -1, vipId;
        public string vipName;
        public int escapeesTotal;
        public Vector3 where;
        public bool located;
    }

    public sealed class Escapee
    {
        public Vector3 pos, heading;
        public bool caught;
        public uint seed;
        public float turn;
    }

    public sealed class EventOutcome
    {
        public EventDef def;
        public string text;
        public int money;
        public float rep, happy;
        public bool good;
        /// <summary>Nobody answered in time, so the last ("ignore it") option was taken automatically.</summary>
        public bool auto;
    }

    /// <summary>
    /// Fires occasional story events appropriate to the current resort: celebrity visits, weddings going
    /// wrong, escaped animals, absurd complaints. Most are a quick two-way choice; a few play out live.
    /// </summary>
    public sealed class EventDirector
    {
        public ActiveEvent Current;
        public readonly List<Escapee> Escapees = new List<Escapee>();
        /// <summary>Seconds of meteor shower remaining (purely a spectacle the view can draw).</summary>
        public float MeteorShower;
        public float Cooldown = 150f;

        public event Action<ActiveEvent> Started;
        public event Action<EventOutcome> Resolved;
        /// <summary>The player caught one of the runaways.</summary>
        public event Action AnimalCaught;

        readonly ResortSim sim;
        Rng rng;
        string lastId;

        public EventDirector(ResortSim sim, uint seed) { this.sim = sim; rng = new Rng(seed); }

        public int EscapeesLeft { get { int n = 0; foreach (Escapee e in Escapees) if (!e.caught) n++; return n; } }

        public void Tick(float dt)
        {
            if (MeteorShower > 0f) MeteorShower -= dt;
            TickEscapees(dt);
            if (Current != null) { TickCurrent(dt); return; }
            Cooldown -= dt;
            if (Cooldown > 0f) return;
            Cooldown = rng.Range(140f, 260f);
            EventDef def = PickEvent();
            if (def != null) Start(def);
        }

        EventDef PickEvent()
        {
            float total = 0f;
            EventDef pick = null;
            foreach (EventDef e in sim.Data.Events)
            {
                if (e.id == lastId || !Eligible(e)) continue;
                total += Mathf.Max(0.01f, e.weight);
                if (rng.Value * total < Mathf.Max(0.01f, e.weight)) pick = e;
            }
            return pick;
        }

        public bool Eligible(EventDef e)
        {
            if (sim.Progress.Level < e.unlock) return false;
            if (sim.Tourists.Population < e.minGuests) return false;
            if (!string.IsNullOrEmpty(e.needsCat) && sim.World.CountOf(e.needsCat) == 0) return false;
            if (e.kind == "celebrity" && sim.World.Ports.Count == 0) return false;
            if ((e.kind == "choice" || e.kind == "wedding" || e.kind == "escape" || e.kind == "inspector") && (e.choices == null || e.choices.Length < 2)) return false;
            return true;
        }

        /// <summary>Starts a specific event (also used by tests and the debug menu).</summary>
        public void Start(EventDef def)
        {
            lastId = def.id;
            var a = new ActiveEvent { def = def, timeLeft = Mathf.Max(10f, def.duration) };
            Current = a;
            switch (def.kind)
            {
                case "celebrity":
                    sim.Ships.VipQueued++;
                    break;
                case "escape":
                    SpawnEscapees(a);
                    break;
                case "meteor":
                    MeteorShower = a.timeLeft;
                    for (int i = 0; i < sim.Tourists.HighWater; i++)
                        if (sim.Tourists.State[i] != TState.Free) sim.Tourists.Happy[i] = Mathf.Min(100f, sim.Tourists.Happy[i] + 4f);
                    break;
                case "weather":
                    break;
                case "inspector":
                    break;
                default:
                    a.awaitingChoice = true;
                    break;
            }
            if (!string.IsNullOrEmpty(def.needsCat))
            {
                foreach (Placed p in sim.World.Items) if (p.def.cat == def.needsCat) { a.where = p.dir; a.located = true; break; }
            }
            if (!string.IsNullOrEmpty(def.radio)) sim.Radio.Say(def.radio, def.title);
            Started?.Invoke(a);
        }

        void TickCurrent(float dt)
        {
            ActiveEvent a = Current;
            a.timeLeft -= dt;
            TouristSim t = sim.Tourists;
            switch (a.def.kind)
            {
                case "celebrity":
                    if (a.vip >= 0 && !t.Alive(a.vip, a.vipId)) { FinishCelebrity(a, 50f); return; }
                    if (a.timeLeft <= 0f) FinishCelebrity(a, a.vip >= 0 ? t.Happy[a.vip] : 40f);
                    break;
                case "escape":
                    if (EscapeesLeft == 0) Finish(a, 0, false);
                    else if (a.timeLeft <= 0f) { Escapees.Clear(); Finish(a, 1, false); }
                    break;
                case "inspector":
                    if (a.timeLeft <= a.def.duration - 6f || a.timeLeft <= 0f)
                    {
                        float clean = 0f; int n = 0;
                        foreach (Placed p in sim.World.Items) if (!p.def.IsDeco) { clean += p.cleanliness; n++; }
                        Finish(a, n == 0 || clean / n >= 0.55f ? 0 : 1, false);
                    }
                    break;
                case "meteor":
                case "weather":
                    if (a.timeLeft <= 0f) { Current = null; }
                    break;
                default:
                    if (a.timeLeft <= 0f) Resolve(a.def.choices.Length - 1, true); // ignoring it is always the last option
                    break;
            }
        }

        public void NotifyVipLanded(int index)
        {
            if (Current == null || Current.def.kind != "celebrity") return;
            Current.vip = index; Current.vipId = sim.Tourists.Id[index]; Current.vipName = sim.Tourists.NameOf(index);
            Current.timeLeft = Mathf.Max(Current.timeLeft, 90f);
        }

        void FinishCelebrity(ActiveEvent a, float happiness)
        {
            EventChoice[] c = a.def.choices;
            bool good = happiness >= 62f;
            if (c != null && c.Length >= 2) Apply(a, good ? c[0] : c[1], false, good);
            else Apply(a, new EventChoice { result = good ? "They loved it." : "They were unimpressed.", rep = good ? 6 : -3 }, false, good);
            if (a.vip >= 0 && sim.Tourists.Alive(a.vip, a.vipId)) sim.Tourists.Stay[a.vip] = 0f;
        }

        /// <summary>The player's answer to a choice event.</summary>
        public void Choose(int index) => Resolve(index, false);

        void Resolve(int index, bool auto)
        {
            ActiveEvent a = Current;
            if (a == null || a.def.choices == null || a.def.choices.Length == 0) { Current = null; return; }
            Finish(a, Mathf.Clamp(index, 0, a.def.choices.Length - 1), true, auto);
        }

        void Finish(ActiveEvent a, int choice, bool allowRisk, bool auto = false)
        {
            EventChoice c = a.def.choices[choice];
            bool backfired = allowRisk && c.risk > 0f && rng.Chance(c.risk);
            Apply(a, c, backfired, !backfired && c.rep >= 0f && c.happy >= 0f, auto);
        }

        void Apply(ActiveEvent a, EventChoice c, bool alt, bool good, bool auto = false)
        {
            int money = alt ? c.altMoney : c.money;
            float rep = alt ? c.altRep : c.rep, happy = alt ? c.altHappy : c.happy;
            string text = alt && !string.IsNullOrEmpty(c.altResult) ? c.altResult : c.result;
            if (a.vipName != null && text != null) text = text.Replace("{vip}", a.vipName);
            if (money > 0) sim.Economy.Earn(money, Ledger.Other);
            else if (money < 0) sim.Economy.Spend(-money, Ledger.Misc);
            if (rep != 0f)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(rep)));
                for (int i = 0; i < n; i++) sim.Progress.AddReview(new Review { stars = rep > 0f ? 5 : 1, day = sim.Clock.Day });
            }
            if (happy != 0f)
            {
                TouristSim t = sim.Tourists;
                for (int i = 0; i < t.HighWater; i++)
                    if (t.State[i] != TState.Free) t.Happy[i] = Mathf.Clamp(t.Happy[i] + happy, 0f, 100f);
            }
            Current = null;
            Resolved?.Invoke(new EventOutcome { def = a.def, text = text, money = money, rep = rep, happy = happy, good = good && !alt, auto = auto });
        }

        // ------------------------------------------------------------------ escaped animals

        void SpawnEscapees(ActiveEvent a)
        {
            Escapees.Clear();
            Vector3 origin = sim.ResortCentre;
            foreach (Placed p in sim.World.Items) if (p.def.cat == a.def.needsCat) { origin = p.entranceDir; break; }
            int n = rng.Range(4, 8);
            for (int i = 0; i < n; i++)
            {
                SphereMath.Basis(origin, out Vector3 e, out Vector3 north);
                float ang = rng.Range(0f, Mathf.PI * 2f);
                Vector3 h = e * Mathf.Cos(ang) + north * Mathf.Sin(ang);
                Escapees.Add(new Escapee { pos = (origin + h * (rng.Range(0.3f, 1.2f) / sim.World.Radius)).normalized, heading = h, seed = rng.Next() });
            }
            a.escapeesTotal = n; a.where = origin; a.located = true;
        }

        void TickEscapees(float dt)
        {
            if (Escapees.Count == 0) return;
            float R = sim.World.Radius;
            GeoGrid grid = sim.World.Terrain.Grid;
            foreach (Escapee e in Escapees)
            {
                if (e.caught) continue;
                e.turn -= dt;
                if (e.turn <= 0f)
                {
                    e.turn = rng.Range(0.6f, 2.2f);
                    e.heading = SphereMath.Rotate(e.heading, e.pos, rng.Range(-1.6f, 1.6f));
                }
                Vector3 axis = Vector3.Cross(e.pos, e.heading).normalized;
                Vector3 next = SphereMath.Rotate(e.pos, axis, 1.6f * dt / R).normalized;
                int v = grid.Nearest(next);
                if (!sim.World.Nav.Walkable(v) || sim.World.Terrain.Height[v] < -0.2f)
                {
                    e.heading = -e.heading; e.turn = 1f;
                    continue;
                }
                e.heading = SphereMath.Rotate(e.heading, axis, 1.6f * dt / R);
                e.heading = (e.heading - next * Vector3.Dot(e.heading, next)).normalized;
                e.pos = next;
            }
        }

        /// <summary>Player tapped near a runaway. Returns true if one was caught.</summary>
        public bool Catch(Vector3 dir, float units)
        {
            float best = Mathf.Cos(units / sim.World.Radius); Escapee pick = null;
            foreach (Escapee e in Escapees)
            {
                if (e.caught) continue;
                float d = Vector3.Dot(e.pos, dir);
                if (d > best) { best = d; pick = e; }
            }
            if (pick == null) return false;
            pick.caught = true;
            if (EscapeesLeft == 0) Escapees.Clear();
            AnimalCaught?.Invoke();
            return true;
        }
    }

    /// <summary>
    /// The resort's radio station. Systems report what just happened and the DJ turns it into a line of
    /// patter, rate-limited so the commentary stays a treat rather than a nag.
    /// </summary>
    public sealed class RadioDJ
    {
        public event Action<string> Announce;
        public string Last { get; private set; }
        public float Gap = 11f;

        readonly ResortSim sim;
        readonly Queue<string> queue = new Queue<string>();
        readonly Dictionary<string, double> lastSaid = new Dictionary<string, double>();
        float cooldown = 4f, idle = 50f;
        Rng rng;

        public RadioDJ(ResortSim sim, uint seed) { this.sim = sim; rng = new Rng(seed); }

        /// <summary>Queues a line for a trigger key if one exists and it has not been used very recently.</summary>
        public bool Say(string key, string a = null, string b = null, float minInterval = 60f)
        {
            RadioLine line = sim.Data.RadioFor(key);
            if (line == null || line.lines == null || line.lines.Length == 0) return false;
            double now = sim.Clock.Time;
            if (lastSaid.TryGetValue(key, out double when) && now - when < minInterval) return false;
            if (queue.Count >= 3) return false;
            lastSaid[key] = now;
            queue.Enqueue(Format(rng.Pick(line.lines), a, b));
            return true;
        }

        string Format(string s, string a, string b)
        {
            if (s.IndexOf('{') < 0) return s;
            return s.Replace("{0}", a ?? "").Replace("{1}", b ?? "")
                .Replace("{planet}", sim.Planet.name)
                .Replace("{guests}", sim.Tourists.Population.ToString())
                .Replace("{money}", Economy.Format(sim.Economy.Money))
                .Replace("{rating}", sim.Progress.Rating.ToString("0.0"))
                .Replace("{level}", sim.Progress.Level.ToString())
                .Replace("{happy}", Mathf.RoundToInt(sim.Tourists.AvgHappy).ToString())
                .Replace("{time}", GameClock.FormatHour(sim.Clock.LocalHour(sim.ResortCentre)));
        }

        public void Tick(float dt)
        {
            cooldown -= dt; idle -= dt;
            if (idle <= 0f)
            {
                idle = rng.Range(55f, 95f);
                if (queue.Count == 0) Say(IdleKey(), null, null, 20f);
            }
            if (cooldown > 0f || queue.Count == 0) return;
            cooldown = Gap;
            Last = queue.Dequeue();
            Announce?.Invoke(Last);
        }

        string IdleKey()
        {
            TouristSim t = sim.Tourists;
            if (t.Population == 0) return "idle.empty";
            if (sim.Weather.RainAt(sim.ResortCentre) > 0.3f && rng.Chance(0.6f)) return sim.Weather.IdleKey;
            // Somewhere always hot or always freezing gets talked about even on a clear day.
            if (!string.IsNullOrEmpty(sim.Climate.mood) && rng.Chance(0.2f)) return "idle." + sim.Climate.mood;
            if (t.AvgHappy < 42f && rng.Chance(0.6f)) return "idle.unhappy";
            if (sim.Clock.IsNight(sim.ResortCentre) && rng.Chance(0.5f)) return "idle.night";
            if (t.Swimming > 5 && rng.Chance(0.3f)) return "idle.swim";
            if (t.AvgHappy > 78f && rng.Chance(0.4f)) return "idle.happy";
            return "idle";
        }
    }

    public sealed class Alert
    {
        /// <summary>icon is a Material Icons name, like every other icon field in the content.</summary>
        public string id, title, body, icon;
        /// <summary>Build-menu category that fixes the problem, if any.</summary>
        public string buildCat;
        /// <summary>Building to fly the camera to, if any.</summary>
        public int focusUid;
        /// <summary>"staff", "prices", "finance" or "ads" to open the matching management tab.</summary>
        public string manage;
        public int severity;
    }

    /// <summary>Turns simulation pressure into a short list of problems, each with a one-tap fix.</summary>
    public sealed class AlertCenter
    {
        public readonly List<Alert> Active = new List<Alert>();
        public event Action Changed;
        float timer;
        string signature = "";

        /// <summary>Fallback build tab per need, for content with nothing that serves it.</summary>
        static readonly string[] NeedCat = { "food", "ride", "stay", "spa", "shop" };
        static readonly string[] NeedIcon = { "restaurant", "attractions", "hotel", "spa", "shopping_bag" };
        static readonly string[] NeedTitle = { "Guests are hungry", "Guests are bored", "Nowhere to sleep", "Guests are frazzled", "Guests want souvenirs" };
        static readonly string[] NeedBody =
        {
            "People keep looking for food and finding none. Build somewhere to eat.",
            "There is not enough to do. Add an attraction or two.",
            "Guests have no beds. Build some accommodation.",
            "Everyone needs to unwind. A pool or spa would help.",
            "Wallets are out but there is nothing to buy. Open a shop."
        };

        public void Tick(ResortSim sim, float dt)
        {
            timer -= dt;
            if (timer > 0f) return;
            timer = 3f;
            Active.Clear();
            World w = sim.World; TouristSim t = sim.Tourists;

            if (w.Ports.Count == 0)
                Active.Add(new Alert { id = "port", title = "No way in", body = "Build a landing pad so ships can bring guests.", icon = "rocket_launch", buildCat = "port", severity = 2 });
            if (sim.Economy.Money < 0)
                Active.Add(new Alert { id = "debt", title = "In the red", body = "Running costs are beating your income. Build what guests keep asking for, or sell something you can spare: demolishing refunds part of its price.", icon = "account_balance", manage = "finance", severity = 2 });
            for (int k = 0; k < Need.Count; k++)
            {
                bool none = w.ByNeed[k].Count == 0 && t.Population > 0;
                if (t.Missing[k] > 2.5f || (none && t.AvgNeeds[k] < 45f))
                    Active.Add(new Alert { id = "need" + k, title = NeedTitle[k], body = NeedBody[k], icon = NeedIcon[k], buildCat = CategoryFor(sim, k), severity = 1 });
            }
            if (w.Ports.Count > 0 && sim.Ships.LongestWait > 90f && sim.Ships.WaitingTotal >= 6)
                Active.Add(new Alert { id = "departures", title = "Long wait for a ship home", body = sim.Ships.WaitingTotal + " guests are queueing at the pads to leave. Another landing pad or a bigger spaceport would get them home.", icon = "flight_takeoff", buildCat = "port", severity = 1 });
            if (t.QueuePressure > 4f)
            {
                Placed worst = null; int q = 0;
                foreach (Placed p in w.Items) if (p.queue > q) { q = p.queue; worst = p; }
                Active.Add(new Alert
                {
                    id = "queue", title = "Long queues", icon = "groups", severity = 1, focusUid = worst != null ? worst.uid : 0, buildCat = worst != null ? worst.def.cat : null,
                    body = worst != null ? worst.def.name + " is packed. Upgrade it or build another." : "Popular places are full. Add capacity."
                });
            }
            if (t.PricePressure > 5f)
                Active.Add(new Alert { id = "prices", title = "Grumbles about prices", body = "Guests keep running out of money. Lower some prices, or sell a holiday package that brings bigger spenders.", icon = "sell", manage = "prices", severity = 0 });
            float clean = 0f; int n = 0;
            foreach (Placed p in w.Items) if (!p.def.IsDeco && p.def.capacity > 0) { clean += p.cleanliness; n++; }
            if (n > 0 && clean / n < 0.4f)
                Active.Add(new Alert { id = "dirty", title = "It is getting grubby", body = "Your staff cannot keep up. Raise the staffing level.", icon = "cleaning_services", manage = "staff", severity = 1 });
            // Plenty of rooms, not enough bookings: more beds will not help, a bigger name will.
            if (!sim.Sandbox && w.Ports.Count > 0 && sim.Ships.Occupancy < 0.6f && sim.Ships.TargetPopulation >= 20)
                Active.Add(new Alert { id = "market", title = "Beds going spare", body = "More rooms than bookings. Level up, earn better reviews or advertise to reach more holidaymakers.", icon = "campaign", manage = "ads", severity = 0 });
            if (t.Population > 10 && t.AvgHappy < 40f)
                Active.Add(new Alert { id = "unhappy", title = "Unhappy guests", body = "Morale is low. Tap a guest to see what is bothering them.", icon = "sentiment_dissatisfied", severity = 1 });

            string sig = "";
            foreach (Alert a in Active) sig += a.id + ";";
            if (sig != signature) { signature = sig; Changed?.Invoke(); }
        }

        /// <summary>
        /// The build tab that fixes a missing need: the category of the cheapest building the player can build now
        /// that serves it, preferring venues that work all day (a night venue is a poor answer to daytime boredom).
        /// With nothing unlocked yet, the tab of whatever unlocks first, so the button never opens on nothing useful.
        /// </summary>
        public static string CategoryFor(ResortSim sim, int need)
        {
            if (need < 0 || need >= Need.Count) return null;
            BuildingDef best = null;
            foreach (BuildingDef d in sim.Data.Buildings)
            {
                if (d.wild || d.IsDeco || d.IsPort || d.needIndex != need || d.capacity <= 0 || d.IsStay != (need == Need.Rest) || !sim.Offers(d)) continue;
                if (best == null || Better(sim, d, best)) best = d;
            }
            return best != null ? best.cat : NeedCat[need];
        }

        static bool Better(ResortSim sim, BuildingDef a, BuildingDef b)
        {
            bool ua = sim.IsUnlocked(a), ub = sim.IsUnlocked(b);
            if (ua != ub) return ua;
            if (!ua && a.unlock != b.unlock) return a.unlock < b.unlock;
            if (a.night != b.night) return !a.night;
            if (a.cost != b.cost) return a.cost < b.cost;
            return string.CompareOrdinal(a.id, b.id) < 0;
        }
    }
}
