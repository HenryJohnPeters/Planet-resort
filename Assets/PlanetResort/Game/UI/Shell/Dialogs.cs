using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PlanetResort.Game
{
    /// <summary>
    /// Ready-made confirm and info dialogs, usable from anywhere (menus and HUD alike). They block the world,
    /// sit above every other screen, close with Back or a tap outside, and can be stacked.
    /// </summary>
    public static class Dialogs
    {
        static readonly List<DialogScreen> pool = new List<DialogScreen>();

        /// <summary>
        /// Asks before doing something. 'danger' paints the confirm button red for destructive actions.
        /// Closing the dialog any other way counts as cancelling.
        /// </summary>
        public static void Confirm(string title, string body, string confirmLabel, Action onConfirm, bool danger = false,
            string cancelLabel = null, string icon = null, Action onCancel = null)
        {
            DialogScreen d = Next();
            if (d == null) return;
            d.Present(title, body, string.IsNullOrEmpty(confirmLabel) ? "OK" : confirmLabel, string.IsNullOrEmpty(cancelLabel) ? "Not now" : cancelLabel,
                onConfirm, onCancel, danger, string.IsNullOrEmpty(icon) ? (danger ? "warning_amber" : "help_outline") : icon);
        }

        /// <summary>Tells the player something. 'onClose' runs however the dialog is dismissed.</summary>
        public static void Info(string title, string body, string buttonLabel = null, Action onClose = null, string icon = null)
        {
            DialogScreen d = Next();
            if (d == null) return;
            d.Present(title, body, string.IsNullOrEmpty(buttonLabel) ? "OK" : buttonLabel, null, null, onClose, false, string.IsNullOrEmpty(icon) ? "info" : icon);
        }

        public static bool AnyOpen
        {
            get
            {
                foreach (DialogScreen d in pool) if (d != null && d.IsOpen) return true;
                return false;
            }
        }

        /// <summary>Closes every open dialog without confirming anything.</summary>
        public static void CloseAll()
        {
            foreach (DialogScreen d in pool) if (d != null && d.IsOpen) d.Hide();
        }

        static DialogScreen Next()
        {
            UIRoot root = UIRoot.Instance;
            if (root == null) return null;
            pool.RemoveAll(d => d == null);
            foreach (DialogScreen d in pool) if (!d.IsOpen) return d;
            DialogScreen created = ShellKit.CreateScreen<DialogScreen>(root);
            pool.Add(created);
            return created;
        }
    }

    public sealed class DialogScreen : UIScreen
    {
        public override ScreenKind Kind => ScreenKind.Modal;

        Text title, body, glyph;
        Image glyphBack;
        UIButton confirm, cancel;

        string titleText, bodyText, confirmText, cancelText, iconName;
        Action onConfirm, onDismiss;
        bool danger, confirmed;

        public void Present(string title, string body, string confirmLabel, string cancelLabel, Action onConfirm, Action onDismiss, bool danger, string icon)
        {
            titleText = title; bodyText = body; confirmText = confirmLabel; cancelText = cancelLabel; iconName = icon;
            this.onConfirm = onConfirm; this.onDismiss = onDismiss; this.danger = danger;
            Show();
        }

        protected override void Build()
        {
            RectTransform card = ShellKit.ModalCard(Content, Root, 880f, 0f, 48f);
            ShellKit.StackCard(card, 44f, 20f);

            RectTransform holder = UI.Rect("Icon", card);
            holder.Size(-1f, 124f);
            var half = new Vector2(0.5f, 0.5f);
            glyphBack = UI.Image(holder, "Circle", UISprites.Circle, UITheme.Teal);
            glyphBack.rectTransform.Pin(half, half, Vector2.zero, new Vector2(116f, 116f));
            glyph = UI.Icon(glyphBack.transform, "info", 64, UITheme.White);
            glyph.rectTransform.Pin(half, half, Vector2.zero, new Vector2(64f, 64f));

            title = UI.Label(card, "", UITheme.H2, UITheme.Ink, true, TextAnchor.MiddleCenter);
            body = UI.Label(card, "", UITheme.Body, UITheme.InkSoft, false, TextAnchor.MiddleCenter);
            UI.Spacer(card, 0f, 6f);

            RectTransform row = UI.HStack(card, "Buttons", UITheme.Gap, 0f, TextAnchor.MiddleCenter);
            cancel = ShellKit.SoftButton(row, "Not now", null, Hide);
            cancel.Size(-1f, -1f, 1f);
            cancel.ClickSound = Sfx.Back;
            confirm = UI.Button(row, "OK", null, ButtonStyle.Primary, OnConfirm);
            confirm.Size(-1f, -1f, 1f);
        }

        protected override void OnShow()
        {
            confirmed = false;
            title.text = titleText ?? "";
            body.text = bodyText ?? "";
            body.gameObject.SetActive(!string.IsNullOrEmpty(bodyText));
            glyph.SetIcon(iconName);
            glyphBack.color = danger ? UITheme.Danger : UITheme.Teal;
            confirm.SetLabel(confirmText);
            confirm.SetStyle(danger ? ButtonStyle.Danger : ButtonStyle.Primary);
            cancel.gameObject.SetActive(cancelText != null);
            if (cancelText != null) cancel.SetLabel(cancelText);
        }

        void OnConfirm()
        {
            confirmed = true;
            Action run = onConfirm;
            Hide();
            run?.Invoke();
        }

        protected override void OnHide()
        {
            Action dismissed = onDismiss;
            bool wasConfirm = cancelText != null;
            onConfirm = null; onDismiss = null;
            // An info dialog reports every close; a confirm dialog reports only the closes that were not a confirmation.
            if (!wasConfirm || !confirmed) dismissed?.Invoke();
        }
    }
}
