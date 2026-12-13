using System.Collections.Generic;
using UnityEngine;

namespace BeachPleaseGo.UI
{
    /// <summary>
    /// Anti-aliased procedural SDF sprites (9-sliced rounded rectangles, crisp rounded borders, circles,
    /// dashed/solid radar rings, gradients, geometric glyphs) plus cached Resources/UI Figma PNG loader.
    /// Guarantees crisp vector-grade UI on every Android DPI with zero missing Unicode tofu glyphs.
    /// </summary>
    public static class BpgSprites
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Sprite> FigmaSprites = new Dictionary<string, Sprite>();

        /// <summary>Loads an exported Figma PNG from Assets/_Project/Resources/UI/&lt;name&gt;.png safely regardless of TextureImporter mode.</summary>
        public static Sprite LoadFigma(string assetName)
        {
            if (string.IsNullOrEmpty(assetName)) return null;
            if (FigmaSprites.TryGetValue(assetName, out var cached)) return cached;

            string path = "UI/" + assetName;
            var sprite = Resources.Load<Sprite>(path);
            if (sprite == null)
            {
                var tex = Resources.Load<Texture2D>(path);
                if (tex != null)
                {
                    sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                    sprite.name = assetName;
                }
            }

            if (sprite != null) FigmaSprites[assetName] = sprite;
            return sprite;
        }

