using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlanetResort.Core
{
    public static class TState { public const byte Free = 0, Idle = 1, Walk = 2, Queue = 3, Use = 4, Wander = 5, Leave = 6, Wait = 7; }
    public static class TAnim { public const byte Walk = 0, Idle = 1, Swim = 2, Dance = 3, Eat = 4, Sleep = 5, Relax = 6, Cheer = 7, Hidden = 255; }
    public static class TBond { public const byte None = 0, Friend = 1, Love = 2, Rival = 3; public static readonly string[] Names = { "", "New friend", "Holiday romance", "Sworn rival" }; }
    public static class TFlag { public const byte Vip = 1; }

    public sealed class TouristInfo
    {
        public int index, id;
        public string name, species, trait, traitDesc, activity, partner, bond;
        public float happy, cash, spent, stayLeft;
        public readonly float[] needs = new float[Need.Count];
        public readonly List<string> thoughts = new List<string>();
        public bool vip;
    }

    /// <summary>
    /// Every guest on the planet, stored as parallel arrays so thousands can be simulated and handed to the
    /// renderer without allocations. Movement is a flow-field lookup; decisions are rationed per tick; guests
    /// outside the camera's hemisphere are advanced at a quarter of the rate with a proportionally larger step.
    /// </summary>
    public sealed class TouristSim
    {
        public readonly int Capacity;
        /// <summary>Soft cap on individually simulated guests; arrivals beyond it join the statistical pool.</summary>
        public int SimCap;
        public int Count { get; private set; }
        /// <summary>One past the highest slot in use; iterate [0, HighWater) and skip Free.</summary>
        public int HighWater { get; private set; }
        /// <summary>Guests represented only as statistics (still pay, still review, still counted).</summary>
        public int AbstractGuests;
        public int Population => Count + AbstractGuests;

        public readonly Vector3[] Pos, Heading, Target;
        public readonly int[] Node, Dest, Home, Leader, Partner, Id, Fav;
        public readonly byte[] State, Anim, Species, Trait, Bond, Flags;
        public readonly float[] Timer, Stay, Cash, Spent, Happy, Walked, Needs;
        public readonly uint[] Seed, Experience;
        readonly int[] thoughts; readonly byte[] thoughtHead; readonly int[] leaderId; readonly float[] favScore;
        readonly int[] destNode; readonly Vector3[] destDir;
        /// <summary>Planet time before which a guest's next rough night costs nothing more (one per night).</summary>
        readonly double[] roughUntil;
        /// <summary>A night on a bench costs mood and a quarter of a day's holiday, once per this many seconds.</summary>
        public const float RoughNightCooldown = GameClock.DayLength * 0.5f;

        // Camera-driven level of detail.
        public Vector3 FocusDir = Vector3.up;
        public float FocusCos = -2f;

        // Aggregates, refreshed every tick.
        public float AvgHappy = 70f;
        public readonly float[] AvgNeeds = new float[Need.Count];
        /// <summary>Recent "I wanted X but there was nowhere to get it" pressure per need; decays over time.</summary>
        public readonly float[] Missing = new float[Need.Count];
        public float QueuePressure, PricePressure;
        /// <summary>
        /// A ship round trip (about 40 s) in walking distance (about 1.15 units a second): how far a guest would rather
        /// walk than wait one extra ship at a pad.
        /// </summary>
        const float PortCycleWalk = 46f;

        /// <summary>How much a building's cleanliness drops per visit; staff clean it back (see ResortSim).</summary>
        public const float DirtPerVisit = 0.03f;
        public int Sleeping, Swimming, Walking;

        public event Action<int, int> Thought;      // agent, thought index
        public event Action<int, Review> Departed;  // agent (still valid during the callback), review
        public event Action<int, int, byte> Bonded; // a, b, bond

        readonly ResortSim sim;
        readonly World world;
        readonly GeoGrid grid;
        readonly GameData data;
        readonly Stack<int> free = new Stack<int>();
        Rng rng;
        int nextId = 1, frame;
        float spendAccum, spendTime, abstractOut, abstractOwed, abstractPayTimer, abstractVisits;
        int servedAccum, departAccum;
        /// <summary>Share of the simulated crowd that leaves per second, walking to the pad and waiting included.</summary>
        public float DepartRate;
        /// <summary>Facility visits per simulated guest per second; the statistical pool earns experience at the same rate.</summary>
        public float VisitRate = 0.015f;
        readonly float[] spendByLedger = new float[Ledger.IncomeCount], ledgerShare = new float[Ledger.IncomeCount];
        /// <summary>Average spend per simulated guest per second, used to bill the statistical pool.</summary>
        public float SpendRate = 0.25f;

        /// <summary>Holiday money a guest lands with, before package and species wealth multipliers.</summary>
        public const float CashMin = 200f, CashMax = 380f;
        /// <summary>Chance per idle decision that a guest with no pressing need treats themselves to something fun anyway.</summary>
        public const float ImpulseChance = 0.06f;
        /// <summary>Mood a guest settles at is a blend of their average and worst need, plus this.</summary>
        public const float BaseMood = 3f;
        /// <summary>A guest goes looking for a facility once (100 - need) x liking passes this.</summary>
        public const float Urgency = 34f;
        /// <summary>How strongly the price of a visit, as a share of the money a guest has left, counts against choosing it.</summary>
        public const float Thrift = 6f;

        // Need lost per second (food, fun, rest, relax, shop). With the urgency threshold above an average guest
        // eats a little over twice a day, enjoys about three attractions, unwinds once or twice and shops once,
        // which leaves time to stroll about and look at the scenery.
        static readonly float[] Decay = { 0.163f, 0.177f, 0.16f, 0.106f, 0.064f };
        static readonly string[] MissingThought = { "no_food", "no_fun", "no_bed", "no_relax", "no_shop" };
        static readonly string[] GreatThought = { "great_food", "great_fun", "slept_well", "great_relax", "great_shop" };
        readonly int[] thMissing = new int[Need.Count], thGreat = new int[Need.Count];
        readonly int thArrive, thQueue, thPricey, thBargain, thScenery, thRain, thCrowded, thDirty, thFriend, thLove, thRival, thCelebrity,
            thSwim, thLongWalk, thNightFun, thDistrict, thHappyBye, thSadBye, thBroke, thCold, thHeat, thStorm, thClimate;

        public TouristSim(ResortSim sim, int capacity, uint seed)
        {
            this.sim = sim; world = sim.World; grid = world.Terrain.Grid; data = sim.Data;
            Capacity = capacity; SimCap = capacity;
            rng = new Rng(seed);
            int n = capacity;
            Pos = new Vector3[n]; Heading = new Vector3[n]; Target = new Vector3[n]; destDir = new Vector3[n];
            Node = new int[n]; Dest = new int[n]; Home = new int[n]; Leader = new int[n]; Partner = new int[n]; Id = new int[n]; Fav = new int[n];
            leaderId = new int[n]; destNode = new int[n]; favScore = new float[n]; roughUntil = new double[n];
            State = new byte[n]; Anim = new byte[n]; Species = new byte[n]; Trait = new byte[n]; Bond = new byte[n]; Flags = new byte[n];
            Timer = new float[n]; Stay = new float[n]; Cash = new float[n]; Spent = new float[n]; Happy = new float[n]; Walked = new float[n];
            Needs = new float[n * Need.Count];
            Seed = new uint[n]; Experience = new uint[n];
            thoughts = new int[n * 4]; thoughtHead = new byte[n];
            for (int i = n - 1; i >= 0; i--) free.Push(i);

            for (int k = 0; k < Need.Count; k++) { thMissing[k] = data.ThoughtIndex(MissingThought[k]); thGreat[k] = data.ThoughtIndex(GreatThought[k]); }
            thArrive = data.ThoughtIndex("arrive"); thQueue = data.ThoughtIndex("queue"); thPricey = data.ThoughtIndex("pricey");
            thBargain = data.ThoughtIndex("bargain"); thScenery = data.ThoughtIndex("scenery"); thRain = data.ThoughtIndex("rain");
            thCrowded = data.ThoughtIndex("crowded"); thDirty = data.ThoughtIndex("dirty"); thFriend = data.ThoughtIndex("friend");
            thLove = data.ThoughtIndex("love"); thRival = data.ThoughtIndex("rival"); thCelebrity = data.ThoughtIndex("celebrity");
            thSwim = data.ThoughtIndex("swim"); thLongWalk = data.ThoughtIndex("long_walk"); thNightFun = data.ThoughtIndex("night_fun");
            thDistrict = data.ThoughtIndex("district"); thHappyBye = data.ThoughtIndex("leaving_happy"); thSadBye = data.ThoughtIndex("leaving_sad");
            thBroke = data.ThoughtIndex("broke");
            thCold = data.ThoughtIndex("cold"); thHeat = data.ThoughtIndex("heat"); thStorm = data.ThoughtIndex("storm");
            thClimate = string.IsNullOrEmpty(sim.Climate.mood) ? -1 : data.ThoughtIndex(sim.Climate.mood);

            world.Removed += OnBuildingRemoved;
            world.Changed += OnBuildingChanged;
        }

        // ------------------------------------------------------------------ lifecycle

        /// <summary>Adds a guest. Returns the slot index, or -1 when the guest went to the statistical pool instead.</summary>
        public int Spawn(Vector3 dir, int species, int trait, PackageDef pkg, int leader = -1, bool vip = false)
        {
            if (free.Count == 0 || (Count >= SimCap && !vip))
            {
                AbstractGuests++;
                return -1;
            }
            int i = free.Pop();
            Count++;
            if (i >= HighWater) HighWater = i + 1;
            SpeciesDef sp = data.Species.Length > 0 ? data.Species[Mathf.Clamp(species, 0, data.Species.Length - 1)] : null;
            Id[i] = nextId++;
            Seed[i] = rng.Next() | 1u;
            Pos[i] = dir.normalized; Target[i] = Pos[i];
            SphereMath.Basis(Pos[i], out _, out Vector3 north);
            Heading[i] = north;
            Node[i] = grid.Nearest(dir);
            State[i] = TState.Idle; Anim[i] = TAnim.Idle;
            Species[i] = (byte)species; Trait[i] = (byte)trait;
            Dest[i] = -1; Home[i] = -1; Partner[i] = -1; Bond[i] = TBond.None; Fav[i] = -1; favScore[i] = 0f;
            Leader[i] = leader; leaderId[i] = leader >= 0 ? Id[leader] : 0;
            Flags[i] = vip ? TFlag.Vip : (byte)0;
            Timer[i] = rng.Range(0.2f, 1.5f);
            float wealth = (pkg != null ? pkg.wealth : 1f) * (sp != null ? sp.wealth : 1f) * (vip ? 5f : 1f);
            Cash[i] = rng.Range(CashMin, CashMax) * wealth; Spent[i] = 0f;
            Stay[i] = (pkg != null ? pkg.stay : 1.5f) * GameClock.DayLength * rng.Range(0.8f, 1.2f);
            Happy[i] = 72f; Walked[i] = 0f; Experience[i] = 0u; roughUntil[i] = double.NegativeInfinity;
            int o = i * Need.Count;
            Needs[o + Need.Food] = rng.Range(55f, 85f); Needs[o + Need.Fun] = rng.Range(35f, 65f); Needs[o + Need.Rest] = rng.Range(80f, 100f);
            Needs[o + Need.Relax] = rng.Range(50f, 80f); Needs[o + Need.Shop] = rng.Range(45f, 80f);
            thoughtHead[i] = 0;
            for (int k = 0; k < 4; k++) thoughts[i * 4 + k] = -1;
            Think(i, thArrive);
            return i;
        }

        void Release(int i)
        {
            if (State[i] == TState.Free) return;
            LeaveBuilding(i);
            if (Home[i] >= 0) { Placed h = world.Get(Home[i]); if (h != null && h.booked > 0) h.booked--; }
            int p = Partner[i];
            if (p >= 0 && p < Capacity && Partner[p] == i) { Partner[p] = -1; }
            State[i] = TState.Free; Anim[i] = TAnim.Hidden;
            free.Push(i);
            Count--;
            while (HighWater > 0 && State[HighWater - 1] == TState.Free) HighWater--;
        }

        void LeaveBuilding(int i)
        {
            if (State[i] != TState.Use && State[i] != TState.Queue) return;
            Placed b = world.Get(Dest[i]);
            if (b == null) return;
            if (State[i] == TState.Use) { if (b.occupants > 0) b.occupants--; }
            else if (b.queue > 0) b.queue--;
        }

        /// <summary>Guest boards a ship (or is beamed up): files a review and frees the slot.</summary>
        public void Depart(int i)
        {
            if (State[i] == TState.Free) return;
            Think(i, Happy[i] >= 55f ? thHappyBye : thSadBye);
            departAccum++;
            Review r = Reviews.Write(sim, this, i, rng.Chance(Mathf.Max(0.12f, 12f / Mathf.Max(12, Population))), ref rng);
            Departed?.Invoke(i, r);
            sim.OnGuestDeparted(r, Spent[i]);
            Release(i);
        }

        public void RemoveAll()
        {
            for (int i = 0; i < HighWater; i++) if (State[i] != TState.Free) Release(i);
            AbstractGuests = 0;
        }

        void OnBuildingRemoved(Placed p)
        {
            for (int i = 0; i < HighWater; i++)
            {
                if (State[i] == TState.Free) continue;
                if (Home[i] == p.uid) Home[i] = -1;
                if (Dest[i] != p.uid) continue;
                if (State[i] == TState.Use) { Pos[i] = p.entranceDir; Node[i] = grid.Nearest(Pos[i], Node[i]); }
                Dest[i] = -1;
                State[i] = TState.Idle; Anim[i] = TAnim.Idle; Timer[i] = rng.Range(0.2f, 1f);
            }
        }

        /// <summary>
        /// A building was relocated (or restyled): guests on their way are pointed at the new front door, and
        /// guests visibly using it (in the pool, on the dance floor) move with it instead of being left behind.
        /// </summary>
        void OnBuildingChanged(Placed p)
        {
            for (int i = 0; i < HighWater; i++)
            {
                byte st = State[i];
                if (st == TState.Free || Dest[i] != p.uid) continue;
                if (destNode[i] == p.entranceNode && destDir[i] == p.entranceDir) continue; // not a move
                destNode[i] = p.entranceNode; destDir[i] = p.entranceDir;
                if (st == TState.Queue)
                {
                    if (p.queue > 0) p.queue--;
                    State[i] = TState.Walk; Anim[i] = TAnim.Walk;
                }
                else if (st == TState.Use || st == TState.Wait)
                {
                    bool shown = st == TState.Use && p.def.show;
                    Pos[i] = shown
                        ? SphereMath.Offset(p.dir, p.yaw, rng.Range(-0.7f, 0.7f) * p.def.HalfW, rng.Range(-0.7f, 0.7f) * p.def.HalfD, world.Radius)
                        : p.entranceDir;
                    Target[i] = Pos[i];
                    Node[i] = grid.Nearest(Pos[i], Node[i]);
                }
            }
        }

        // ------------------------------------------------------------------ simulation

        public void Tick(float dt)
        {
            frame++;
            int budget = 32 + Count / 40;
            float sumHappy = 0f; int n = 0;
            Span<float> sumNeeds = stackalloc float[Need.Count];
            int sleeping = 0, swimming = 0, walking = 0;
            float R = world.Radius;

            for (int i = 0; i < HighWater; i++)
            {
                byte st = State[i];
                if (st == TState.Free) continue;
                sumHappy += Happy[i]; n++;
                int o = i * Need.Count;
                for (int k = 0; k < Need.Count; k++) sumNeeds[k] += Needs[o + k];
                if (Anim[i] == TAnim.Sleep) sleeping++; else if (Anim[i] == TAnim.Swim) swimming++; else if (Anim[i] == TAnim.Walk) walking++;

                float step = dt;
                if (FocusCos > -1.5f && Vector3.Dot(Pos[i], FocusDir) < FocusCos && (Flags[i] & TFlag.Vip) == 0)
                {
                    if (((i + frame) & 3) != 0) continue;
                    step = dt * 4f;
                }

                // Needs and mood.
                bool isNight = sim.Clock.IsNight(Pos[i]);
                PackageDef pkg = sim.Package;
                float min = 100f, avg = 0f;
                for (int k = 0; k < Need.Count; k++)
                {
                    float rate = Decay[k] * (pkg != null && pkg.needs != null && k < pkg.needs.Length && pkg.needs[k] > 0f ? pkg.needs[k] : 1f);
                    if (k == Need.Rest) rate *= isNight ? 1.9f : 0.75f;
                    if (st == TState.Use && k == destNeed(i)) rate = 0f;
                    float v = Mathf.Max(0f, Needs[o + k] - rate * step);
                    Needs[o + k] = v; avg += v; if (v < min) min = v;
                }
                avg /= Need.Count;
                float target = avg * 0.55f + min * 0.45f + BaseMood;
                Happy[i] = Mathf.Clamp(Happy[i] + (target - Happy[i]) * 0.012f * step, 0f, 100f);
                Stay[i] -= step;

                switch (st)
                {
                    case TState.Idle:
                        Timer[i] -= step;
                        if (Timer[i] <= 0f)
                        {
                            if (budget > 0) { budget--; Decide(i, isNight); }
                            else Timer[i] = 0.2f;
                        }
                        break;
                    case TState.Walk:
                    case TState.Leave:
                        if (Move(i, step, R)) Arrive(i);
                        break;
                    case TState.Queue: TickQueue(i, step); break;
                    case TState.Use: TickUse(i, step, isNight); break;
                    case TState.Wander: TickWander(i, step, R); break;
                    case TState.Wait:
                        Timer[i] += step;
                        if (world.Ports.Count == 0 && Timer[i] > 20f) Depart(i); // no port left: beamed up
                        else if (Timer[i] > 240f) Depart(i);                      // never strand a guest forever
                        break;
                }
            }

            if (n > 0)
            {
                AvgHappy = sumHappy / n;
                for (int k = 0; k < Need.Count; k++) AvgNeeds[k] = sumNeeds[k] / n;
            }
            Sleeping = sleeping; Swimming = swimming; Walking = walking;
            float fade = Mathf.Exp(-dt / 45f);
            for (int k = 0; k < Need.Count; k++) Missing[k] *= fade;
            QueuePressure *= fade; PricePressure *= fade;
            TickAbstract(dt);
        }

        int destNeed(int i)
        {
            Placed b = world.Get(Dest[i]);
            return b != null ? b.def.needIndex : -1;
        }

        /// <summary>The statistical pool spends and departs at the rates observed in the simulated crowd.</summary>
        void TickAbstract(float dt)
        {
            spendTime += dt;
            if (spendTime > 20f)
            {
                if (Count > 20)
                {
                    SpendRate = Mathf.Lerp(SpendRate, spendAccum / spendTime / Count, 0.35f);
                    VisitRate = Mathf.Lerp(VisitRate, servedAccum / spendTime / Count, 0.35f);
                    float measured = departAccum / spendTime / Count;
                    DepartRate = DepartRate <= 0f ? measured : Mathf.Lerp(DepartRate, measured, 0.2f);
                    // Remember where the simulated crowd's money went so the pool's spending lands in the same books.
                    if (spendAccum > 0f)
                        for (int k = 0; k < ledgerShare.Length; k++) ledgerShare[k] = Mathf.Lerp(ledgerShare[k], spendByLedger[k] / spendAccum, 0.35f);
                }
                spendAccum = 0f; spendTime = 0f; servedAccum = 0; departAccum = 0;
                Array.Clear(spendByLedger, 0, spendByLedger.Length);
            }
            if (AbstractGuests <= 0) { abstractOwed = 0f; abstractVisits = 0f; return; }
            // Paid once a second, split across the ledger like the simulated guests' spending.
            abstractOwed += AbstractGuests * SpendRate * dt;
            abstractVisits += AbstractGuests * VisitRate * dt;
            abstractPayTimer += dt;
            if (abstractPayTimer >= 1f)
            {
                abstractPayTimer = 0f;
                int visits = (int)abstractVisits;
                if (visits > 0) { abstractVisits -= visits; sim.OnPoolServed(visits); }
                float shares = 0f;
                for (int k = 0; k < ledgerShare.Length; k++) shares += ledgerShare[k];
                if (shares < 1e-3f) sim.Economy.Earn(abstractOwed, Ledger.Other, default, false, true); // takings, not a windfall
                else for (int k = 0; k < ledgerShare.Length; k++) if (ledgerShare[k] > 0f) sim.Economy.Earn(abstractOwed * ledgerShare[k] / shares, k);
                abstractOwed = 0f;
            }
            // Leave at the rate the simulated crowd actually does (their holiday plus the walk to the pad and the wait
            // for a ship), so head-count and takings match a fully simulated resort. Until there is enough of a crowd
            // to measure, assume the nominal holiday plus a little travelling time.
            float stay = (sim.Package != null ? sim.Package.stay : 1.5f) * GameClock.DayLength;
            float rate = DepartRate > 0f ? DepartRate : 1f / (stay * 1.1f);
            abstractOut += AbstractGuests * dt * rate;
            while (abstractOut >= 1f && AbstractGuests > 0)
            {
                abstractOut -= 1f; AbstractGuests--;
                int stars = Mathf.Clamp(Mathf.RoundToInt(1f + (AvgHappy + rng.Range(-12f, 12f)) / 25f), 1, 5);
                sim.OnGuestDeparted(new Review { stars = stars, day = sim.Clock.Day }, 0f);
            }
        }

        // ------------------------------------------------------------------ decisions

        float Like(int i, int need)
        {
            float l = 1f;
            SpeciesDef sp = data.Species.Length > 0 ? data.Species[Species[i]] : null;
            if (sp != null && sp.likes != null && need < sp.likes.Length && sp.likes[need] > 0f) l *= sp.likes[need];
            TraitDef tr = data.Traits.Length > 0 ? data.Traits[Trait[i]] : null;
            if (tr != null && tr.likes != null && need < tr.likes.Length && tr.likes[need] > 0f) l *= tr.likes[need];
            return l;
        }

        /// <summary>
        /// True while a guest still has a fair share of their holiday money. Refusals from guests who have simply
        /// spent up are the end of a good holiday, not evidence that prices are too high.
        /// </summary>
        bool HasMoneyLeft(int i) => Cash[i] > (Cash[i] + Spent[i]) * 0.3f;

        TraitDef TraitOf(int i) => data.Traits.Length > 0 ? data.Traits[Trait[i]] : null;
        SpeciesDef SpeciesOf(int i) => data.Species.Length > 0 ? data.Species[Species[i]] : null;

        void Decide(int i, bool isNight)
        {
            if (Stay[i] <= 0f) { GoHome(i); return; }
            int o = i * Need.Count;

            // Families and friends tend to stick together.
            int lead = Leader[i];
            if (lead >= 0 && State[lead] != TState.Free && Id[lead] == leaderId[i] && (State[lead] == TState.Walk || State[lead] == TState.Use) && rng.Chance(0.7f))
            {
                Placed lb = world.Get(Dest[lead]);
                if (lb != null && !lb.def.IsStay && Cash[i] >= lb.Price) { GoTo(i, lb); return; }
            }

            // Bedtime.
            float energy = Needs[o + Need.Rest];
            if (energy < 22f || (isNight && energy < 55f))
            {
                Placed home = world.Get(Home[i]);
                bool tooDear = false;
                if (home == null) home = BookRoom(i, out tooDear);
                if (home != null) { GoTo(i, home); return; }
                // Free rooms this guest cannot afford are a pricing problem, not a shortage of beds: say so, or the
                // player is told to build accommodation while their luxury hotel stands half empty.
                if (tooDear) { Think(i, thPricey); if (HasMoneyLeft(i)) PricePressure += 1f; }
                else Miss(i, Need.Rest);
                Needs[o + Need.Rest] = Mathf.Max(Needs[o + Need.Rest], 30f); // a rough night on a bench
                // A bench at 30 energy is still "tired at night", so the guest asks again at every decision: the night
                // itself is only paid for once, or a few hours without beds would empty the resort.
                if (sim.Clock.Time >= roughUntil[i])
                {
                    roughUntil[i] = sim.Clock.Time + RoughNightCooldown;
                    Happy[i] = Mathf.Max(0f, Happy[i] - 6f);
                    Stay[i] -= GameClock.DayLength * 0.25f;
                }
            }

            int bestNeed = -1; float bestUrgency = Urgency;
            for (int k = 0; k < Need.Count; k++)
            {
                if (k == Need.Rest) continue;
                float u = (100f - Needs[o + k]) * Like(i, k);
                if (u > bestUrgency) { bestUrgency = u; bestNeed = k; }
            }
            if (bestNeed < 0)
            {
                // Content: sightsee, or occasionally treat themselves anyway.
                if (rng.Chance(ImpulseChance)) bestNeed = Need.Fun; else { StartWander(i); return; }
            }

            Placed choice = Choose(i, bestNeed, isNight, out bool sawAny, out bool allTooDear);
            if (choice != null) { GoTo(i, choice); return; }
            if (!sawAny) Miss(i, bestNeed);
            else if (allTooDear)
            {
                Think(i, Cash[i] < 15f ? thBroke : thPricey);
                if (HasMoneyLeft(i)) PricePressure += 1f;
                if (Cash[i] < 15f) Stay[i] = Mathf.Min(Stay[i], 30f); // out of money: time to go home
            }
            StartWander(i);
        }

        void Miss(int i, int need)
        {
            Missing[need] += 1f;
            Think(i, thMissing[need]);
        }

        Placed BookRoom(int i, out bool tooDear)
        {
            Placed best = null; float bestScore = float.NegativeInfinity;
            tooDear = false;
            List<Placed> stays = world.Stays;
            for (int s = 0; s < stays.Count; s++)
            {
                Placed p = stays[s];
                if (p.booked >= p.Capacity) continue;
                if (p.Price > Cash[i]) { tooDear = true; continue; }
                float score = Quality(p, i, false) * 10f - SphereMath.Angle(Pos[i], p.dir) * world.Radius * 0.15f - (p.priceTier - 1) * 2f
                    - p.Price / Mathf.Max(1f, Cash[i]) * Thrift;
                if (score > bestScore) { bestScore = score; best = p; }
            }
            if (best != null) { best.booked++; Home[i] = best.uid; }
            return best;
        }

        Placed Choose(int i, int need, bool isNight, out bool sawAny, out bool allTooDear)
        {
            List<Placed> list = world.ByNeed[need];
            sawAny = false; allTooDear = true;
            if (list.Count == 0) { allTooDear = false; return null; }
            Placed best = null; float bestScore = float.NegativeInfinity;
            int samples = Mathf.Min(list.Count, 8);
            int start = rng.Range(0, list.Count);
            float R = world.Radius;
            TraitDef tr = TraitOf(i);
            float wealth = (SpeciesOf(i) != null ? SpeciesOf(i).wealth : 1f) * (tr != null ? tr.spend : 1f);
            for (int s = 0; s < samples; s++)
            {
                Placed p = list[(start + s * 7) % list.Count];
                if (p.def.IsStay) continue;
                sawAny = true;
                if (p.Price > Cash[i]) continue;
                allTooDear = false;
                float q = Quality(p, i, isNight);
                float dist = SphereMath.Angle(Pos[i], p.dir) * R;
                float crowd = p.def.capacity > 0 ? (float)p.occupants / p.Capacity : 0f;
                // Thrift: a treat costing half of what is left in the wallet has to be a lot better than a cheap one.
                float score = q * 10f - dist * 0.22f - crowd * 2.5f - (p.Full ? 5f + p.queue * 1.5f : 0f) - (p.priceTier - 1) * 3f / Mathf.Max(0.4f, wealth)
                    - p.Price / Mathf.Max(1f, Cash[i]) * Thrift + rng.Range(0f, 2.5f);
                if (score > bestScore) { bestScore = score; best = p; }
            }
            return best;
        }

        /// <summary>How good a building feels to a particular guest right now (around 1 = fine, 2 = wonderful).</summary>
        public float Quality(Placed p, int i, bool isNight)
        {
            float q = 0.85f + 0.22f * (p.level - 1) + p.localAppeal * 0.5f + (p.districtBonus ? 0.2f : 0f) + (p.cleanliness - 0.5f) * 0.4f;
            q *= Mathf.Lerp(0.85f, 1.1f, Mathf.InverseLerp(0.75f, 1.2f, sim.Staff.ServiceQuality));
            if (p.def.night) q += isNight ? 0.6f : -0.5f;
            if (p.def.outdoor) q -= sim.Weather.RainAt(p.dir) * 0.6f * sim.Weather.Harshness;
            q += sim.ClimateLiking(p.def);
            if (p.buzz > 0f) q += 0.3f;
            if (i >= 0)
            {
                SpeciesDef sp = SpeciesOf(i);
                if (sp != null) { if (sp.loves == p.def.cat) q += 0.4f; else if (sp.hates == p.def.cat) q -= 0.4f; }
            }
            return Mathf.Max(0.1f, q);
        }

        void GoTo(int i, Placed p)
        {
            Dest[i] = p.uid; destNode[i] = p.entranceNode; destDir[i] = p.entranceDir;
            State[i] = TState.Walk; Anim[i] = TAnim.Walk;
        }

        void GoHome(int i)
        {
            // Nearest isn't always quickest: weigh the walk against the queue already at (or heading to) each port and
            // the size of the ships it takes, so a crowd spreads over the pads instead of besieging the closest one.
            Placed port = null; float best = float.MaxValue;
            for (int k = 0; k < world.Ports.Count; k++)
            {
                Placed p = world.Ports[k];
                float walk = SphereMath.Angle(Pos[i], p.dir) * world.Radius;
                float queue = (sim.Ships.LoadAt(p.uid) + 1f) / Mathf.Max(4, p.Capacity);
                float cost = walk + queue * PortCycleWalk;
                if (cost < best) { best = cost; port = p; }
            }
            if (port != null) sim.Ships.NoteHeading(port.uid);
            if (port == null) { State[i] = TState.Wait; Timer[i] = 0f; Anim[i] = TAnim.Idle; Dest[i] = -1; return; }
            Dest[i] = port.uid; destNode[i] = port.entranceNode; destDir[i] = port.entranceDir;
            State[i] = TState.Leave; Anim[i] = TAnim.Walk;
        }

        void StartWander(int i)
        {
            float R = world.Radius;
            SphereMath.Basis(Pos[i], out Vector3 e, out Vector3 n);
            Vector3 pick = Pos[i];
            for (int tries = 0; tries < 4; tries++)
            {
                float a = rng.Range(0f, Mathf.PI * 2f), d = rng.Range(2f, 7f) / R;
                Vector3 c = (Pos[i] + (e * Mathf.Cos(a) + n * Mathf.Sin(a)) * d).normalized;
                int v = grid.Nearest(c, Node[i]);
                float h = world.Terrain.Height[v];
                if (h < -0.45f || !world.Nav.Walkable(v)) continue;
                pick = c; break;
            }
            Target[i] = pick;
            State[i] = TState.Wander; Anim[i] = TAnim.Walk;
            Timer[i] = rng.Range(6f, 14f);
            Dest[i] = -1;
        }

        // ------------------------------------------------------------------ movement

        /// <summary>Advances a walking guest. Returns true on reaching the destination's front door.</summary>
        bool Move(int i, float dt, float R)
        {
            int node = Node[i];
            bool water = world.Nav.IsWater(node) && !world.Nav.OnPath(node);
            SpeciesDef sp = SpeciesOf(i);
            float speed = 1.15f * (sp != null ? sp.speed : 1f) * (water ? 0.5f : world.Nav.OnPath(node) ? 1.25f : 1f);
            float stepAngle = speed * dt / R;
            Vector3 from = Pos[i], goal = destDir[i], target;
            FlowField f = sim.Flow.Get(destNode[i]);
            bool final = false, onField = f != null && f.Reachable(node);
            int waypoint = -1;
            if (!onField) { target = goal; final = true; }
            else
            {
                byte slot = f.next[node];
                if (slot == FlowField.Arrived) { target = goal; final = true; }
                else
                {
                    int n1 = grid.Nb[node * GeoGrid.MaxNeighbours + slot];
                    byte slot2 = f.next[n1];
                    if (slot2 == FlowField.Arrived) { target = goal; final = true; }
                    else
                    {
                        int tv = slot2 < GeoGrid.MaxNeighbours ? grid.Nb[n1 * GeoGrid.MaxNeighbours + slot2] : n1;
                        waypoint = tv;
                        // A per-guest lateral offset stops crowds collapsing into single-file lines.
                        uint s = Seed[i];
                        float ox = ((s & 0xFF) / 255f - 0.5f) * 0.5f / R, oz = (((s >> 8) & 0xFF) / 255f - 0.5f) * 0.5f / R;
                        Vector3 tvDir = grid.Verts[tv];
                        target = new Vector3(tvDir.x + ox, tvDir.y + oz, tvDir.z - ox).normalized;
                    }
                }
            }
            Vector3 to = SphereMath.MoveToward(from, target, stepAngle);
            Pos[i] = to;
            Vector3 h = to - from;
            if (h.sqrMagnitude > 1e-12f) Heading[i] = Vector3.Lerp(Heading[i], h.normalized, Mathf.Clamp01(dt * 8f)).normalized;
            Walked[i] += stepAngle * R;
            if (final && onField)
            {
                // Last stretch from the field's goal vertex to the door itself. The node is deliberately left
                // alone: a door can be a few cells from its nearest walkable vertex (tightly packed buildings),
                // and re-entering the field from a cell in between would walk the guest straight back again.
            }
            else
            {
                int cand = grid.Nearest(to, node);
                if (cand != node && (!onField || f.Reachable(cand))) Node[i] = cand;
                // Reached the steering point but the nearest vertex there is solid (the sideways offset can land
                // beside a wall): step the node along the field anyway, or the same point is chosen forever.
                else if (waypoint >= 0 && (to - target).sqrMagnitude < 1e-12f) Node[i] = waypoint;
            }
            Anim[i] = water ? TAnim.Swim : TAnim.Walk;
            if (water && (Experience[i] & Bit(thSwim)) == 0 && rng.Chance(0.02f)) Think(i, thSwim);
            return final && SphereMath.Angle(to, goal) * R < 0.3f;
        }

        void Arrive(int i)
        {
            Placed p = world.Get(Dest[i]);
            if (p == null) { State[i] = TState.Idle; Timer[i] = 0.3f; Anim[i] = TAnim.Idle; return; }
            if (State[i] == TState.Leave) { State[i] = TState.Wait; Timer[i] = 0f; Anim[i] = TAnim.Idle; return; }
            if (Walked[i] > 60f) { Think(i, thLongWalk); }
            Walked[i] = 0f;
            if (p.Full)
            {
                State[i] = TState.Queue; Anim[i] = TAnim.Idle; p.queue++;
                TraitDef tr = TraitOf(i);
                Timer[i] = 16f * (tr != null ? tr.patience : 1f);
                return;
            }
            Enter(i, p);
        }

        void TickQueue(int i, float dt)
        {
            Placed p = world.Get(Dest[i]);
            if (p == null) { State[i] = TState.Idle; Timer[i] = 0.3f; return; }
            if (!p.Full) { if (p.queue > 0) p.queue--; Enter(i, p); return; }
            Timer[i] -= dt;
            if (Timer[i] <= 0f)
            {
                if (p.queue > 0) p.queue--;
                Think(i, thQueue); QueuePressure += 1f;
                State[i] = TState.Idle; Timer[i] = 0.5f; Dest[i] = -1;
            }
        }

        void Enter(int i, Placed p)
        {
            int price = p.Price;
            if (Cash[i] < price)
            {
                Think(i, thPricey); if (HasMoneyLeft(i)) PricePressure += 1f;
                State[i] = TState.Idle; Anim[i] = TAnim.Idle; Timer[i] = 1f; Dest[i] = -1;
                return;
            }
            Cash[i] -= price; Spent[i] += price; spendAccum += price;
            spendByLedger[Ledger.IncomeFor(p.def.cat)] += price;
            p.incomeToday += price; p.incomeTotal += price; p.visitsToday++; p.visitsTotal++;
            if (price > 0) sim.Economy.Earn(price, Ledger.IncomeFor(p.def.cat), p.dir, true);
            p.occupants++;
            State[i] = TState.Use;
            // Fewer staff means slower service: a skeleton crew serves a third slower, so busy places queue up.
            Timer[i] = p.def.IsStay ? GameClock.DayLength * 0.45f : p.def.visit * rng.Range(0.8f, 1.25f) / Mathf.Max(0.5f, sim.Staff.ServiceQuality);
            if (p.def.show)
            {
                Anim[i] = AnimFor(p.def.activity);
                Vector2 local = p.def.StandSpot(ref rng);
                Vector3 spot = SphereMath.Offset(p.dir, p.yaw, local.x, local.y, world.Radius);
                Pos[i] = spot; Target[i] = spot;
                float[] look = p.def.look;
                if (look != null && look.Length >= 2)
                {
                    Vector3 at = SphereMath.Offset(p.dir, p.yaw, look[0], look[1], world.Radius);
                    Heading[i] = SphereMath.Heading(spot, at);
                }
                else Heading[i] = SphereMath.Forward(spot, rng.Range(0f, Mathf.PI * 2f));
            }
            else Anim[i] = TAnim.Hidden;

            TraitDef tr = TraitOf(i);
            if (p.priceTier == 0 && rng.Chance(0.25f)) Think(i, thBargain);
            else if (p.priceTier == 2 && rng.Chance(0.3f)) { Think(i, thPricey); PricePressure += 0.5f; }
            if ((Flags[i] & TFlag.Vip) != 0) p.buzz = 40f;
            else if (p.buzz > 0f) Think(i, thCelebrity);
            if (p.districtBonus && rng.Chance(0.2f)) Think(i, thDistrict);

            // Chance meetings.
            int other = p.lastVisitor;
            float social = tr != null ? tr.social : 1f;
            if (other >= 0 && other != i && State[other] != TState.Free && Id[other] == p.lastVisitorId && Partner[i] < 0 && Partner[other] < 0
                && Leader[i] != other && Leader[other] != i && rng.Chance(0.05f * social))
            {
                float roll = rng.Value;
                byte bond = roll < 0.68f ? TBond.Friend : roll < 0.9f ? TBond.Love : TBond.Rival;
                Partner[i] = other; Partner[other] = i; Bond[i] = bond; Bond[other] = bond;
                int th = bond == TBond.Friend ? thFriend : bond == TBond.Love ? thLove : thRival;
                Think(i, th); Think(other, th);
                Bonded?.Invoke(i, other, bond);
            }
            p.lastVisitor = i; p.lastVisitorId = Id[i];
        }

        /// <summary>
        /// How the bill felt. Bargains please everyone a little; premium prices sting in an ordinary place and are
        /// shrugged off in a superb one, and wealthy guests notice them less. This is what keeps pricing a real
        /// choice rather than "always charge the most".
        /// </summary>
        float ValueForMoney(int i, Placed p, float quality)
        {
            if (p.def.price <= 0) return 0f;
            if (p.priceTier <= 0) return 1.5f;
            if (p.priceTier == 1) return 0f;
            SpeciesDef sp = SpeciesOf(i); TraitDef tr = TraitOf(i);
            float wealth = (sp != null ? sp.wealth : 1f) * (tr != null ? tr.spend : 1f);
            float sting = 4.5f * Mathf.Clamp(1.6f - quality, 0.2f, 1f) / Mathf.Max(0.6f, wealth);
            return -sting;
        }

        static byte AnimFor(string activity)
        {
            switch (activity)
            {
                case "swim": return TAnim.Swim;
                case "dance": return TAnim.Dance;
                case "eat": return TAnim.Eat;
                case "sleep": return TAnim.Sleep;
                case "relax": return TAnim.Relax;
                case "ride": case "watch": return TAnim.Cheer;
                default: return TAnim.Idle;
            }
        }

        void TickUse(int i, float dt, bool isNight)
        {
            Placed p = world.Get(Dest[i]);
            if (p == null) { State[i] = TState.Idle; Timer[i] = 0.3f; Anim[i] = TAnim.Idle; return; }
            Timer[i] -= dt;
            int o = i * Need.Count;
            if (p.def.IsStay)
            {
                Needs[o + Need.Rest] = Mathf.Min(100f, Needs[o + Need.Rest] + 100f / (GameClock.DayLength * 0.3f) * dt);
                if (!p.def.show) Anim[i] = TAnim.Hidden;
                bool rested = Needs[o + Need.Rest] >= 99f;
                if (!(rested && !isNight) && Timer[i] > 0f) return;
                if (!rested && isNight && Timer[i] <= 0f) { Timer[i] = 20f; return; }
            }
            else if (Timer[i] > 0f) return;

            // Finished: collect the benefit.
            float q = Quality(p, i, isNight);
            int k = p.def.needIndex;
            if (k >= 0)
            {
                float gain = p.def.satisfy * (1f + 0.15f * (p.level - 1)) * Mathf.Clamp(q, 0.6f, 1.4f);
                Needs[o + k] = Mathf.Min(100f, Needs[o + k] + gain);
            }
            float crowd = p.def.capacity > 0 ? (float)p.occupants / p.Capacity : 0f;
            Happy[i] = Mathf.Clamp(Happy[i] + (q - 1f) * 7f + 1.5f + ValueForMoney(i, p, q), 0f, 100f);
            if (q > favScore[i]) { favScore[i] = q; Fav[i] = p.def.index; }
            if (p.cleanliness < 0.35f && rng.Chance(0.5f)) Think(i, thDirty);
            else if (crowd > 0.92f && rng.Chance(0.3f)) Think(i, thCrowded);
            else if (q > 1.35f && k >= 0 && rng.Chance(0.5f)) Think(i, p.def.night && isNight ? thNightFun : thGreat[k]);
            if (p.def.outdoor && sim.Weather.RainAt(p.dir) > 0.4f && rng.Chance(0.5f)) Think(i, WeatherThought());
            p.cleanliness = Mathf.Max(0f, p.cleanliness - DirtPerVisit);
            if (p.occupants > 0) p.occupants--;
            sim.OnGuestServed(p);
            servedAccum++;

            Pos[i] = p.entranceDir; Node[i] = p.entranceNode >= 0 ? p.entranceNode : grid.Nearest(Pos[i], Node[i]);
            State[i] = TState.Idle; Anim[i] = TAnim.Idle; Timer[i] = rng.Range(0.3f, 1.6f);
        }

        void TickWander(int i, float dt, float R)
        {
            Timer[i] -= dt;
            Vector3 from = Pos[i];
            bool water = world.Nav.IsWater(Node[i]) && !world.Nav.OnPath(Node[i]);
            float stepAngle = (water ? 0.4f : 0.75f) * dt / R;
            Vector3 to = SphereMath.MoveToward(from, Target[i], stepAngle);
            int cand = grid.Nearest(to, Node[i]);
            if (!world.Nav.Walkable(cand)) { Timer[i] = 0f; to = from; }
            else { Pos[i] = to; Node[i] = cand; }
            Vector3 h = to - from;
            bool moving = h.sqrMagnitude > 1e-12f;
            if (moving) Heading[i] = Vector3.Lerp(Heading[i], h.normalized, Mathf.Clamp01(dt * 6f)).normalized;
            Anim[i] = water ? TAnim.Swim : moving ? TAnim.Walk : TAnim.Idle;

            // Scenery is its own reward.
            float scenic = world.Appeal.Sample01(Pos[i]);
            int o = i * Need.Count;
            // A bare resort slows the slide a little; only genuinely pretty surroundings outpace it.
            Needs[o + Need.Fun] = Mathf.Min(100f, Needs[o + Need.Fun] + (0.08f + scenic * 0.5f) * dt);
            Needs[o + Need.Relax] = Mathf.Min(100f, Needs[o + Need.Relax] + (0.05f + scenic * 0.35f) * dt);
            if (scenic > 0.45f && rng.Chance(0.02f * dt * 10f)) Think(i, thScenery);
            if (sim.Weather.Intensity > 0.3f && rng.Chance(0.01f * dt * 10f) && sim.Weather.RainAt(Pos[i]) > 0.4f) Think(i, WeatherThought());
            // Out in the midday heat (or the cold) for long enough, guests say so; a pool or a sauna puts it right.
            else if (thClimate >= 0 && rng.Chance(0.0004f * dt * 10f)) Think(i, thClimate);

            if (Timer[i] <= 0f || !moving) { State[i] = TState.Idle; Anim[i] = TAnim.Idle; Timer[i] = rng.Range(0.5f, 2.5f); }
        }

        // ------------------------------------------------------------------ thoughts and inspection

        /// <summary>What a guest caught in the current front thinks about: the rain, the cold of a snowfall, the heat and dust of a sandstorm, or the thunder.</summary>
        int WeatherThought()
        {
            Weather w = sim.Weather;
            int t = w.Kind == Precip.Snow ? thCold : w.Kind == Precip.Dust ? thHeat : w.Thunder ? thStorm : thRain;
            return t >= 0 ? t : thRain;
        }

        static uint Bit(int thought) => thought >= 0 && thought < 32 ? 1u << thought : 0u;

        public void Think(int i, int thought)
        {
            if (thought < 0 || thought >= data.Thoughts.Length) return;
            int head = thoughtHead[i];
            if (thoughts[i * 4 + ((head + 3) & 3)] == thought) return; // don't repeat the same thought back to back
            thoughts[i * 4 + head] = thought;
            thoughtHead[i] = (byte)((head + 1) & 3);
            Experience[i] |= Bit(thought);
            Happy[i] = Mathf.Clamp(Happy[i] + data.Thoughts[thought].mood, 0f, 100f);
            Thought?.Invoke(i, thought);
        }

        /// <summary>Most recent thought index for a guest, or -1.</summary>
        public int LastThought(int i) => thoughts[i * 4 + ((thoughtHead[i] + 3) & 3)];

        public bool Alive(int i, int id) => i >= 0 && i < Capacity && State[i] != TState.Free && Id[i] == id;

        public string NameOf(int i)
        {
            SpeciesDef sp = SpeciesOf(i);
            if (sp == null) return "Guest " + Id[i];
            uint s = Seed[i];
            string first = sp.firstNames != null && sp.firstNames.Length > 0 ? sp.firstNames[(s >> 4) % (uint)sp.firstNames.Length] : "Guest";
            string last = sp.lastNames != null && sp.lastNames.Length > 0 ? sp.lastNames[(s >> 12) % (uint)sp.lastNames.Length] : "";
            return last.Length > 0 ? first + " " + last : first;
        }

        public string ActivityOf(int i)
        {
            Placed p = world.Get(Dest[i]);
            string where = p != null ? p.def.name : "";
            switch (State[i])
            {
                case TState.Walk: return (Anim[i] == TAnim.Swim ? "Swimming to " : "Heading to ") + where;
                case TState.Queue: return "Queueing for " + where;
                case TState.Use:
                    switch (p != null ? p.def.activity : "")
                    {
                        case "eat": return "Eating at " + where;
                        case "swim": return "Splashing about at " + where;
                        case "dance": return "Dancing at " + where;
                        case "sleep": return "Asleep at " + where;
                        case "ride": return "Riding " + where;
                        case "shop": return "Shopping at " + where;
                        case "relax": return "Unwinding at " + where;
                        default: return "Enjoying " + where;
                    }
                case TState.Wander: return Anim[i] == TAnim.Swim ? "Having a paddle" : "Taking in the sights";
                case TState.Leave: return "Heading home via " + where;
                case TState.Wait: return "Waiting for a ship home";
                default: return "Deciding what to do next";
            }
        }

        public TouristInfo Describe(int i, TouristInfo info = null)
        {
            info = info ?? new TouristInfo();
            info.index = i; info.id = Id[i];
            info.name = NameOf(i);
            SpeciesDef sp = SpeciesOf(i); TraitDef tr = TraitOf(i);
            info.species = sp != null ? sp.name : "Guest";
            info.trait = tr != null ? tr.name : ""; info.traitDesc = tr != null ? tr.desc : "";
            info.activity = ActivityOf(i);
            info.happy = Happy[i]; info.cash = Cash[i]; info.spent = Spent[i]; info.stayLeft = Mathf.Max(0f, Stay[i]);
            info.vip = (Flags[i] & TFlag.Vip) != 0;
            for (int k = 0; k < Need.Count; k++) info.needs[k] = Needs[i * Need.Count + k];
            int p = Partner[i];
            info.partner = p >= 0 && State[p] != TState.Free ? NameOf(p) : null;
            info.bond = info.partner != null ? TBond.Names[Bond[i]] : null;
            info.thoughts.Clear();
            for (int k = 1; k <= 4; k++)
            {
                int th = thoughts[i * 4 + ((thoughtHead[i] + 4 - k) & 3)];
                if (th < 0) continue;
                string[] lines = data.Thoughts[th].lines;
                if (lines != null && lines.Length > 0) info.thoughts.Add(lines[(Seed[i] + (uint)th) % (uint)lines.Length]);
            }
            return info;
        }

        /// <summary>Nearest visible guest to a tapped point, or -1.</summary>
        public int Pick(Vector3 dir, float units)
        {
            float best = Mathf.Cos(units / world.Radius); int pick = -1;
            for (int i = 0; i < HighWater; i++)
            {
                if (State[i] == TState.Free || Anim[i] == TAnim.Hidden) continue;
                float d = Vector3.Dot(Pos[i], dir);
                if (d > best) { best = d; pick = i; }
            }
            return pick;
        }

        /// <summary>Scatters returning guests around existing facilities when a save is loaded.</summary>
        public void Repopulate(int count, Func<int> pickSpecies)
        {
            if (world.Items.Count == 0) return;
            var spots = new List<Placed>();
            foreach (Placed p in world.Items) if (!p.def.IsDeco) spots.Add(p);
            if (spots.Count == 0) return;
            for (int k = 0; k < count; k++)
            {
                Placed p = spots[rng.Range(0, spots.Count)];
                int i = Spawn(p.entranceDir, pickSpecies(), data.Traits.Length > 0 ? rng.Range(0, data.Traits.Length) : 0, sim.Package);
                if (i < 0) continue;
                Stay[i] *= rng.Range(0.2f, 1f);
                Cash[i] *= rng.Range(0.4f, 1f);
                thoughts[i * 4] = -1; thoughtHead[i] = 0; Experience[i] = 0u;
            }
        }
    }
}
