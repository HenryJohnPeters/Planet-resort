using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// The shop: First Class (the full game) first, then the smaller purchases for players who only want one
    /// thing. When no store is connected (offline, or a build without an adapter) it says so and disables the
    /// buttons. Every item is bought once and kept; nothing is a subscription or a consumable.
    /// </summary>
    public sealed class ShopScreen : UIScreen
    {
        public override ScreenKind Kind => ScreenKind.Modal;

        RectTransform list;
        ScrollRect scroll;
        readonly List<UIButton> buyButtons = new List<UIButton>();
        UIButton restore;
        bool busy;

        protected override void Build()
        {
            RectTransform card = ShellKit.ModalCard(Content, Root, 980f, 1640f);
            ShellKit.Header(card, "Shop", Hide);
            scroll = ShellKit.BodyScroll(card, out list);
        }

        protected override void OnShow()
        {
            if (App.Store != null) { App.Store.Changed -= Rebuild; App.Store.Changed += Rebuild; }
            Rebuild();
            scroll.verticalNormalizedPosition = 1f;
        }

        protected override void OnHide() { if (App.Store != null) App.Store.Changed -= Rebuild; }
        void OnDestroy() { if (App.Store != null) App.Store.Changed -= Rebuild; }

        static Color Accent(Product p)
        {
            if (p.id == FirstClass.ProductId) return FirstClassUi.Gold;
            if (p.id == Monetisation.RemoveAds) return UITheme.Coral;
            switch (p.icon)
            {
                case "nightlife": return UITheme.Grape;
                case "diamond": return UITheme.Sky;
                case "public": return UITheme.Teal;
                default: return UITheme.SunDark;
            }
        }

        void Rebuild()
        {
            if (list == null) return;
            ShellKit.Clear(list);
            buyButtons.Clear();
            Monetisation store = App.Store;
            bool available = store != null && store.StoreAvailable;

            UI.Label(list, store != null && store.HasFirstClass
                    ? "You fly First Class: everything below is already yours. Thank you for supporting Planet Resort."
                    : "First Class is the full game, bought once. The smaller items are here if you only want one thing.",
                UITheme.Body, UITheme.Ink);

            if (!available)
            {
                RectTransform notice = ShellKit.Group(list, UITheme.Sand, 22f, 0f);
                RectTransform row = UI.HStack(notice, "Row", 16f, 0f, TextAnchor.MiddleLeft);
                UI.Icon(row, "info", 44, UITheme.InkSoft).Size(44f, 44f);
                UI.Label(row, "The store is not available in this build, or you are offline. The whole game works without it, and anything you already own stays yours.",
                    UITheme.Small, UITheme.InkSoft).Size(-1f, -1f, 1f);
            }

            foreach (Product p in Monetisation.Catalogue)
            {
                if (p.id == FirstClass.ProductId) BuildFirstClass(p, store, available);
                else BuildProduct(p, store, available);
            }

            restore = ShellKit.SoftButton(list, "Restore purchases", "restore", Restore);
            restore.Interactable = available && !busy;
            if (store != null && store.AdsRemoved && !store.HasFirstClass)
                UI.Label(list, "Supporter Pass active. No adverts, and bonus rewards arrive without watching. Thank you, truly.", UITheme.Small, UITheme.TealDark, false, TextAnchor.MiddleCenter);
            UI.Label(list, "Bought something before? Restore purchases brings it back on a new device.", UITheme.Small, UITheme.InkSoft, false, TextAnchor.MiddleCenter);
            UI.Spacer(list, 0f, 8f);
        }

        /// <summary>The hero card: navy and gold, its perks listed, and a link to the full comparison.</summary>
        void BuildFirstClass(Product p, Monetisation store, bool available)
        {
            bool owned = store != null && store.HasFirstClass;
            RectTransform card = ShellKit.Group(list, FirstClassUi.Ink, 28f, 16f);
            RectTransform top = UI.HStack(card, "Top", 20f, 0f, TextAnchor.UpperLeft);
            RectTransform dot = UI.Rect("Icon", top);
            dot.Size(112f, 112f);
            UI.Image(dot, "Circle", UISprites.Circle, FirstClassUi.Gold).rectTransform.Stretch();
            Text glyph = UI.Icon(dot, p.icon, 66, FirstClassUi.Ink);
            glyph.rectTransform.Pin(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(66f, 66f));
            RectTransform texts = UI.VStack(top, "Texts", 6f, 0f, TextAnchor.UpperLeft);
            texts.Size(-1f, -1f, 1f);
            RectTransform titleRow = UI.HStack(texts, "Title", 14f, 0f, TextAnchor.MiddleLeft);
            UI.Line(titleRow, p.title, UITheme.H2, UITheme.White, true);
            if (!owned) ShellKit.Tag(titleRow, "Best value", FirstClassUi.Gold, FirstClassUi.Ink, "star");
            UI.Label(texts, p.desc, UITheme.Small, UITheme.WithAlpha(UITheme.White, 0.82f));

            if (p.perks != null)
            {
                RectTransform grid = UI.VStack(card, "Perks", 6f, 0f, TextAnchor.UpperLeft);
                for (int i = 0; i < p.perks.Length; i += 2)
                {
                    RectTransform row = UI.HStack(grid, "Row", 12f, 0f, TextAnchor.MiddleLeft);
                    for (int k = i; k < i + 2 && k < p.perks.Length; k++)
                    {
                        RectTransform cell = UI.HStack(row, "Perk", 8f, 0f, TextAnchor.MiddleLeft);
                        cell.Size(-1f, -1f, 1f);
                        UI.Icon(cell, "check_circle", 34, FirstClassUi.Gold).Size(36f, 36f);
                        UI.Line(cell, Monetisation.PerkText(p.perks[k]), UITheme.Small, UITheme.White, false);
                    }
                }
            }

            RectTransform bottom = UI.HStack(card, "Buy", 16f, 0f, TextAnchor.MiddleLeft);
            if (owned)
            {
                UI.Spacer(bottom, 0f, 0f, true);
                ShellKit.Tag(bottom, "You fly First Class", FirstClassUi.Gold, FirstClassUi.Ink, "check");
                return;
            }
            UIButton more = UI.Button(bottom, "What's included", null, ButtonStyle.Ghost, () => ShellUI.OpenFirstClass(), 96f);
            more.LabelText.color = UITheme.White;
            more.Size(-1f, -1f, 1f);
            string price = available ? store.PriceOf(p) : null;
            UIButton buy = UI.Button(bottom, string.IsNullOrEmpty(price) ? "Buy" : price, "workspace_premium", ButtonStyle.Sun, () => Buy(p), 96f);
            buy.Size(320f);
            buy.Interactable = available && !busy && !string.IsNullOrEmpty(price);
            buyButtons.Add(buy);

            int saving = store != null ? store.FirstClassSavingPercent() : 0;
            if (saving > 0)
                UI.Label(card, saving + "% less than buying the four items below separately, and it adds sandbox, two planets and more.",
                    UITheme.Tiny, FirstClassUi.Gold, true, TextAnchor.MiddleCenter);
        }

        void BuildProduct(Product p, Monetisation store, bool available)
        {
            bool owned = store != null && store.OwnsProduct(p);
            bool included = store != null && store.IncludedInFirstClass(p);
            RectTransform card = ShellKit.Group(list, UITheme.Paper, 24f, 16f);

            RectTransform top = UI.HStack(card, "Top", 20f, 0f, TextAnchor.UpperLeft);
            RectTransform dot = UI.Rect("Icon", top);
            dot.Size(96f, 96f);
            UI.Image(dot, "Circle", UISprites.Circle, Accent(p)).rectTransform.Stretch();
            Text glyph = UI.Icon(dot, Icons.Exists(p.icon) ? p.icon : "redeem", 54, UITheme.White);
            glyph.rectTransform.Pin(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(54f, 54f));
            RectTransform texts = UI.VStack(top, "Texts", 6f, 0f, TextAnchor.UpperLeft);
            texts.Size(-1f, -1f, 1f);
            UI.Label(texts, p.title, UITheme.H3, UITheme.Ink, true);
            UI.Label(texts, p.desc, UITheme.Small, UITheme.InkSoft);

            RectTransform bottom = UI.HStack(card, "Buy", 16f, 0f, TextAnchor.MiddleLeft);
            if (owned)
            {
                UI.Spacer(bottom, 0f, 0f, true);
                if (included) ShellKit.Tag(bottom, "In First Class", FirstClassUi.Gold, FirstClassUi.Ink, "workspace_premium");
                else ShellKit.Tag(bottom, "Owned", UITheme.Success, null, "check");
                return;
            }
            string price = available ? store.PriceOf(p) : null;
            UI.Line(bottom, string.IsNullOrEmpty(price) ? "—" : price, UITheme.Body, UITheme.Ink, true).Size(-1f, -1f, 1f);
            UIButton buy = UI.Button(bottom, "Buy", null, ButtonStyle.Primary, () => Buy(p), 88f);
            buy.Size(260f);
            buy.Interactable = available && !busy && !string.IsNullOrEmpty(price);
            buyButtons.Add(buy);
        }

        void Buy(Product p)
        {
            Monetisation store = App.Store;
            if (busy || store == null || !store.StoreAvailable) return;
            SetBusy(true);
            store.Purchase(p, ok =>
            {
                busy = false;
                if (ok)
                {
                    Audio.Play(Sfx.Fanfare, 0.8f);
                    Haptics.Success();
                    // First Class announces itself (and pays its gift) from App.OnFirstClassGranted.
                    if (p.id != FirstClass.ProductId) ShellToast.Show(p.title + " is yours. Thank you!", "favorite", 3.5f);
                }
                else ShellToast.Show(store.LastPurchaseDeferred ? "Waiting for the payment to be approved. It will arrive by itself." : "That did not go through. You have not been charged.", "info", 3.5f);
                if (this != null && IsOpen) Rebuild();
            });
        }

        void Restore()
        {
            Monetisation store = App.Store;
            if (busy || store == null || !store.StoreAvailable) return;
            SetBusy(true);
            store.RestorePurchases(() =>
            {
                busy = false;
                ShellToast.Show("Purchases checked and restored.", "restore", 3f);
                if (this != null && IsOpen) Rebuild();
            });
        }

        void SetBusy(bool on)
        {
            busy = on;
            foreach (UIButton b in buyButtons) if (b != null) b.Interactable = !on;
            if (restore != null) restore.Interactable = !on;
        }
    }
}
