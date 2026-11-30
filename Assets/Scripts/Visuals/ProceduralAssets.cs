using System;
using System.Collections.Generic;
using UnityEngine;

namespace TicTacToe.Visuals
{
    /// <summary>
    /// Generates crisp anti-aliased Signed Distance Field (SDF) sprites at runtime.
    /// Eliminates external texture dependencies while maintaining sharp edges at any resolution.
    /// </summary>
    public sealed class ProceduralAssets : IDisposable
    {
        public Sprite RoundedRect { get; }
        public Sprite RoundedOutline { get; }
        public Sprite SoftShadow { get; }
        public Sprite CircleSolid { get; }
        public Sprite CircleGlow { get; }
        public Sprite RingO { get; }
        public Sprite CapsuleLine { get; }

        public Sprite IconSoundOn { get; }
        public Sprite IconSoundOff { get; }
        public Sprite IconTheme { get; }
        public Sprite IconBrain { get; }
        public Sprite IconReset { get; }

        private readonly List<UnityEngine.Object> _ownedObjects = new List<UnityEngine.Object>();

        public ProceduralAssets()
        {
            RoundedRect = CreateRoundedRectSprite(128, radius: 24f, borderWidth: 0f, borderSlice: 32f);
            RoundedOutline = CreateRoundedRectSprite(128, radius: 24f, borderWidth: 2.5f, borderSlice: 32f);
            SoftShadow = CreateSoftShadowSprite(128, radius: 28f, blur: 26f, borderSlice: 44f);
            CircleSolid = CreateCircleSolidSprite(128);
            CircleGlow = CreateCircleGlowSprite(128);
            RingO = CreateRingSprite(384, innerRatio: 0.59f, outerRatio: 0.77f);
            CapsuleLine = CreateCapsuleSprite(256, 48);

            IconSoundOn = CreateSoundIcon(96, muted: false);
            IconSoundOff = CreateSoundIcon(96, muted: true);
            IconTheme = CreateThemeIcon(96);
            IconBrain = CreateAnalysisIcon(96);
            IconReset = CreateResetIcon(96);
        }

        public void Dispose()
        {
            for (int i = 0; i < _ownedObjects.Count; i++)
            {
                if (_ownedObjects[i] != null)
                {
                    UnityEngine.Object.Destroy(_ownedObjects[i]);
                }
            }

            _ownedObjects.Clear();
        }

        private Sprite RegisterTextureAndSprite(Texture2D tex, Vector2 pivot, Vector4 border, bool useMipmaps = false)
        {
            tex.filterMode = useMipmaps ? FilterMode.Trilinear : FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply(useMipmaps, true);

            var rect = new Rect(0, 0, tex.width, tex.height);
            Sprite sprite = Sprite.Create(tex, rect, pivot, 100f, 0, SpriteMeshType.FullRect, border);

            _ownedObjects.Add(tex);
            _ownedObjects.Add(sprite);
            return sprite;
        }

        private static float SdfRoundedBox(Vector2 p, Vector2 halfSize, float radius)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - halfSize + new Vector2(radius, radius);
            float outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude;
            float inside = Mathf.Min(Mathf.Max(q.x, q.y), 0f);
            return outside + inside - radius;
        }

