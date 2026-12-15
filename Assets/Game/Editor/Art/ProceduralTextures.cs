using UnityEngine;

namespace ThreadPuzzle.EditorTools.Art
{
    /// <summary>Placeholder art painted in code: knit stitches, wound yarn, twisted thread, UI shapes, gradients.</summary>
    public static class ProceduralTextures
    {
        private const float TwoPi = Mathf.PI * 2f;

        /// <summary>
        /// Tileable knit (stockinette) height field: columns of V stitches, each V = two plump, slanted loops.
        /// Narrow legs leave a dark groove between columns, so it reads as knitting, not zig-zag stripes.
        /// </summary>
        public static float[] KnitHeight(int size, int columns, int rows)
        {
            float[] height = new float[size * size];
            float cellW = 1f / columns;
            float cellH = 1f / rows;
            const float LegAngle = 0.45f;
            const float LegOffset = 0.2f;
            float cos = Mathf.Cos(LegAngle);
            float sin = Mathf.Sin(LegAngle);
            float longAxis = cellH * 0.7f;
            float shortAxis = cellW * 0.21f;

            for (int py = 0; py < size; py++)
            {
                for (int px = 0; px < size; px++)
                {
                    float u = (px + 0.5f) / size;
                    float v = (py + 0.5f) / size;
                    float best = 0f;
                    for (int c = -1; c <= columns; c++)
                    {
                        for (int r = -1; r <= rows; r++)
                        {
                            float cx = (c + 0.5f) * cellW;
                            float cy = (r + 0.5f) * cellH;
                            best = Mathf.Max(best, Leg(u, v, cx - (cellW * LegOffset), cy, cos, -sin, longAxis, shortAxis));
                            best = Mathf.Max(best, Leg(u, v, cx + (cellW * LegOffset), cy, cos, sin, longAxis, shortAxis));
                        }
                    }

                    height[(py * size) + px] = best;
                }
            }

            return height;
        }

        private static float Leg(float u, float v, float cx, float cy, float cos, float sin, float a, float b)
        {
            float dx = u - cx;
            float dy = v - cy;
            float along = (dx * sin) + (dy * cos);
            float across = (dx * cos) - (dy * sin);
            float d = ((along * along) / (a * a)) + ((across * across) / (b * b));
            if (d >= 1f)
            {
                return 0f;
            }

            // Plump loop with twisted plies: slanted grooves across the leg like real spun yarn.
            float dome = Mathf.Sqrt(1f - d);
            float plies = Mathf.Abs(Mathf.Sin((((along / a) * 3.2f) + ((across / b) * 0.9f)) * Mathf.PI));
            float twist = Mathf.Lerp(0.72f, 1f, Mathf.Pow(plies, 0.6f));
            return dome * twist;
        }

        /// <summary>
        /// Round yarn tube (u = along the thread, v = around it): `plies` strands twisted into a helix, grooves between
        /// them and fine fibre streaks along each strand. Wraps seamlessly in both directions.
        /// </summary>
        public static float[] YarnTubeHeight(int width, int height, int twists, int plies)
        {
            float[] result = new float[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    float v = (float)y / height;
                    float phase = (u * twists) + (v * plies);
                    float strand = Mathf.Pow(Mathf.Abs(Mathf.Sin(phase * Mathf.PI)), 0.5f);
                    float fibre = 0.9f + (0.1f * Mathf.Sin(((phase * 7f) - (v * 2f)) * TwoPi));
                    result[(y * width) + x] = strand * fibre;
                }
            }

            return result;
        }

        /// <summary>
        /// SOFT yarn tube (u = along, v = around): `plies` strands twisted together with shallow, rounded grooves
        /// (cosine profile, never a sharp dark line) plus faint fibre streaks. Reads as soft spun yarn, not rope.
        /// </summary>
        public static float[] SoftYarnHeight(int width, int height, int twists, int plies)
        {
            float[] result = new float[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    float v = (float)y / height;
                    float phase = (u * twists) + (v * plies);
                    float strand = 0.5f + (0.5f * Mathf.Cos(phase * TwoPi));
                    float fibre = 0.95f + (0.05f * Mathf.Sin(((phase * 9f) - (v * 3f)) * TwoPi));
                    result[(y * width) + x] = Mathf.Lerp(0.55f, 1f, strand) * fibre;
                }
            }

