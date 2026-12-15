using UnityEngine;
using UnityEngine.UI;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>Pause menu. The simulation stops while it is open and picks up at the speed it had before.</summary>
    public sealed class PauseScreen : UIScreen
    {
        public override ScreenKind Kind => ScreenKind.Modal;

        static readonly string[] Quips =
        {
            "The guests are frozen mid-sip. They have not noticed.",
            "Time has stopped. The ice creams are safe.",
            "Everyone is holding very, very still.",
            "The ocean is on a tea break.",
            "Sunset postponed until further notice.",
            "The seagulls are buffering.",
        };

        Text quip;
        ResortSim heldSim;
        int heldSpeed;
        bool holding;

        protected override void Build()
        {
            RectTransform card = ShellKit.ModalCard(Content, Root, 780f, 0f, 48f);
            ShellKit.StackCard(card, 40f, 16f);

            UI.Label(card, "Paused", UITheme.H2, UITheme.Ink, true, TextAnchor.MiddleCenter);
            quip = UI.Label(card, "", UITheme.Small, UITheme.InkSoft, false, TextAnchor.MiddleCenter);
            UI.Spacer(card, 0f, 4f);

            UIButton resume = UI.Button(card, "Resume", "play_arrow", ButtonStyle.Primary, Hide, 120f);
            resume.ClickSound = null;

            RectTransform cameras = UI.HStack(card, "Cameras", UITheme.Gap, 0f, TextAnchor.MiddleCenter);
            UI.Button(cameras, "Showcase", "movie", ButtonStyle.Secondary, OnShowcase).Size(-1f, -1f, 1f);
            UI.Button(cameras, "Postcard", "photo_camera", ButtonStyle.Secondary, OnPostcard).Size(-1f, -1f, 1f);

            RectTransform places = UI.HStack(card, "Places", UITheme.Gap, 0f, TextAnchor.MiddleCenter);
            ShellKit.SoftButton(places, "Planets", "public", OnPlanets).Size(-1f, -1f, 1f);
            ShellKit.SoftButton(places, "Settings", "settings", ShellUI.OpenSettings).Size(-1f, -1f, 1f);

            UI.Button(card, "Main menu", "home", ButtonStyle.Ghost, OnMenu, 92f);
        }

        protected override void OnShow()
        {
            quip.text = Quips[Random.Range(0, Quips.Length)];
            GameSession session = App.Session;
            if (holding || session == null || session.Sim == null) return;
            heldSim = session.Sim;
            heldSpeed = heldSim.Clock.Speed;
            heldSim.Clock.Speed = 0;
            holding = true;
        }

        protected override void OnHide()
        {
            if (!holding) return;
            holding = false;
            // Only hand the speed back if this is still the same planet and nobody else has un-paused it meanwhile.
            if (heldSim != null && App.Session != null && App.Session.Sim == heldSim && heldSim.Clock.Speed == 0) heldSim.Clock.Speed = heldSpeed;
            heldSim = null;
        }

        void OnShowcase()
        {
            Hide();
            if (App.Instance != null) App.Instance.SetShowcase(true);
        }

        void OnPostcard()
        {
            Hide();
            ShellUI.EnterPhotoMode();
        }

        void OnPlanets()
        {
            Hide();
            ShellUI.OpenPlanets();
        }

        void OnMenu()
        {
            Hide();
            if (App.Instance != null) App.Instance.ReturnToMenu();
        }
    }
}
