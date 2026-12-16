using System;
using UnityEngine;
using UnityEngine.UI;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// The First Class offer: what the full game adds, side by side with the free game, one price and one button.
    /// Opened from wherever the player meets something First Class includes (a planet, sandbox, a style, the
    /// welcome-back cap, an advert) with a headline about that very thing. Honest by construction: the price
    /// and any saving come from the store, every line is a Core rule, and Restore purchases is always here.
    /// </summary>
    public sealed class FirstClassScreen : UIScreen
    {
        public override ScreenKind Kind => ScreenKind.Modal;

        static readonly Color Gold = UITheme.Hex("#E8B931");
        static readonly Color GoldDark = UITheme.Hex("#B8860B");
        static readonly Color Ticket = UITheme.Hex("#1F2747");

        RectTransform list;
        ScrollRect scroll;
        UIButton buy, restore;
        Text headline;
        string reason, reasonIcon;
        Action after;
        bool busy;

        /// <summary>reason: why the player is here ("Candyfloss IV is a First Class destination"), or null for the general pitch.
        /// then: runs once First Class is owned and the screen closes (e.g. open the planet they tapped).</summary>
        public void Open(string why, string icon, Action then)
        {
            reason = why; reasonIcon = icon; after = then;
            if (IsOpen) Rebuild(); else Show();
        }

        protected override void Build()
        {
            RectTransform card = ShellKit.ModalCard(Content, Root, 1000f, 1760f);
            headline = ShellKit.Header(card, "First Class", Hide);
            scroll = ShellKit.BodyScroll(card, out list, 18f, 32f);
        }

        protected override void OnShow()
        {
            if (App.Store != null) { App.Store.Changed -= Rebuild; App.Store.Changed += Rebuild; }
            Rebuild();
            scroll.verticalNormalizedPosition = 1f;
        }

        protected override void OnHide()
        {
            if (App.Store != null) App.Store.Changed -= Rebuild;
            after = null;
        }

        void OnDestroy() { if (App.Store != null) App.Store.Changed -= Rebuild; }

        void Rebuild()
        {
            if (list == null) return;
            ShellKit.Clear(list);
            Monetisation store = App.Store;
            bool owned = store != null && store.HasFirstClass;
            headline.text = owned ? "You fly First Class" : "First Class";

            BoardingPass(owned);

            if (!owned && !string.IsNullOrEmpty(reason))
            {
                RectTransform why = ShellKit.Group(list, UITheme.WithAlpha(Gold, 0.22f), 22f, 0f);
                RectTransform row = UI.HStack(why, "Why", 16f, 0f, TextAnchor.MiddleLeft);
                UI.Icon(row, string.IsNullOrEmpty(reasonIcon) ? "workspace_premium" : reasonIcon, 48, GoldDark).Size(48f, 48f);
                UI.Label(row, reason, UITheme.Body, UITheme.Ink, true).Size(-1f, -1f, 1f);
            }

            Comparison(owned);

            if (owned) { Owned(); return; }
            Offer(store);
        }

        /// <summary>The hero: a navy boarding pass with a gold stub.</summary>
        void BoardingPass(bool owned)
        {
            RectTransform pass = UI.HStack(list, "Pass", 0f, 0f, TextAnchor.MiddleLeft, true);
            pass.Size(-1f, 250f);
            RectTransform main = UI.VStack(pass, "Main", 6f, 28f, TextAnchor.MiddleLeft);
            main.Size(-1f, -1f, 1f);
            Image mainBg = main.gameObject.AddComponent<Image>();
            mainBg.sprite = UISprites.Rounded(UITheme.Radius); mainBg.type = Image.Type.Sliced; mainBg.color = Ticket; mainBg.raycastTarget = false;
            UI.Line(main, "PLANET RESORT  ·  BOARDING PASS", UITheme.Tiny, UITheme.WithAlpha(Gold, 0.9f), true);
            UI.Line(main, owned ? "First Class, for good" : "The full game", UITheme.H2, UITheme.White, true);
            UI.Label(main, owned ? "Every planet, every style, no adverts. Thank you for flying with us." : "Every planet. Sandbox. No adverts, ever. One ticket, no subscription.",
                UITheme.Small, UITheme.WithAlpha(UITheme.White, 0.82f));

            RectTransform stub = UI.Rect("Stub", pass);
            stub.Size(220f, -1f);
            Image stubBg = UI.Image(stub, "Gold", UISprites.Rounded(UITheme.Radius), Gold);
            stubBg.type = Image.Type.Sliced; stubBg.rectTransform.Stretch();
            for (int i = 0; i < 7; i++) // perforation
            {
                Image hole = UI.Image(stub, "Hole", UISprites.Circle, UITheme.Cream);
                hole.rectTransform.Pin(new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -24f - i * 34f), new Vector2(14f, 14f));
            }
            Text crown = UI.Icon(stub, "workspace_premium", 104, Ticket);
            crown.rectTransform.Pin(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(6f, 22f), new Vector2(104f, 104f));
            Text seat = UI.Line(stub, owned ? "SEAT 1A" : "1A", UITheme.Small, Ticket, true, TextAnchor.MiddleCenter);
            seat.rectTransform.Pin(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(6f, 26f), new Vector2(200f, 40f));
            if (!ShellKit.Calm) UITween.Pop(crown.transform, 0.6f, 0.5f);
        }

        void Comparison(bool owned)
        {
            RectTransform table = ShellKit.Group(list, UITheme.Paper, 22f, 6f);
            RectTransform head = UI.HStack(table, "Head", 12f, 0f, TextAnchor.MiddleLeft);
            UI.Spacer(head, 0f, 0f, true);
            UI.Line(head, "Free", UITheme.Tiny, UITheme.InkSoft, true, TextAnchor.MiddleCenter).Size(170f);
            UI.Line(head, "First Class", UITheme.Tiny, GoldDark, true, TextAnchor.MiddleCenter).Size(170f);

            foreach (Perk perk in Monetisation.Perks())
            {
                UI.Divider(table);
                RectTransform row = UI.HStack(table, "Perk", 12f, 0f, TextAnchor.MiddleLeft);
                row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(0, 0, 8, 8);
                UI.Icon(row, perk.icon, 46, owned ? UITheme.TealDark : GoldDark).Size(52f, 52f);
                RectTransform texts = UI.VStack(row, "Texts", 2f, 0f, TextAnchor.MiddleLeft);
                texts.Size(-1f, -1f, 1f);
                UI.Label(texts, perk.title, UITheme.Small, UITheme.Ink, true);
                UI.Label(texts, perk.detail, UITheme.Tiny, UITheme.InkSoft);
                UI.Line(row, perk.free, UITheme.Tiny, UITheme.InkSoft, false, TextAnchor.MiddleCenter).Size(170f);
                RectTransform yes = UI.Rect("Yes", row);
                yes.Size(170f, 52f);
                Text tick = UI.Icon(yes, "check_circle", 46, owned ? UITheme.Success : GoldDark);
                tick.rectTransform.Pin(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46f, 46f));
            }
        }

        void Offer(Monetisation store)
        {
            bool available = store != null && store.StoreAvailable;
            string price = available ? store.PriceOf(FirstClass.ProductId) : null;
            buy = UI.Button(list, string.IsNullOrEmpty(price) ? "Fly First Class" : "Fly First Class · " + price, "workspace_premium", ButtonStyle.Sun, Buy, 132f);
            buy.Interactable = available && !busy && !string.IsNullOrEmpty(price);

            int saving = store != null ? store.FirstClassSavingPercent() : 0;
            if (saving > 0)
                UI.Label(list, "Costs " + saving + "% less than the Supporter Pass, both style packs and Frontier Worlds bought separately, and adds sandbox, two planets and more.",
                    UITheme.Small, UITheme.TealDark, true, TextAnchor.MiddleCenter);
            UI.Label(list, available
                    ? "One payment. No subscription. Yours on every device signed in to the same store account."
                    : "The store is not available in this build, or you are offline. The free game works fully without it.",
                UITheme.Small, UITheme.InkSoft, false, TextAnchor.MiddleCenter);
            restore = ShellKit.SoftButton(list, "Restore purchases", "restore", Restore, 92f);
            restore.Interactable = available && !busy;
            UI.Spacer(list, 0f, 6f);
        }

        void Owned()
        {
            UI.Label(list, "Everything above is yours. Grand Hotel styles are in the colour and theme pickers, and every planet is waiting in Planets.",
                UITheme.Small, UITheme.InkSoft, false, TextAnchor.MiddleCenter);
            UI.Button(list, "Choose a planet", "public", ButtonStyle.Primary, () => { Hide(); ShellUI.OpenPlanets(); });
            UI.Spacer(list, 0f, 6f);
        }

        void Buy()
        {
            Monetisation store = App.Store;
            Product p = Monetisation.Find(FirstClass.ProductId);
            if (busy || store == null || !store.StoreAvailable || p == null) return;
            SetBusy(true);
            store.Purchase(p, ok =>
            {
                SetBusy(false);
                if (!ok)
                {
                    ShellToast.Show(store.LastPurchaseDeferred ? "Waiting for the payment to be approved. It will arrive by itself." : "That did not go through. You have not been charged.", "info", 3.5f);
                    if (this != null && IsOpen) Rebuild();
                    return;
                }
                Celebrate();
            });
        }

        void Restore()
        {
            Monetisation store = App.Store;
            if (busy || store == null || !store.StoreAvailable) return;
            SetBusy(true);
            store.RestorePurchases(() =>
            {
                SetBusy(false);
                if (store.HasFirstClass) { Celebrate(); return; }
                ShellToast.Show("Purchases checked. No First Class ticket found on this account.", "restore", 3.5f);
                if (this != null && IsOpen) Rebuild();
            });
        }

        void Celebrate()
        {
            Audio.Play(Sfx.Fanfare, 0.9f);
            Haptics.Success();
            Action then = after;
            after = null;
            if (this != null && IsOpen) Rebuild();
            if (then != null)
            {
                Hide();
                then();
            }
        }

        void SetBusy(bool on)
        {
            busy = on;
            if (buy != null) buy.Interactable = !on;
            if (restore != null) restore.Interactable = !on;
        }
    }

    /// <summary>Small shared pieces: the gold First Class pill used on cards, locks and the main menu.</summary>
    public static class FirstClassUi
    {
        public static readonly Color Gold = UITheme.Hex("#E8B931");
        public static readonly Color Ink = UITheme.Hex("#1F2747");

        public static RectTransform Pill(Transform parent, string text = "First Class") => ShellKit.Tag(parent, text, Gold, Ink, "workspace_premium");

        /// <summary>The headline used when a planet is behind First Class.</summary>
        public static string PlanetReason(PlanetDef def) => def.name + " is a First Class destination. First Class opens every planet in the galaxy.";
    }
}
