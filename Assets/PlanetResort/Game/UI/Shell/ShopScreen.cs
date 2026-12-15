using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PlanetResort.Game
{
    /// <summary>
    /// The shop: a short, honest list. Nothing here affects the simulation's balance, nothing is pushed,
    /// and when no store is connected (the default build, or offline) it says so and disables the buttons.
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

            UI.Label(list, "Planet Resort never interrupts you with ads. Everything here is optional and none of it changes the game's balance.",
                UITheme.Body, UITheme.Ink);

            if (!available)
            {
                RectTransform notice = ShellKit.Group(list, UITheme.Sand, 22f, 0f);
                RectTransform row = UI.HStack(notice, "Row", 16f, 0f, TextAnchor.MiddleLeft);
                UI.Icon(row, "info", 44, UITheme.InkSoft).Size(44f, 44f);
                UI.Label(row, "The store is not available in this build, or you are offline. The whole game works without it, and anything you already own stays yours.",
                    UITheme.Small, UITheme.InkSoft).Size(-1f, -1f, 1f);
            }

            foreach (Product p in Monetisation.Catalogue) BuildProduct(p, store, available);

            restore = ShellKit.SoftButton(list, "Restore purchases", "restore", Restore);
            restore.Interactable = available && !busy;
            if (store != null && store.AdsRemoved)
                UI.Label(list, "Supporter Pass active. Bonus rewards arrive without any ads. Thank you, truly.", UITheme.Small, UITheme.TealDark, false, TextAnchor.MiddleCenter);
            UI.Label(list, "Bought something before? Restore purchases brings it back on a new device.", UITheme.Small, UITheme.InkSoft, false, TextAnchor.MiddleCenter);
            UI.Spacer(list, 0f, 8f);
        }

        void BuildProduct(Product p, Monetisation store, bool available)
        {
            bool owned = store != null && store.OwnsProduct(p);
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
                ShellKit.Tag(bottom, "Owned", UITheme.Success, null, "check");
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
                    ShellToast.Show(p.title + " is yours. Thank you!", "favorite", 3.5f);
                }
                else ShellToast.Show("That did not go through. You have not been charged.", "info", 3.5f);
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
