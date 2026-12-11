using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fener
{
    /// Axial hex coordinate (q, r). Like a chess square name, but for a honeycomb.
    [Serializable]
    public struct Hex : IEquatable<Hex>
    {
        public int q, r;
        public Hex(int q, int r) { this.q = q; this.r = r; }

        public int S => -q - r;

        public static readonly Hex[] Dirs =
        {
            new Hex(1, 0), new Hex(1, -1), new Hex(0, -1),
            new Hex(-1, 0), new Hex(-1, 1), new Hex(0, 1)
        };

        public static Hex operator +(Hex a, Hex b) => new Hex(a.q + b.q, a.r + b.r);
        public static Hex operator -(Hex a, Hex b) => new Hex(a.q - b.q, a.r - b.r);
        public static bool operator ==(Hex a, Hex b) => a.q == b.q && a.r == b.r;
        public static bool operator !=(Hex a, Hex b) => !(a == b);

        public bool Equals(Hex o) => this == o;
        public override bool Equals(object o) => o is Hex h && this == h;
        public override int GetHashCode() => q * 73856093 ^ r * 19349663;
        public override string ToString() => $"({q},{r})";

        public int Length => (Mathf.Abs(q) + Mathf.Abs(r) + Mathf.Abs(S)) / 2;
        public static int Distance(Hex a, Hex b) => (a - b).Length;

        public IEnumerable<Hex> Neighbors()
        {
            foreach (var d in Dirs) yield return this + d;
        }

        public static IEnumerable<Hex> Range(Hex c, int radius)
        {
            for (int dq = -radius; dq <= radius; dq++)
                for (int dr = Mathf.Max(-radius, -dq - radius); dr <= Mathf.Min(radius, -dq + radius); dr++)
                    yield return new Hex(c.q + dq, c.r + dr);
        }

        /// Fractional axial -> nearest hex (cube rounding).
        public static Hex Round(float fq, float fr)
        {
            float fs = -fq - fr;
            int q = Mathf.RoundToInt(fq), r = Mathf.RoundToInt(fr), s = Mathf.RoundToInt(fs);
            float dq = Mathf.Abs(q - fq), dr = Mathf.Abs(r - fr), ds = Mathf.Abs(s - fs);
            if (dq > dr && dq > ds) q = -r - s;
            else if (dr > ds) r = -q - s;
            return new Hex(q, r);
        }
    }

    /// Converts between hex coords and world positions. Supports pointy- and flat-top
    /// tiles, chosen at runtime from the actual model's shape.
    public class HexLayout
    {
        public readonly float size;
        public readonly bool pointy;
        static readonly float S3 = Mathf.Sqrt(3f);

        public HexLayout(float size, bool pointy) { this.size = size; this.pointy = pointy; }

        public Vector3 ToWorld(Hex h)
        {
            if (pointy) return new Vector3(size * S3 * (h.q + h.r / 2f), 0, -size * 1.5f * h.r);
            return new Vector3(size * 1.5f * h.q, 0, -size * S3 * (h.r + h.q / 2f));
        }

        public Hex FromWorld(Vector3 p)
        {
            float x = p.x, z = -p.z;
            if (pointy)
            {
                float fq = (S3 / 3f * x - 1f / 3f * z) / size;
                float fr = (2f / 3f * z) / size;
                return Hex.Round(fq, fr);
            }
            else
            {
                float fq = (2f / 3f * x) / size;
                float fr = (-1f / 3f * x + S3 / 3f * z) / size;
                return Hex.Round(fq, fr);
            }
        }
    }
}