        /// <summary>9-sliced anti-aliased rounded rectangle (white, tint with Image.color).</summary>
        public static Sprite RoundedRect(int radiusPx)
        {
            radiusPx = Mathf.Clamp(radiusPx, 2, 128);
            string key = $"rrect_{radiusPx}";
            if (Cache.TryGetValue(key, out var s)) return s;

            int size = Mathf.Max(radiusPx * 2 + 8, 32);
            var tex = NewTex(size, size);
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            float r = radiusPx;

            for (int y = 0; y < size; y++)
            {
                float dy = Mathf.Abs((y + 0.5f) - half) - (half - r);
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) - half) - (half - r);
                    float dist = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                                 + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
                    float alpha = Mathf.Clamp01(0.5f - dist);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            int b = radiusPx + 2;
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            Cache[key] = s;
            return s;
        }

        /// <summary>9-sliced crisp anti-aliased rounded outline stroke (transparent interior).</summary>
        public static Sprite RoundedBorder(int radiusPx, int thicknessPx = 3)
        {
            radiusPx = Mathf.Clamp(radiusPx, 4, 128);
            thicknessPx = Mathf.Clamp(thicknessPx, 2, 12);
            string key = $"rborder_{radiusPx}_{thicknessPx}";
            if (Cache.TryGetValue(key, out var s)) return s;

            int size = Mathf.Max(radiusPx * 2 + 12, 40);
            var tex = NewTex(size, size);
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            float r = radiusPx;
            float t = thicknessPx;

            for (int y = 0; y < size; y++)
            {
                float dy = Mathf.Abs((y + 0.5f) - half) - (half - r);
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) - half) - (half - r);
                    float dist = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                                 + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
                    // Inside outer edge (dist <= 0) and outside inner edge (dist >= -t)
                    float outerA = Mathf.Clamp01(0.5f - dist);
                    float innerA = Mathf.Clamp01(dist + t + 0.5f);
                    float alpha = Mathf.Min(outerA, innerA);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            int b = radiusPx + 2;
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            Cache[key] = s;
            return s;
        }

        /// <summary>Smooth anti-aliased solid circle (128x128).</summary>
        public static Sprite Circle()
        {
            const string key = "circle_128";
            if (Cache.TryGetValue(key, out var s)) return s;

            const int size = 128;
            var tex = NewTex(size, size);
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            float r = half - 1.5f;

            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) - half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - r;
                    float alpha = Mathf.Clamp01(0.5f - dist);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            Cache[key] = s;
            return s;
        }

        /// <summary>Anti-aliased circular outline ring (solid or dashed) for sonar waves &amp; pulsing beacon halos.</summary>
        public static Sprite CircleRing(int thicknessPx = 4, bool dashed = false, int dashCount = 18, int size = 256)
        {
            string key = $"ring_{thicknessPx}_{dashed}_{dashCount}_{size}";
            if (Cache.TryGetValue(key, out var s)) return s;

            var tex = NewTex(size, size);
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            float outerR = half - 2f;
            float innerR = outerR - thicknessPx;

            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) - half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float aOuter = Mathf.Clamp01(outerR - d + 0.5f);
                    float aInner = Mathf.Clamp01(d - innerR + 0.5f);
                    float alpha = Mathf.Min(aOuter, aInner);

                    if (dashed && alpha > 0.001f)
                    {
                        float angle = Mathf.Atan2(dy, dx); // -PI..PI
                        float norm = (angle + Mathf.PI) / (2f * Mathf.PI);
                        float phase = (norm * dashCount) % 1f;
                        // 58% dash, 42% gap with soft edges
                        float dashA = Mathf.Clamp01((0.58f - phase) * 18f) * Mathf.Clamp01(phase * 18f);
                        alpha *= dashA;
                    }

                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            Cache[key] = s;
            return s;
        }

        /// <summary>Smooth directional radar cone for Player Beacon.</summary>
        public static Sprite RadarCone()
        {
            const string key = "radar_cone";
            if (Cache.TryGetValue(key, out var s)) return s;

            const int size = 160;
            var tex = NewTex(size, size);
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            float maxR = half - 2f;

            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) - half; // +y is UP in Unity textures
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dy <= 0f || d > maxR)
                    {
                        pixels[y * size + x] = new Color32(255, 255, 255, 0);
                        continue;
                    }
                    float angFromUp = Mathf.Abs(Mathf.Atan2(dx, dy)); // 0 is straight up
                    float coneHalfAngle = 0.58f; // ~33 deg
                    float angFade = Mathf.Clamp01((coneHalfAngle - angFromUp) * 14f);
                    float radFade = Mathf.Clamp01(1f - (d / maxR)) * Mathf.Clamp01((d - 10f) * 0.1f);
                    float alpha = angFade * radFade * 0.85f;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            Cache[key] = s;
            return s;
        }

        /// <summary>Smooth horizontal 2-color gradient sprite (128x8).</summary>
        public static Sprite HorizontalGradient(Color left, Color right, string tag)
        {
            string key = $"hgrad_{tag}";
            if (Cache.TryGetValue(key, out var s)) return s;

            const int w = 128, h = 4;
            var tex = NewTex(w, h);
            var pixels = new Color[w * h];
            for (int x = 0; x < w; x++)
            {
                var c = Color.Lerp(left, right, x / (float)(w - 1));
                for (int y = 0; y < h; y++) pixels[y * w + x] = c;
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            Cache[key] = s;
            return s;
        }

        /// <summary>Smooth vertical 2-color gradient sprite (4x128), top -> bottom.</summary>
        public static Sprite VerticalGradient(Color top, Color bottom, string tag)
        {
            string key = $"vgrad_{tag}";
            if (Cache.TryGetValue(key, out var s)) return s;

            const int w = 4, h = 128;
            var tex = NewTex(w, h);
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                // y = 0 is bottom, y = h-1 is top in Unity Texture2D
                var c = Color.Lerp(bottom, top, y / (float)(h - 1));
                for (int x = 0; x < w; x++) pixels[y * w + x] = c;
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            Cache[key] = s;
            return s;
        }

        /// <summary>Crisp white Play triangle icon (64x64).</summary>
        public static Sprite PlayIcon()
        {
            const string key = "icon_play";
            if (Cache.TryGetValue(key, out var s)) return s;

            const int size = 64;
            var tex = NewTex(size, size);
            var pixels = new Color32[size * size];
            Vector2 a = new Vector2(20f, 13f);
            Vector2 b = new Vector2(20f, 51f);
            Vector2 c = new Vector2(50f, 32f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = SignedDistTriangle(new Vector2(x + 0.5f, y + 0.5f), a, b, c);
                    float alpha = Mathf.Clamp01(0.5f - d);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            Cache[key] = s;
            return s;
        }

        /// <summary>Crisp white Pause bars icon (64x64).</summary>
        public static Sprite PauseIcon()
        {
            const string key = "icon_pause";
            if (Cache.TryGetValue(key, out var s)) return s;

            const int size = 64;
            var tex = NewTex(size, size);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d1 = SdBox(new Vector2(x + 0.5f - 23f, y + 0.5f - 32f), new Vector2(4.5f, 16f), 2.5f);
                    float d2 = SdBox(new Vector2(x + 0.5f - 41f, y + 0.5f - 32f), new Vector2(4.5f, 16f), 2.5f);
                    float alpha = Mathf.Clamp01(0.5f - Mathf.Min(d1, d2));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            Cache[key] = s;
            return s;
        }

        /// <summary>Crisp white 5-point star icon (64x64) for Legendary beacons, Quests, and Streak stars.</summary>
        public static Sprite StarIcon()
        {
            const string key = "icon_star";
            if (Cache.TryGetValue(key, out var s)) return s;

            const int size = 64;
            var tex = NewTex(size, size);
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            Vector2[] verts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float rad = i % 2 == 0 ? 25f : 10.5f;
                float ang = Mathf.PI * 0.5f + i * (Mathf.PI / 5f);
                verts[i] = new Vector2(half + Mathf.Cos(ang) * rad, half + Mathf.Sin(ang) * rad);
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = SdPolygon(new Vector2(x + 0.5f, y + 0.5f), verts);
                    float alpha = Mathf.Clamp01(0.5f - d);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            Cache[key] = s;
            return s;
        }

        /// <summary>Crisp white geometric diamond icon (64x64) for Artist Index tile.</summary>
        public static Sprite DiamondIcon()
        {
            const string key = "icon_diamond";
            if (Cache.TryGetValue(key, out var s)) return s;

            const int size = 64;
            var tex = NewTex(size, size);
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float dy = Mathf.Abs((y + 0.5f) - half);
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) - half);
                    float manhattan = (dx + dy) * 0.7071f;
                    float outer = Mathf.Min(Mathf.Clamp01(19f - manhattan), Mathf.Clamp01(manhattan - 14.5f));
                    float inner = Mathf.Clamp01(6.5f - manhattan);
                    float alpha = Mathf.Clamp01(Mathf.Max(outer, inner));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            Cache[key] = s;
            return s;
        }

        /// <summary>Crisp white concentric target icon (64x64) for Nearby Drops tile.</summary>
        public static Sprite TargetIcon()
        {
            const string key = "icon_target";
            if (Cache.TryGetValue(key, out var s)) return s;

            const int size = 64;
            var tex = NewTex(size, size);
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) - half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ring = Mathf.Min(Mathf.Clamp01(22f - d), Mathf.Clamp01(d - 17.5f));
                    float dot = Mathf.Clamp01(8.5f - d);
                    float alpha = Mathf.Clamp01(Mathf.Max(ring, dot));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            Cache[key] = s;
            return s;
        }

        /// <summary>Crisp white musical note icon (64x64) for Saved Gallery tile &amp; Discovered map pin.</summary>
        public static Sprite MusicNoteIcon()
        {
            const string key = "icon_note";
            if (Cache.TryGetValue(key, out var s)) return s;

            const int size = 64;
            var tex = NewTex(size, size);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float head1 = Vector2.Distance(p, new Vector2(20f, 18f)) - 6.8f;
                    float head2 = Vector2.Distance(p, new Vector2(44f, 22f)) - 6.8f;
                    float stem1 = SdBox(p - new Vector2(25f, 34f), new Vector2(2.4f, 16f), 1f);
                    float stem2 = SdBox(p - new Vector2(49f, 37f), new Vector2(2.4f, 15f), 1f);
                    float beam = SdSegment(p, new Vector2(25f, 49f), new Vector2(49f, 52f)) - 3.2f;
                    float d = Mathf.Min(Mathf.Min(head1, head2), Mathf.Min(Mathf.Min(stem1, stem2), beam));
                    float alpha = Mathf.Clamp01(0.5f - d);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            Cache[key] = s;
            return s;
        }

        /// <summary>Crisp white left chevron icon (48x48) for Back buttons.</summary>
        public static Sprite BackChevronIcon()
        {
            const string key = "icon_chevron_left";
            if (Cache.TryGetValue(key, out var s)) return s;

            const int size = 48;
            var tex = NewTex(size, size);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d1 = SdSegment(p, new Vector2(30f, 36f), new Vector2(18f, 24f)) - 2.6f;
                    float d2 = SdSegment(p, new Vector2(18f, 24f), new Vector2(30f, 12f)) - 2.6f;
                    float alpha = Mathf.Clamp01(0.5f - Mathf.Min(d1, d2));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            Cache[key] = s;
            return s;
        }

        private static Texture2D NewTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            return tex;
        }

        private static float SdBox(Vector2 p, Vector2 b, float r)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x) - b.x + r, Mathf.Abs(p.y) - b.y + r);
            return Mathf.Sqrt(Mathf.Max(q.x, 0f) * Mathf.Max(q.x, 0f) + Mathf.Max(q.y, 0f) * Mathf.Max(q.y, 0f))
                   + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        }

        private static float SdSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude;
        }

        private static float SignedDistTriangle(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
        {
            Vector2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2;
            Vector2 v0 = p - p0, v1 = p - p1, v2 = p - p2;
            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            Vector2 d = Vector2.Min(
                Vector2.Min(
                    new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                    new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
                new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));
            return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
        }

        private static float SdPolygon(Vector2 p, Vector2[] v)
        {
            float d = Vector2.Dot(p - v[0], p - v[0]);
            float s = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                Vector2 e = v[j] - v[i];
                Vector2 w = p - v[i];
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                d = Mathf.Min(d, Vector2.Dot(b, b));
                bool c1 = p.y >= v[i].y;
                bool c2 = p.y < v[j].y;
                bool c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s *= -1f;
            }
            return s * Mathf.Sqrt(d);
        }
    }
}
