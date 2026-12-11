using UnityEngine;

namespace Fener
{
    /// Two-language text: every string is written as T("Türkçe", "English") right where it is used.
    /// Default follows the phone language (Turkish phones -> TR, everything else -> EN).
    public static class Loc
    {
        public static bool EN
        {
            get => PlayerPrefs.GetInt("lang", Application.systemLanguage == SystemLanguage.Turkish ? 0 : 1) == 1;
            set { PlayerPrefs.SetInt("lang", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static string T(string tr, string en) => EN ? en : tr;
    }

    /// Short phone vibration for important moments (can be switched off with sound).
    public static class Haptics
    {
        public static bool On
        {
            get => PlayerPrefs.GetInt("haptics", 1) == 1;
            set { PlayerPrefs.SetInt("haptics", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static void Buzz()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (On) Handheld.Vibrate();
#endif
        }
    }
}
