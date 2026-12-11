using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Fener
{
    public partial class GameManager
    {
        // ============================ world ============================

        void SetupWorld()
        {
            cam = Camera.main;
            if (!cam)
            {
                var cgo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
                cam = cgo.GetComponent<Camera>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.18f, 0.42f, 0.62f);
            cam.fieldOfView = 38f;

            var sun = FindAnyObjectByType<Light>();
            if (!sun || sun.type != LightType.Directional)
            {
                sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            sun.transform.rotation = Quaternion.Euler(52f, -35f, 0);
            sun.color = new Color(1f, 0.95f, 0.85f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.75f, 0.82f, 0.95f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.65f, 0.75f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.35f, 0.45f);
            RenderSettings.fog = false;
        }

        GameObject rain;

        /// Mood lighting per weather; storms also get rain.
        void ApplyWeather(Weather w)
        {
            var sun = FindAnyObjectByType<Light>();
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) sun = l;
            bool night = w == Weather.Night, storm = w == Weather.Storm;
            if (sun)
            {
                sun.intensity = night ? 0.35f : storm ? 0.75f : 1.25f;
                sun.color = night ? new Color(0.6f, 0.7f, 1f) : storm ? new Color(0.8f, 0.85f, 0.9f) : new Color(1f, 0.95f, 0.85f);
            }
            float k = night ? 0.4f : storm ? 0.7f : 1f;
            RenderSettings.ambientSkyColor = new Color(0.75f, 0.82f, 0.95f) * k;
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.65f, 0.75f) * k;
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.35f, 0.45f) * k;
            if (night) cam.backgroundColor = new Color(0.05f, 0.08f, 0.2f);
            else if (storm) cam.backgroundColor = Color.Lerp(level.chapter.sea, new Color(0.3f, 0.33f, 0.38f), 0.6f);

            if (board.seaRenderer && w != Weather.Clear)
            {
                board.seaRenderer.material.SetColor("_BaseColor", night ? new Color(0.04f, 0.08f, 0.2f) : Color.Lerp(level.chapter.sea, new Color(0.25f, 0.28f, 0.33f), 0.6f));
                if (board.shallowRenderer) board.shallowRenderer.material.SetColor("_BaseColor", night ? new Color(0.15f, 0.35f, 0.55f, 0.6f) : new Color(0.45f, 0.65f, 0.7f, 0.6f));
            }
            if (rain) Destroy(rain);
            if (!storm) return;
            rain = new GameObject("Rain");
            rain.transform.SetParent(board.transform, false);
            rain.transform.localPosition = Vector3.up * 6f;
            rain.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var ps = rain.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = 1.1f; m.startSpeed = 7f; m.startSize = 0.04f; m.maxParticles = 600;
            m.startColor = new Color(0.8f, 0.88f, 1f, 0.55f);
            var em = ps.emission; em.rateOverTime = 350;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(16, 16, 0.1f);
            var r = rain.GetComponent<ParticleSystemRenderer>();
            r.material = GameAssets.ParticleMat(); r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 4f;
            ps.Play();
        }

        // ---------- camera: framing, pinch zoom, drag pan ----------

        float zoom = 1f, lastPinch, lastAspect;
        Vector3 pan;
        Vector2 pressPos, lastDrag;
        bool pressing, dragged;

        void ZoomBy(float f) { zoom = Mathf.Clamp(zoom * f, 0.45f, 1.15f); FrameCamera(); Sfx.Click(); }

        void ResetCameraView() { zoom = 1f; pan = Vector3.zero; FrameCamera(); }

        void FrameCamera()
        {
            lastAspect = cam.aspect;
            float w = (board.radius * 2 + 1) * board.layout.size * Mathf.Sqrt(3f);
            float aspect = Mathf.Max(0.3f, cam.aspect);
            float vHalf = cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float hHalf = Mathf.Atan(Mathf.Tan(vHalf) * aspect);
            // fill the width (a little crop is fine: you can pan), and keep it inside the area between the HUD bars
            float dist = Mathf.Max((w * 0.47f) / Mathf.Tan(hHalf), (w * 0.5f) / Mathf.Tan(vHalf));
            dist *= zoom;
            // the hand covers the bottom of the screen: aim a bit below the board's centre so it sits higher
            var target = board.transform.position + new Vector3(0, 0, -w * 0.16f) + pan;
            var rot = Quaternion.Euler(56f, 0, 0);
            cam.transform.rotation = rot;
            cam.transform.position = target - rot * Vector3.forward * dist;
        }

        Vector3 Ground(Vector2 screen)
        {
            var ray = cam.ScreenPointToRay(screen);
            float t = (board.transform.position.y - ray.origin.y) / ray.direction.y;
            return ray.origin + ray.direction * t;
        }

        void HandleCamera()
        {
            if (Mathf.Abs(cam.aspect - lastAspect) > 0.01f) FrameCamera();
            if (menu.gameObject.activeSelf || endPanel.gameObject.activeSelf) return;

            // two fingers: pinch zoom
            var ts = Touchscreen.current;
            int active = 0; Vector2 p0 = default, p1 = default;
            if (ts != null)
                foreach (var tc in ts.touches)
                    if (tc.press.isPressed) { if (active == 0) p0 = tc.position.ReadValue(); else if (active == 1) p1 = tc.position.ReadValue(); active++; }
            if (active >= 2)
            {
                float d = Vector2.Distance(p0, p1);
                if (lastPinch > 0 && d > 1) { zoom = Mathf.Clamp(zoom * lastPinch / d, 0.45f, 1.15f); FrameCamera(); }
                lastPinch = d; dragged = true;
                return;
            }
            lastPinch = 0;

            // mouse wheel (editor / PC)
            var mouse = Mouse.current;
            if (mouse != null)
            {
                float s = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(s) > 0.01f) { zoom = Mathf.Clamp(zoom * (s > 0 ? 0.9f : 1.1f), 0.45f, 1.15f); FrameCamera(); }
            }

            // one finger: drag to pan (a short press without moving is a tap)
            var ptr = Pointer.current;
            if (ptr == null) return;
            if (ptr.press.wasPressedThisFrame)
            {
                pressPos = lastDrag = ptr.position.ReadValue();
                pressing = !OverUI(pressPos);
                dragged = false;
            }
            if (pressing && ptr.press.isPressed)
            {
                var cur = ptr.position.ReadValue();
                float slop = 22f * Mathf.Max(1f, Screen.dpi / 160f);
                if (!dragged && (cur - pressPos).magnitude > slop) dragged = true;
                if (dragged)
                {
                    var delta = Ground(lastDrag) - Ground(cur);
                    float limit = board.radius * board.layout.size * 1.2f;
                    pan = Vector3.ClampMagnitude(pan + new Vector3(delta.x, 0, delta.z), limit);
                    FrameCamera();
                }
                lastDrag = cur;
            }
        }

        bool TapReleased(out Vector2 pos)
        {
            pos = pressPos;
            var ptr = Pointer.current;
            if (ptr == null || !ptr.press.wasReleasedThisFrame || !pressing) return false;
            pressing = false;
            return !dragged;
        }

        static readonly List<RaycastResult> uiHits = new();
        static bool OverUI(Vector2 pos)
        {
            if (!EventSystem.current) return false;
            var e = new PointerEventData(EventSystem.current) { position = pos };
            uiHits.Clear();
            EventSystem.current.RaycastAll(e, uiHits);
            return uiHits.Count > 0;
        }

        IEnumerator Shake(float dur, float amt)
        {
            var p = cam.transform.position;
            for (float e = 0; e < dur; e += Time.deltaTime)
            {
                cam.transform.position = p + Random.insideUnitSphere * amt * (1 - e / dur);
                yield return null;
            }
            cam.transform.position = p;
        }
    }
}
