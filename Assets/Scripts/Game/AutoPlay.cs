using System.Collections;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Fener
{
    /// A heuristic bot that plays levels, to check every level is winnable and tune difficulty.
    /// Development only: run with GameManager.I.RunAutoTest(from, to).
    public partial class GameManager
    {
        public static string AutoReport = "";
        public static bool AutoRunning;

        public void RunAutoTest(int from, int to, float speed = 10f)
        {
            var runner = new GameObject("AutoTestRunner").AddComponent<AutoRunner>();
            runner.StartCoroutine(AutoTest(from, to, speed));
        }

        IEnumerator AutoTest(int from, int to, float speed)
        {
            AutoRunning = true;
            var sb = new StringBuilder();
            Time.timeScale = speed;
            for (int n = from; n <= to; n++)
            {
                StartLevel(n);
                while (playing && turn < 40)
                {
                    if (!busy) BotMove();
                    yield return null;
                }
                bool won = !playing && portHp > 0 && board.ruins.All(r => board.Get(r).structure == Structure.RuinLit);
                sb.AppendLine($"L{n}: {(won ? "WIN" : "LOSE")} hp={portHp} turns={turn} pirates={fleet.Alive}");
                playing = false;
                yield return new WaitForSecondsRealtime(0.1f);
            }
            Time.timeScale = 1f;
            AutoReport = sb.ToString();
            Debug.Log("[AutoTest]\n" + AutoReport);
            AutoRunning = false;
            ShowMenu();
            Destroy(FindAnyObjectByType<AutoRunner>()?.gameObject);
        }

        public void DebugBotStep() { if (playing && !busy) BotMove(); }

        bool BotTry(CardType c, Hex? target)
        {
            int i = hand.IndexOf(c);
            if (i < 0 || target == null || oil < Cards.Def(c).cost) return false;
            if (Cards.Def(c).target != Target.None && !IsValid(c, target.Value)) return false;
            StartCoroutine(PlayCard(i, target.Value));
            return true;
        }

        Hex? BestTile(CardType c, System.Func<Hex, float> score) =>
            hand.Contains(c) ? board.tiles.Keys.Where(h => IsValid(c, h)).OrderBy(score).Cast<Hex?>().FirstOrDefault() : null;

        void BotMove()
        {
            var unlit = board.ruins.Where(r => board.Get(r).structure == Structure.Ruin).ToList();
            float DistToRuin(Hex h) => unlit.Select(r => (float)Hex.Distance(r, h)).DefaultIfEmpty(0).Min();
            var dangerous = fleet.ships.Where(s => !s.dead && s.stunned == 0 &&
                (s.firing || Hex.Distance(s.hex, board.port) <= s.Speed + 1)).OrderBy(s => Hex.Distance(s.hex, board.port)).ToList();

            // 1. light a revealed ruin (the goal, and +1 oil per turn)
            if (BotTry(CardType.Lighthouse, unlit.Where(r => board.Get(r).revealed).Cast<Hex?>().FirstOrDefault())) return;

            // 2. free cards
            if (BotTry(CardType.Oil, board.port)) return;
            if (BotTry(CardType.Logbook, board.port)) return;

            // 3. answer the threat
            if (fleet.Threat() > 0 || dangerous.Count > 0)
            {
                if (dangerous.Count >= 2 && BotTry(CardType.Volley, BestTile(CardType.Volley, h => -fleet.ships.Count(s => !s.dead && Hex.Distance(s.hex, h) <= 2)))) return;
                foreach (var p in dangerous)
                {
                    if (BotTry(CardType.Cannon, p.hex)) return;
                    if (BotTry(CardType.Smoke, p.hex)) return;
                    if (p.next != null && p.next.Value != board.port && BotTry(CardType.Buoy, p.next.Value)) return;
                }
                if (dangerous.Count > 0 && BotTry(CardType.Wind, board.port)) return;
            }
            if (portHp <= 2 && BotTry(CardType.Repair, board.port)) return;

            // 4. explore toward the nearest lost lighthouse
            if (BotTry(CardType.Scout, BestTile(CardType.Scout, DistToRuin))) return;

            // 5. stepping-stone lighthouse toward a ruin, when it gets closer
            var lh = BestTile(CardType.Lighthouse, DistToRuin);
            if (lh != null && unlit.Count > 0 && DistToRuin(lh.Value) <= 3 && hand.Count(c => c == CardType.Lighthouse) > 1 && BotTry(CardType.Lighthouse, lh)) return;

            // 6. shoot anything in range
            var target = fleet.ships.FirstOrDefault(s => !s.dead && IsValid(CardType.Cannon, s.hex));
            if (target != null && BotTry(CardType.Cannon, target.hex)) return;

            if (!Realtime) EndTurn();   // real time: just wait for the tide
        }

        /// Dev only: balance check of the real-time flow. The bot acts once per `think` seconds (a human-ish pace).
        public void RunRealtimeTest(int from, int to, float speed = 12f, float think = 1.2f)
        {
            var runner = new GameObject("AutoTestRunner").AddComponent<AutoRunner>();
            runner.StartCoroutine(RealtimeTest(from, to, speed, think));
        }

        IEnumerator RealtimeTest(int from, int to, float speed, float think)
        {
            AutoRunning = true; RtTest = true;
            var sb = new StringBuilder();
            Time.timeScale = speed;
            int wins = 0;
            for (int n = from; n <= to; n++)
            {
                StartLevel(n);
                float t0 = Time.time, next = 0;
                while (playing && Time.time - t0 < 420f)
                {
                    if (Time.time >= next && !busy && !tideRunning) { BotMove(); next = Time.time + think; }
                    yield return null;
                }
                bool won = !playing && portHp > 0 && board.ruins.All(r => board.Get(r).structure == Structure.RuinLit);
                if (won) wins++;
                sb.AppendLine($"L{n}: {(won ? "WIN" : "LOSE")} hp={portHp} time={(int)(Time.time - t0)}s pirates={fleet.Alive}");
                playing = false;
                yield return new WaitForSecondsRealtime(0.1f);
            }
            Time.timeScale = 1f;
            AutoReport = sb.ToString() + $"WINS {wins}/{to - from + 1}\n";
            Debug.Log("[RtTest]\n" + AutoReport);
            AutoRunning = false; RtTest = false;
            ShowMenu();
            Destroy(FindAnyObjectByType<AutoRunner>()?.gameObject);
        }

        /// Dev only: the bot plays a level in real time at normal speed so a human can watch.
        public void WatchBot(int levelNumber)
        {
            StartLevel(levelNumber);
            StartCoroutine(WatchLoop());
        }

        IEnumerator WatchLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(0.9f);
                if (playing && !busy && !tideRunning && !Paused) BotMove();
                if (!playing && endPanel && endPanel.gameObject.activeSelf) yield break;
            }
        }
    }

    public class AutoRunner : MonoBehaviour { }
}
