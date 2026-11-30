using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TicTacToe.Visuals
{
    /// <summary>
    /// Minimalist ambient background motes and celebratory end-of-game spark bursts.
    /// Uses pooled UI images for zero per-frame allocations.
    /// </summary>
    public sealed class AmbientParticles : MonoBehaviour
    {
        private struct AmbientMote
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 NormalizedPos;
            public Vector2 Velocity;
            public float Phase;
            public float BaseAlpha;
        }

        private struct BurstSpark
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Position;
            public Vector2 Velocity;
            public float Life;
            public float MaxLife;
            public Color BaseColor;
            public bool Active;
        }

        private const int AmbientCount = 18;
        private const int BurstPoolSize = 24;

        private RectTransform _container;
        private readonly List<AmbientMote> _motes = new List<AmbientMote>(AmbientCount);
        private readonly BurstSpark[] _sparks = new BurstSpark[BurstPoolSize];
        private Color _moteBaseColor = new Color(1f, 1f, 1f, 0.08f);

        public void Initialize(ProceduralAssets assets)
        {
            _container = GetComponent<RectTransform>();

            for (int i = 0; i < AmbientCount; i++)
            {
                var go = new GameObject($"Mote_{i}", typeof(RectTransform), typeof(Image));
                var rt = go.GetComponent<RectTransform>();
                rt.SetParent(_container, false);
                float size = Random.Range(10f, 34f);
                rt.sizeDelta = new Vector2(size, size);

                var img = go.GetComponent<Image>();
                img.sprite = assets.CircleGlow;
                img.raycastTarget = false;

                var mote = new AmbientMote
                {
                    Rect = rt,
                    Image = img,
                    NormalizedPos = new Vector2(Random.value, Random.value),
                    Velocity = new Vector2(Random.Range(-0.012f, 0.012f), Random.Range(0.008f, 0.022f)),
                    Phase = Random.Range(0f, Mathf.PI * 2f),
                    BaseAlpha = Random.Range(0.35f, 1.0f)
                };

                _motes.Add(mote);
            }

            for (int i = 0; i < BurstPoolSize; i++)
            {
                var go = new GameObject($"Spark_{i}", typeof(RectTransform), typeof(Image));
                var rt = go.GetComponent<RectTransform>();
                rt.SetParent(_container, false);
                rt.sizeDelta = new Vector2(10f, 10f);
                go.SetActive(false);

                var img = go.GetComponent<Image>();
                img.sprite = assets.CircleSolid;
                img.raycastTarget = false;

                _sparks[i] = new BurstSpark
                {
                    Rect = rt,
                    Image = img,
                    Active = false
                };
            }
        }

        public void ApplyTheme(ThemePalette palette)
        {
            _moteBaseColor = palette.ParticleColor;
        }

        public void EmitBurst(Vector2 anchoredOrigin, Color accentColor, int count = 16)
        {
            int spawned = 0;
            for (int i = 0; i < _sparks.Length && spawned < count; i++)
            {
                if (_sparks[i].Active) continue;

                float angle = (spawned / (float)count) * Mathf.PI * 2f + Random.Range(-0.22f, 0.22f);
                float speed = Random.Range(110f, 280f);
                float size = Random.Range(5f, 11f);

                _sparks[i].Active = true;
                _sparks[i].Position = anchoredOrigin;
                _sparks[i].Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                _sparks[i].Life = 0f;
                _sparks[i].MaxLife = Random.Range(0.45f, 0.78f);
                _sparks[i].BaseColor = accentColor;
                _sparks[i].Rect.sizeDelta = new Vector2(size, size);
                _sparks[i].Rect.anchoredPosition = anchoredOrigin;
                _sparks[i].Rect.gameObject.SetActive(true);
                spawned++;
            }
        }

        private void Update()
        {
            if (_container == null) return;

            float dt = Time.unscaledDeltaTime;
            Vector2 bounds = _container.rect.size;
            float time = Time.unscaledTime;

            for (int i = 0; i < _motes.Count; i++)
            {
                AmbientMote m = _motes[i];
                m.NormalizedPos += m.Velocity * dt;
                if (m.NormalizedPos.y > 1.08f) m.NormalizedPos.y = -0.08f;
                if (m.NormalizedPos.x > 1.08f) m.NormalizedPos.x = -0.08f;
                if (m.NormalizedPos.x < -0.08f) m.NormalizedPos.x = 1.08f;

                float px = (m.NormalizedPos.x - 0.5f) * bounds.x;
                float py = (m.NormalizedPos.y - 0.5f) * bounds.y;
                m.Rect.anchoredPosition = new Vector2(px, py);

                float shimmer = 0.65f + 0.35f * Mathf.Sin(time * 0.9f + m.Phase);
                Color c = _moteBaseColor;
                c.a *= m.BaseAlpha * shimmer;
                m.Image.color = c;

                _motes[i] = m;
            }

            for (int i = 0; i < _sparks.Length; i++)
            {
                if (!_sparks[i].Active) continue;

                _sparks[i].Life += dt;
                float t = _sparks[i].Life / _sparks[i].MaxLife;
                if (t >= 1f)
                {
                    _sparks[i].Active = false;
                    _sparks[i].Rect.gameObject.SetActive(false);
                    continue;
                }

                _sparks[i].Velocity *= Mathf.Exp(-3.8f * dt);
                _sparks[i].Position += _sparks[i].Velocity * dt;
                _sparks[i].Rect.anchoredPosition = _sparks[i].Position;

                float scale = 1f - t * 0.65f;
                _sparks[i].Rect.localScale = new Vector3(scale, scale, 1f);

                Color c = _sparks[i].BaseColor;
                c.a = (1f - t) * (1f - t) * 0.85f;
                _sparks[i].Image.color = c;
            }
        }
    }
}