            return result;
        }

        /// <summary>Albedo for a non-square height field.</summary>
        public static Texture2D AlbedoFromHeight(float[] height, int width, int rows, float dark, float bright)
        {
            Texture2D tex = new(width, rows, TextureFormat.RGBA32, true);
            Color32[] pixels = new Color32[width * rows];
            for (int i = 0; i < pixels.Length; i++)
            {
                byte b = (byte)(Mathf.Clamp01(Mathf.Lerp(dark, bright, Mathf.Pow(height[i], 0.7f))) * 255f);
                pixels[i] = new Color32(b, b, b, 255);
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        /// <summary>Normal map for a non-square, wrapping height field.</summary>
        public static Texture2D NormalFromHeight(float[] height, int width, int rows, float strength)
        {
            Texture2D tex = new(width, rows, TextureFormat.RGBA32, true);
            Color32[] pixels = new Color32[width * rows];
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = height[(y * width) + ((x + 1) % width)] - height[(y * width) + ((x - 1 + width) % width)];
                    float dy = height[(((y + 1) % rows) * width) + x] - height[(((y - 1 + rows) % rows) * width) + x];
                    Vector3 n = new Vector3(-dx * strength, -dy * strength, 1f).normalized;
                    pixels[(y * width) + x] = new Color32(ToByte(n.x), ToByte(n.y), ToByte(n.z), 255);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        /// <summary>Wound yarn on a cylinder (u = around, v = along axis): tight slanted bands.</summary>
        public static float[] WoundHeight(int size, int bands)
        {
            float[] height = new float[size * size];
            for (int py = 0; py < size; py++)
            {
                for (int px = 0; px < size; px++)
                {
                    float u = (float)px / size;
                    float v = (float)py / size;
                    float phase = (v * bands) + (u * 2f);
                    float band = Mathf.Abs(Mathf.Sin(phase * Mathf.PI));
                    float fibre = 0.9f + (0.1f * Mathf.Sin((u * 40f + v * 7f) * TwoPi));
                    height[(py * size) + px] = Mathf.Pow(band, 0.55f) * fibre;
                }
            }

            return height;
        }

        /// <summary>Grey albedo from a height field: dark crevices, bright loop tops.</summary>
        public static Texture2D AlbedoFromHeight(float[] height, int size, float dark, float bright)
        {
            Texture2D tex = new(size, size, TextureFormat.RGBA32, true);
            Color32[] pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                float g = Mathf.Lerp(dark, bright, Mathf.Pow(height[i], 0.7f));
                byte b = (byte)(Mathf.Clamp01(g) * 255f);
                pixels[i] = new Color32(b, b, b, 255);
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        /// <summary>Tangent-space normal map (wrapping Sobel) from a height field.</summary>
        public static Texture2D NormalFromHeight(float[] height, int size, float strength)
        {
            Texture2D tex = new(size, size, TextureFormat.RGBA32, true);
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Sample(height, size, x + 1, y) - Sample(height, size, x - 1, y);
                    float dy = Sample(height, size, x, y + 1) - Sample(height, size, x, y - 1);
                    Vector3 n = new Vector3(-dx * strength, -dy * strength, 1f).normalized;
                    pixels[(y * size) + x] = new Color32(ToByte(n.x), ToByte(n.y), ToByte(n.z), 255);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        /// <summary>
        /// Yarn strip (u = along, v = across): 2-ply twisted yarn. Each tile holds `twists` slanted plies with dark
        /// grooves between them, fine fibre streaks along each ply, and darker edges so the strand reads as round.
        /// </summary>
        public static Texture2D Thread(int width, int height, int twists)
        {
            Texture2D tex = new(width, height, TextureFormat.RGBA32, true);
            Color32[] pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    float v = (y + 0.5f) / height;
                    float across = (v * 2f) - 1f;
                    float phase = (u * twists) + (v * 0.9f);
                    float ply = Mathf.Abs(Mathf.Sin(phase * Mathf.PI));
                    float plyShape = Mathf.Pow(ply, 0.45f);
                    float fibres = 0.88f + (0.12f * Mathf.Sin(((phase * 9f) + (v * 3f)) * TwoPi));
                    float round = Mathf.Sqrt(Mathf.Clamp01(1f - (across * across)));
                    float g = Mathf.Lerp(0.28f, 1f, plyShape * fibres) * Mathf.Lerp(0.45f, 1f, round);
                    byte b = (byte)(Mathf.Clamp01(g) * 255f);
                    byte a = (byte)(Mathf.Clamp01(round * 3f) * 255f);
                    pixels[(y * width) + x] = new Color32(b, b, b, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        /// <summary>
        /// Vertical gradient with a soft glow behind the figure. Dithered (+/- about one 8-bit step of noise) so the
        /// slow gradient never shows stair-step bands on screen.
        /// </summary>
        public static Texture2D Background(int size, Color top, Color bottom, Color glow, Vector2 glowCentre, float glowRadius)
        {
            Texture2D tex = new(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / (size - 1);
                    float v = (float)y / (size - 1);
                    Color c = Color.Lerp(bottom, top, v);
                    float d = Vector2.Distance(new Vector2(u, v), glowCentre) / glowRadius;
                    float g = Mathf.Clamp01(1f - d);
                    c = Color.Lerp(c, glow, g * g * glow.a);
                    float dither = (Hash01(x, y) + Hash01(y + size, x + size) - 1f) / byte.MaxValue;
                    c.r += dither;
                    c.g += dither;
                    c.b += dither;
                    c.a = 1f;
                    pixels[(y * size) + x] = c;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        /// <summary>Repeatable white noise in 0..1 for a pixel (same input = same value, so re-generating gives the same texture).</summary>
        private static float Hash01(int x, int y)
        {
            float n = Mathf.Sin((x * 12.9898f) + (y * 78.233f)) * 43758.5453f;
            return n - Mathf.Floor(n);
        }

        /// <summary>Rounded square: translucent fill with a brighter rim (rack slot frame).</summary>
        public static Texture2D RoundedFrame(int size, float cornerRadius, float rimWidth, float fillAlpha, float rimAlpha)
        {
            Texture2D tex = new(size, size, TextureFormat.RGBA32, true);
            Color32[] pixels = new Color32[size * size];
            float half = 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new(((x + 0.5f) / size) - half, ((y + 0.5f) / size) - half);
                    float sd = RoundedBoxDistance(p, new Vector2(half - 0.01f, half - 0.01f), cornerRadius);
                    float inside = Mathf.Clamp01(-sd * size * 0.75f);
                    float rim = Mathf.Clamp01(1f - (Mathf.Abs(sd + (rimWidth * half)) / (rimWidth * half)));
                    float a = inside * Mathf.Lerp(fillAlpha, rimAlpha, rim);
                    pixels[(y * size) + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        /// <summary>Radial soft dot (particles, blob shadow).</summary>
        public static Texture2D SoftDot(int size, float power)
        {
            Texture2D tex = new(size, size, TextureFormat.RGBA32, true);
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new((((x + 0.5f) / size) * 2f) - 1f, (((y + 0.5f) / size) * 2f) - 1f);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - p.magnitude), power);
                    pixels[(y * size) + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        /// <summary>A short curly yarn fibre (white, alpha) for fluff particles.</summary>
        public static Texture2D Curl(int size, float thickness)
        {
            Texture2D tex = new(size, size, TextureFormat.RGBA32, true);
            float[] alpha = new float[size * size];
            const int Steps = 220;
            for (int s = 0; s <= Steps; s++)
            {
                float t = (float)s / Steps;
                float x = 0.12f + (0.76f * t);
                float y = 0.5f + (0.2f * Mathf.Sin(t * TwoPi * 1.25f)) + (0.05f * Mathf.Sin(t * TwoPi * 3.5f));
                float r = thickness * Mathf.Lerp(0.35f, 1f, Mathf.Sin(t * Mathf.PI));
                Stamp(alpha, size, x * size, y * size, r * size);
            }

            Color32[] pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha[i]) * 255f));
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        private static void Stamp(float[] alpha, int size, float cx, float cy, float radius)
        {
            int min = Mathf.FloorToInt(-radius - 1f);
            int max = Mathf.CeilToInt(radius + 1f);
            for (int dy = min; dy <= max; dy++)
            {
                for (int dx = min; dx <= max; dx++)
                {
                    int x = Mathf.RoundToInt(cx) + dx;
                    int y = Mathf.RoundToInt(cy) + dy;
                    if (x < 0 || y < 0 || x >= size || y >= size)
                    {
                        continue;
                    }

                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    int i = (y * size) + x;
                    alpha[i] = Mathf.Max(alpha[i], a);
                }
            }
        }

        private static float RoundedBoxDistance(Vector2 p, Vector2 halfSize, float radius)
        {
            Vector2 q = new(Mathf.Abs(p.x) - halfSize.x + radius, Mathf.Abs(p.y) - halfSize.y + radius);
            Vector2 outside = new(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f));
            return outside.magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        private static float Sample(float[] height, int size, int x, int y)
        {
            x = ((x % size) + size) % size;
            y = ((y % size) + size) % size;
            return height[(y * size) + x];
        }

        private static byte ToByte(float n) => (byte)Mathf.Clamp(((n * 0.5f) + 0.5f) * 255f, 0f, 255f);
    }
}
