using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
#endif

namespace Fener
{
    /// Local "come back" reminders. Nothing leaves the device: notifications are scheduled
    /// on the phone itself when the game goes to the background and cleared when it returns.
    public class Notifier : MonoBehaviour
    {
        const string Channel = "fener_daily";
        public static bool On
        {
            get => PlayerPrefs.GetInt("notif", 1) == 1;
            set { PlayerPrefs.SetInt("notif", value ? 1 : 0); if (value) AskPermission(); else CancelAll(); }
        }

        static readonly (string tr, string en)[] Lines =
        {
            ("Korsanlar limana yaklaşıyor! Neredesin, bekçi? ⚓", "Pirates are closing in on the port! Where are you, keeper? ⚓"),
            ("Sis yine çöktü... Fenerler seni bekliyor. 🌫️", "The fog rolled in again... the lights are waiting for you. 🌫️"),
            ("Günlük görev hazır! Serini bozma. ⭐", "Today's daily challenge is ready! Keep your streak. ⭐"),
            ("Ufukta Kraken görüldü! 🐙", "A Kraken was spotted on the horizon! 🐙"),
            ("Bir kayıp fener hâlâ sönük. Onu yakmaya gel! 🔦", "A lost lighthouse is still dark. Come light it! 🔦"),
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("Notifier");
            DontDestroyOnLoad(go);
            go.AddComponent<Notifier>();
        }

        void Start()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel(
                Channel, Loc.T("Hatırlatmalar", "Reminders"), Loc.T("Günlük oyun hatırlatmaları", "Daily game reminders"), Importance.Default));
#endif
            CancelAll();
            // Ask on the second launch, not the very first, so the player knows the game first.
            int launches = PlayerPrefs.GetInt("launches", 0) + 1;
            PlayerPrefs.SetInt("launches", launches);
            if (launches >= 2 && On) AskPermission();
        }

        void OnApplicationPause(bool paused) { if (paused) Schedule(); else CancelAll(); }
        void OnApplicationQuit() => Schedule();

        static void AskPermission()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (PlayerPrefs.GetInt("notif_asked", 0) == 1) return;
            PlayerPrefs.SetInt("notif_asked", 1);
            new PermissionRequest();
#endif
        }

        static void CancelAll()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidNotificationCenter.CancelAllNotifications();
#endif
        }

        /// Day 1, 3 and 7 at 19:00, each with a different line.
        static void Schedule()
        {
            if (!On) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidNotificationCenter.CancelAllNotifications();
            int start = Random.Range(0, Lines.Length);
            int[] days = { 1, 3, 7 };
            for (int i = 0; i < days.Length; i++)
            {
                var when = System.DateTime.Today.AddDays(days[i]).AddHours(19);
                var line = Lines[(start + i) % Lines.Length];
                AndroidNotificationCenter.SendNotification(new AndroidNotification
                {
                    Title = "Fogwatch",
                    Text = Loc.EN ? line.en : line.tr,
                    FireTime = when,
                }, Channel);
            }
#endif
        }
    }
}
