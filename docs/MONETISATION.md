# Monetisation

Design rules, enforced in code rather than by convention:

- **Rewarded ads only, and only when the player asks.** There is no interstitial or banner code path.
- **One purchase removes every ad offer** and grants the rewards automatically (`SaveGame.adsRemoved`).
- **Cosmetic packs and planet expansions** are flagged with a `pack` id on a variant, theme or planet. They
  change looks or add places to build, never simulation numbers.
- **No energy, no timers to skip, no pay-to-win.** The welcome-back bonus is capped and needs no purchase.
- **Fully playable offline.** With no SDK bound (the state of this repository) every offer is hidden.

## Binding an SDK

`Game/App/Monetisation.cs` defines two small interfaces:

```csharp
public interface IAdProvider    { bool RewardedReady { get; } void ShowRewarded(Action<bool> done); }
public interface IStoreProvider { bool Available { get; } string PriceOf(string id);
                                  void Purchase(string id, Action<bool> done);
                                  void Restore(Action<IList<string>> ownedIds); }
```

Write an adapter for your ad network and for Unity IAP (or platform billing), and register them once at
startup, for example from a `RuntimeInitializeOnLoadMethod` in a separate assembly:

```csharp
App.Store.Register(new MyAdsAdapter(), new MyIapAdapter());
```

Product ids are listed in `Monetisation.Catalogue` (`remove_ads`, `pack_neon_nights`, `pack_crystal_coast`,
`expansion_frontier`). Create matching products in the store consoles. `expansion_frontier` grants the `frontier`
pack: the planets Mossmoor, Aurum Vale, Petalia, Coralline Reach and Selenia. Each still needs its level and is
bought with resort money like any other planet; the expansion only makes them available. Purchases are cached in
the save so owned content keeps working offline; `RestorePurchases` re-grants from the store.

Where rewarded offers appear: doubling the welcome-back bonus. Add more by calling
`App.Store.ShowRewarded(ok => …)` behind a check of `App.Store.RewardedOffered`.

## Not done here

No ad or billing SDK is included, no store products exist, and no consent/age-gating flow is implemented
(required before shipping ads in most regions). These need publisher accounts and legal review.
