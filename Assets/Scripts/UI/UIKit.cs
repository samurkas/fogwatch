using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Fener
{
    /// Builds uGUI elements from code. Like LEGO helpers: a panel, a label, a button.
    public static class UIKit
    {
        public static Canvas CreateCanvas(Transform parent)
        {
            var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 10;
            var s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1080, 1920);
            s.matchWidthOrHeight = 0.5f;

            if (!UnityEngine.Object.FindAnyObjectByType<EventSystem>())
            {
                var es = new GameObject("EventSystem", typeof(EventSystem),
                    typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
                UnityEngine.Object.DontDestroyOnLoad(es); // not parented: survives a GameManager rebuild (language switch)
            }
            return c;
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offMin = default, Vector2 offMax = default)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = offMin; rt.offsetMax = offMax;
            return rt;
        }

        public static RectTransform Full(string name, Transform parent) => Rect(name, parent, Vector2.zero, Vector2.one);

        public static Image Img(RectTransform rt, string sprite, Color c)
        {
            var img = rt.gameObject.AddComponent<Image>();
            if (sprite != null)
            {
                img.sprite = Resources.Load<Sprite>(sprite);
                img.type = Image.Type.Sliced;
            }
            img.color = c;
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter, bool bold = false)
        {
            var rt = Full("Label", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = bold ? GameAssets.FontBold : GameAssets.Font;
            if (!t.font) t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Shadow Outline(Text t, Color c, float d = 3f)
        {
            var o = t.gameObject.AddComponent<Shadow>();
            o.effectColor = c; o.effectDistance = new Vector2(0, -d);
            return o;
        }

        public static Button Button(Transform parent, string text, string sprite, Action onClick, int fontSize = 56)
        {
            var rt = Full("Button", parent);
            var img = Img(rt, sprite, Color.white);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.transition = Selectable.Transition.None;
            rt.gameObject.AddComponent<PressScale>();
            var l = Label(rt, text, fontSize, Color.white, bold: true);
            l.rectTransform.offsetMin = new Vector2(10, 14);
            Outline(l, new Color(0, 0, 0, 0.35f));
            b.onClick.AddListener(() => { Sfx.Click(); onClick?.Invoke(); });
            return b;
        }

        public static void Place(RectTransform rt, Vector2 anchor, Vector2 size, Vector2 pos)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
        }
    }

    /// Squishes buttons on press: cheap and makes the UI feel alive.
    public class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public float target = 1f;
        Vector3 baseScale = Vector3.one;
        public void OnPointerDown(PointerEventData e) => target = 0.92f;
        public void OnPointerUp(PointerEventData e) => target = 1f;
        public void OnPointerExit(PointerEventData e) => target = 1f;
        public void SetBase(float s) => baseScale = Vector3.one * s;
        void Update() => transform.localScale = Vector3.Lerp(transform.localScale, baseScale * target, Time.unscaledDeltaTime * 18f);
    }

    /// Fades a CanvasGroup in/out.
    public static class Fade
    {
        public static IEnumerator In(CanvasGroup g, float d = 0.25f)
        {
            g.gameObject.SetActive(true);
            g.interactable = g.blocksRaycasts = true;
            for (float e = 0; e < d; e += Time.unscaledDeltaTime) { g.alpha = e / d; yield return null; }
            g.alpha = 1;
        }
    }
}