        private static float SdfSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float denom = Vector2.Dot(ba, ba);
            float h = denom > 1e-6f ? Mathf.Clamp01(Vector2.Dot(pa, ba) / denom) : 0f;
            return (pa - ba * h).magnitude;
        }

        private static float SdfCircle(Vector2 p, Vector2 center, float radius)
        {
            return (p - center).magnitude - radius;
        }

        private static float AaCoverage(float signedDist, float aaWidth = 1.25f)
        {
            return Mathf.Clamp01(0.5f - signedDist / aaWidth);
        }

        private Sprite CreateRoundedRectSprite(int size, float radius, float borderWidth, float borderSlice)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];

            float half = size * 0.5f;
            Vector2 boxHalf = new Vector2(half - 2f, half - 2f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    float d = SdfRoundedBox(p, boxHalf, radius);

                    float alpha;
                    if (borderWidth > 0f)
                    {
                        float outer = AaCoverage(d);
                        float inner = AaCoverage(d + borderWidth);
                        alpha = Mathf.Clamp01(outer - inner);
                    }
                    else
                    {
                        alpha = AaCoverage(d);
                    }

                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTextureAndSprite(tex, new Vector2(0.5f, 0.5f), new Vector4(borderSlice, borderSlice, borderSlice, borderSlice));
        }

        private Sprite CreateSoftShadowSprite(int size, float radius, float blur, float borderSlice)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];

            float half = size * 0.5f;
            Vector2 boxHalf = new Vector2(half - blur, half - blur);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    float d = SdfRoundedBox(p, boxHalf, radius);
                    float t = Mathf.Clamp01(1f - Mathf.Max(d, 0f) / blur);
                    float alpha = t * t * (3f - 2f * t);
                    if (d < 0f)
                    {
                        alpha = 1f;
                    }

                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTextureAndSprite(tex, new Vector2(0.5f, 0.5f), new Vector4(borderSlice, borderSlice, borderSlice, borderSlice));
        }

        private Sprite CreateCircleSolidSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];

            float half = size * 0.5f;
            float radius = half - 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    float d = p.magnitude - radius;
                    byte a = (byte)Mathf.RoundToInt(AaCoverage(d) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTextureAndSprite(tex, new Vector2(0.5f, 0.5f), Vector4.zero);
        }

        private Sprite CreateCircleGlowSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];

            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    float dist = Mathf.Clamp01(p.magnitude / half);
                    float alpha = Mathf.Pow(1f - dist, 2.2f);
                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTextureAndSprite(tex, new Vector2(0.5f, 0.5f), Vector4.zero);
        }

        private Sprite CreateRingSprite(int size, float innerRatio, float outerRatio)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var pixels = new Color32[size * size];

            float half = size * 0.5f;
            float innerR = half * innerRatio;
            float outerR = half * outerRatio;
            float midR = (innerR + outerR) * 0.5f;
            float halfThick = (outerR - innerR) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    float d = Mathf.Abs(p.magnitude - midR) - halfThick;
                    byte a = (byte)Mathf.RoundToInt(AaCoverage(d, 1.8f) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTextureAndSprite(tex, new Vector2(0.5f, 0.5f), Vector4.zero, useMipmaps: true);
        }

        private Sprite CreateCapsuleSprite(int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, true);
            var pixels = new Color32[width * height];

            float halfH = height * 0.5f;
            float r = halfH - 2f;
            Vector2 a = new Vector2(r + 2f, halfH);
            Vector2 b = new Vector2(width - r - 2f, halfH);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = SdfSegment(p, a, b) - r;
                    byte alpha = (byte)Mathf.RoundToInt(AaCoverage(d, 1.6f) * 255f);
                    pixels[y * width + x] = new Color32(255, 255, 255, alpha);
                }
            }

            tex.SetPixels32(pixels);
            float capSlice = halfH;
            return RegisterTextureAndSprite(tex, new Vector2(0.5f, 0.5f), new Vector4(capSlice, 0f, capSlice, 0f), useMipmaps: true);
        }

        private Sprite CreateSoundIcon(int size, bool muted)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var pixels = new Color32[size * size];

            float s = size;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / s, (y + 0.5f) / s);
                    float d = 1f;

                    // Speaker body box
                    float box = SdfRoundedBox(p - new Vector2(0.28f, 0.5f), new Vector2(0.09f, 0.11f), 0.02f);
                    d = Mathf.Min(d, box);

                    // Speaker cone trapezoid approximation via segments
                    float coneTop = SdfSegment(p, new Vector2(0.32f, 0.59f), new Vector2(0.49f, 0.72f)) - 0.03f;
                    float coneBot = SdfSegment(p, new Vector2(0.32f, 0.41f), new Vector2(0.49f, 0.28f)) - 0.03f;
                    float coneBack = SdfSegment(p, new Vector2(0.49f, 0.28f), new Vector2(0.49f, 0.72f)) - 0.03f;
                    float coneFill = SdfSegment(p, new Vector2(0.40f, 0.36f), new Vector2(0.40f, 0.64f)) - 0.06f;
                    d = Mathf.Min(d, Mathf.Min(Mathf.Min(coneTop, coneBot), Mathf.Min(coneBack, coneFill)));

                    if (!muted)
                    {
                        // Sound waves
                        Vector2 waveCenter = new Vector2(0.47f, 0.5f);
                        if (p.x > 0.55f)
                        {
                            float angle = Mathf.Abs(Mathf.Atan2(p.y - 0.5f, p.x - waveCenter.x));
                            if (angle < 0.78f)
                            {
                                float dist = (p - waveCenter).magnitude;
                                float w1 = Mathf.Abs(dist - 0.17f) - 0.026f;
                                float w2 = Mathf.Abs(dist - 0.28f) - 0.026f;
                                d = Mathf.Min(d, Mathf.Min(w1, w2));
                            }
                        }
                    }
                    else
                    {
                        float s1 = SdfSegment(p, new Vector2(0.60f, 0.38f), new Vector2(0.80f, 0.62f)) - 0.03f;
                        float s2 = SdfSegment(p, new Vector2(0.60f, 0.62f), new Vector2(0.80f, 0.38f)) - 0.03f;
                        d = Mathf.Min(d, Mathf.Min(s1, s2));
                    }

                    float alpha = AaCoverage(d * s, 1.35f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTextureAndSprite(tex, new Vector2(0.5f, 0.5f), Vector4.zero, useMipmaps: true);
        }

        private Sprite CreateThemeIcon(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var pixels = new Color32[size * size];

            float s = size;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / s, (y + 0.5f) / s);

                    // Minimalist sun ring + rays
                    float ring = Mathf.Abs(SdfCircle(p, new Vector2(0.5f, 0.5f), 0.16f)) - 0.03f;
                    float d = ring;

                    for (int i = 0; i < 8; i++)
                    {
                        float ang = i * Mathf.PI * 0.25f;
                        Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                        float ray = SdfSegment(p, new Vector2(0.5f, 0.5f) + dir * 0.26f, new Vector2(0.5f, 0.5f) + dir * 0.34f) - 0.025f;
                        d = Mathf.Min(d, ray);
                    }

                    float alpha = AaCoverage(d * s, 1.35f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTextureAndSprite(tex, new Vector2(0.5f, 0.5f), Vector4.zero, useMipmaps: true);
        }

        private Sprite CreateAnalysisIcon(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var pixels = new Color32[size * size];

            float s = size;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / s, (y + 0.5f) / s);

                    // Minimalist search tree icon: root node + 2 child nodes + connecting edges
                    Vector2 root = new Vector2(0.5f, 0.72f);
                    Vector2 left = new Vector2(0.28f, 0.30f);
                    Vector2 right = new Vector2(0.72f, 0.30f);

                    float e1 = SdfSegment(p, root, left) - 0.028f;
                    float e2 = SdfSegment(p, root, right) - 0.028f;
                    float n0 = SdfCircle(p, root, 0.095f);
                    float n1 = SdfCircle(p, left, 0.085f);
                    float n2 = SdfCircle(p, right, 0.085f);

                    float d = Mathf.Min(Mathf.Min(e1, e2), Mathf.Min(n0, Mathf.Min(n1, n2)));
                    float alpha = AaCoverage(d * s, 1.35f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTextureAndSprite(tex, new Vector2(0.5f, 0.5f), Vector4.zero, useMipmaps: true);
        }

        private Sprite CreateResetIcon(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var pixels = new Color32[size * size];

            float s = size;
            Vector2 center = new Vector2(0.5f, 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / s, (y + 0.5f) / s);
                    float d = 1f;

                    float ang = Mathf.Atan2(p.y - 0.5f, p.x - 0.5f);
                    // Open arc leaving a gap at upper-right
                    if (ang < 0.45f || ang > 1.25f)
                    {
                        float ring = Mathf.Abs((p - center).magnitude - 0.26f) - 0.038f;
                        d = Mathf.Min(d, ring);
                    }

                    // Arrow head at ~0.45 rad
                    Vector2 tip = new Vector2(0.74f, 0.61f);
                    float a1 = SdfSegment(p, tip, new Vector2(0.59f, 0.66f)) - 0.036f;
                    float a2 = SdfSegment(p, tip, new Vector2(0.76f, 0.76f)) - 0.036f;
                    d = Mathf.Min(d, Mathf.Min(a1, a2));

                    float alpha = AaCoverage(d * s, 1.35f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTextureAndSprite(tex, new Vector2(0.5f, 0.5f), Vector4.zero, useMipmaps: true);
        }
    }
}
