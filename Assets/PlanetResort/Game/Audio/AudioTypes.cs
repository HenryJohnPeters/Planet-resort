namespace PlanetResort.Game
{
    /// <summary>Every one-shot the game can trigger. Each value has exactly one synthesised clip (see SfxSynth).</summary>
    public enum Sfx
    {
        Tap, Back, Open, Close, Tab, Toggle, Error, Deny,
        PickUp, PlaceBuilding, PlaceDeco, Rotate, SnapTick, Demolish, Upgrade, Recolor,
        PathStart, PathDraw, PathDone, Sculpt, Undo, Redo,
        Coin, CoinBig, LevelUp, Objective, Unlock, Star,
        ShipArrive, ShipLand, ShipDepart, RadioJingle, RadioBlip, Alert, EventStart, EventGood, EventBad,
        Camera, Shutter, Splash, Whoosh, Pop, Catch, Fanfare,
        Thunder
    }

    /// <summary>Snapshot of what the camera is looking at; drives the adaptive music and ambience mix.</summary>
    public struct AudioScene
    {
        public float night01;       // 0 day .. 1 night at the camera focus
        public float zoom01;        // 0 = close to the ground, 1 = whole planet in view
        public float crowd01;       // density of guests near the camera focus 0..1
        public float ocean01;       // how much sea is near the camera focus
        public float rain01;        // rain intensity at the focus
        public float wind01;
        public float nightlife01;   // lit-up venues nearby at night -> adds a soft bass/club layer
        public bool building;       // player is in construction mode -> slightly calmer mix
        public bool paused;
    }
}
