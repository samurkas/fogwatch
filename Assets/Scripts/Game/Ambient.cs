using UnityEngine;

namespace Fener
{
    /// Purely decorative life on the board: circling gulls and twinkling sea sparkles.
    /// No gameplay effect; built from primitives so it needs no extra assets.
    public class Ambient : MonoBehaviour
    {
        float radius;
        Transform[] gulls; float[] gullPhase, gullR, gullH, gullSpeed;
        Transform[] sparks; float[] sparkT;

        public static void Attach(Transform board, float boardRadius)
        {
            var go = new GameObject("Ambient");
            go.transform.SetParent(board, false);
            go.AddComponent<Ambient>().Init(boardRadius);
        }

        void Init(float r)
        {
            radius = r;
            var white = GameAssets.Mat("Gull", new Color(0.97f, 0.97f, 0.95f));
            int g = 4;
            gulls = new Transform[g]; gullPhase = new float[g]; gullR = new float[g]; gullH = new float[g]; gullSpeed = new float[g];
            for (int i = 0; i < g; i++)
            {
                var bird = new GameObject("Gull").transform;
                bird.SetParent(transform, false);
                for (int s = -1; s <= 1; s += 2) // two wings in a shallow V
                {
                    var w = GameAssets.Prim(PrimitiveType.Cube, bird, white);
                    w.transform.localScale = new Vector3(0.22f, 0.015f, 0.07f);
                    w.transform.localPosition = new Vector3(s * 0.1f, 0, 0);
                    w.transform.localRotation = Quaternion.Euler(0, 0, -s * 18f);
                    w.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }
                gulls[i] = bird;
                gullPhase[i] = Random.value * 6.28f;
                gullR[i] = r * Random.Range(0.35f, 0.9f);
                gullH[i] = Random.Range(1.4f, 2.2f);
                gullSpeed[i] = Random.Range(0.18f, 0.3f) * (Random.value < 0.5f ? 1 : -1);
            }

            var spark = GameAssets.Mat("Sparkle", new Color(1f, 1f, 1f, 0.75f), unlit: true, transparent: true);
            int n = 30;
            sparks = new Transform[n]; sparkT = new float[n];
            for (int i = 0; i < n; i++)
            {
                var s = GameAssets.Prim(PrimitiveType.Quad, transform, spark);
                s.transform.localRotation = Quaternion.Euler(90, Random.Range(-15f, 15f), 0);
                sparks[i] = s.transform;
                sparkT[i] = Random.value * 2.6f;
                Place(i);
            }
        }

        void Place(int i)
        {
            // Outside the board, on the open sea plane.
            float a = Random.value * 6.28f, d = radius * Random.Range(1.15f, 2.2f);
            sparks[i].localPosition = new Vector3(Mathf.Cos(a) * d, 0.07f, Mathf.Sin(a) * d);
        }

        void Update()
        {
            float t = Time.time;
            for (int i = 0; i < gulls.Length; i++)
            {
                float p = gullPhase[i] + t * gullSpeed[i];
                var pos = new Vector3(Mathf.Cos(p) * gullR[i], gullH[i] + Mathf.Sin(t * 1.3f + i) * 0.08f, Mathf.Sin(p) * gullR[i]);
                var fwd = new Vector3(-Mathf.Sin(p), 0, Mathf.Cos(p)) * Mathf.Sign(gullSpeed[i]);
                gulls[i].localPosition = pos;
                gulls[i].localRotation = Quaternion.LookRotation(fwd) * Quaternion.Euler(0, 0, Mathf.Sin(t * 2f + i) * 8f);
                // flap
                float flap = Mathf.Sin(t * 9f + i * 2f) * 22f;
                for (int c = 0; c < 2; c++)
                {
                    int s = c == 0 ? -1 : 1;
                    gulls[i].GetChild(c).localRotation = Quaternion.Euler(0, 0, -s * (18f + flap));
                }
            }
            for (int i = 0; i < sparks.Length; i++)
            {
                sparkT[i] += Time.deltaTime;
                float k = sparkT[i] / 2.6f;
                if (k >= 1f) { sparkT[i] = 0; Place(i); k = 0; }
                float sz = Mathf.Sin(k * Mathf.PI);
                sparks[i].localScale = new Vector3(0.5f * sz, 0.05f * sz, 1);
                sparks[i].localPosition += new Vector3(0.25f, 0, 0.1f) * Time.deltaTime;
            }
        }
    }
}
