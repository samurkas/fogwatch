using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Fener
{
    /// Real-time flow: no "End Turn". Oil trickles in, a played card is replaced at once, and the
    /// pirates make their move every few seconds on a visible countdown ("tide"). The player
    /// reads the red intent arrows and reacts. The test bot keeps the classic turn flow.
    public partial class GameManager
    {
        public static bool RtTest;   // dev: bot runs the real-time flow
        public static bool Realtime => !AutoRunning || RtTest;

        float tideLeft, oilProgress;
        bool tideRunning;
        int lastBeep = -1;

        /// Seconds between pirate moves: calm early, tighter later and in storms.
        float TideSeconds
        {
            get
            {
                float s = level.number <= 3 ? 11f : level.number <= 15 ? 9.5f : level.number <= 35 ? 8.5f : 7.5f;
                if (level.weather == Weather.Storm) s -= 1f;
                if (level.boss) s += 1f;
                return s;
            }
        }

        /// Oil fills faster with every lit lost lighthouse.
        float OilSeconds => 3.4f / (1f + 0.3f * LitRuins);
        int OilMax => Mathf.Min(OilCap + 2, MaxOil + 2);

        void BeginRealtime()
        {
            tideLeft = TideSeconds;
            oilProgress = 0f;
        }

        /// Called every frame from Update.
        void TickRealtime()
        {
            if (!Realtime || !playing) return;
            UpdateTideButton();
            if (tideRunning || Paused) return;
            float dt = Time.deltaTime;

            // oil trickle
            if (oil < OilMax)
            {
                oilProgress += dt / OilSeconds;
                if (oilProgress >= 1f) { oilProgress = 0f; oil++; RefreshUI(); PulseOil(); }
            }
            else oilProgress = 0f;

            if (busy) return;   // let a card finish resolving before the pirates move
            tideLeft -= dt;
            if (tideLeft <= 0f) StartCoroutine(Tide());
        }

        /// No ticking while any panel (popup, settings, tutorial, end screen…) is open, or the
        /// guided first level is waiting for a specific tap.
        bool Paused
        {
            get
            {
                if (guide != Guide.Off) return true;
                if (endPanel && endPanel.gameObject.activeSelf) return true;
                foreach (Transform c in canvas.transform)
                    if (c.gameObject.activeSelf && (c.name == "Popup" || c.name == "Shop" || c.name == "Achievements" || c.name == "Settings" || c.name == "HowTo" || c.name == "ChapterIntro" || c.name == "Draft"))
                        return true;
                return false;
            }
        }

        /// "Hurry" button: skip the wait and let the pirates move now.
        void Hurry()
        {
            if (!Realtime) { EndTurn(); return; }
            if (!playing || busy || tideRunning) return;
            if (Paused && guide == Guide.Off) return;
            Tutorial.OnEndTurn(this);
            StartCoroutine(Tide());
        }

        IEnumerator Tide()
        {
            tideRunning = true; busy = true;
            selected = -1; board.ClearHighlights(); HideDetail();
            yield return EnemyTurn();
            if (!playing) { tideRunning = false; yield break; }
            turn++;
            tideLeft = TideSeconds;
            if (guide != Guide.Off) oil = Mathf.Max(oil, MaxOil);   // guided level: the clock is frozen, so refill here
            busy = false; tideRunning = false;
            Draw(HandSize - hand.Count);
            fleet.RefreshIntents();
            RefreshUI();
            Tutorial.OnTurnStart(this, false);
            if (level.weather == Weather.Storm && gustIn == 1)
                Toast(Loc.T("⛈ Sonraki hamlede fırtına gemileri 1 kare geri itecek.", "⛈ Next move the storm pushes ships back 1 tile."));
        }

        void UpdateTideButton()
        {
            if (!endTurnLabel) return;
            int s = Mathf.CeilToInt(Mathf.Max(0f, tideLeft));
            endTurnLabel.text = tideRunning ? Loc.T("Geliyorlar!", "Incoming!")
                : guide != Guide.Off ? Loc.T("Korsanlar »", "Pirates »")
                : Loc.T($"Korsanlar {s} sn", $"Pirates {s}s");
            float k = Mathf.Clamp01(tideLeft / TideSeconds);
            if (tideFill) tideFill.fillAmount = k;
            // urgency: the port is about to be hit and time is nearly up -> pulse the button red
            bool danger = playing && !tideRunning && guide == Guide.Off && tideLeft < 3.5f && fleet.Threat() > 0;
            var img = endTurnBtn.GetComponent<Image>();
            img.color = danger ? Color.Lerp(Color.white, new Color(1f, 0.45f, 0.4f), 0.5f + 0.5f * Mathf.Sin(Time.time * 10f)) : Color.white;
            if (danger && Mathf.CeilToInt(tideLeft) != lastBeep) { lastBeep = Mathf.CeilToInt(tideLeft); Haptics.Buzz(); }
            if (!danger) lastBeep = -1;
        }
    }
}
