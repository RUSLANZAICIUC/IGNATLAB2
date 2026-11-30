using System;
using System.Collections.Generic;
using UnityEngine;

namespace TicTacToe.Audio
{
    /// <summary>
    /// Synthesizes soft, minimalist procedural sound effects at runtime using AudioClip.Create.
    /// Zero external audio files required.
    /// </summary>
    public sealed class ProceduralAudio : IDisposable
    {
        private const int SampleRate = 44100;

        private readonly AudioSource _sfxSource;
        private readonly AudioSource _uiSource;
        private readonly List<AudioClip> _clips = new List<AudioClip>();

        private readonly AudioClip _hoverClip;
        private readonly AudioClip _humanMoveClip;
        private readonly AudioClip _aiMoveClip;
        private readonly AudioClip _aiWinClip;
        private readonly AudioClip _humanWinClip;
        private readonly AudioClip _drawClip;
        private readonly AudioClip _uiClickClip;
        private readonly AudioClip _resetClip;

        public bool IsMuted { get; set; }

        public ProceduralAudio(GameObject host)
        {
            _sfxSource = host.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _uiSource = host.AddComponent<AudioSource>();
            _uiSource.playOnAwake = false;
            _uiSource.spatialBlend = 0f;

            _hoverClip = CreateHoverClip();
            _humanMoveClip = CreatePluckClip("SFX_HumanMove", 523.25f, 0.24f, 0.32f, harmonicMix: 0.22f);
            _aiMoveClip = CreatePluckClip("SFX_AiMove", 659.25f, 0.28f, 0.28f, harmonicMix: 0.30f);
            _aiWinClip = CreateCadenceClip("SFX_AiWin", new[] { 659.25f, 523.25f, 440.00f }, 0.11f, 0.35f, 0.28f);
            _humanWinClip = CreateCadenceClip("SFX_HumanWin", new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.09f, 0.40f, 0.28f);
            _drawClip = CreateDyadClip("SFX_Draw", 523.25f, 783.99f, 0.48f, 0.22f);
            _uiClickClip = CreateClickClip();
            _resetClip = CreateResetClip();
        }

        public void PlayHover()
        {
            if (IsMuted) return;
            _uiSource.pitch = UnityEngine.Random.Range(0.97f, 1.03f);
            _uiSource.PlayOneShot(_hoverClip, 0.35f);
        }

        public void PlayHumanMove()
        {
            if (IsMuted) return;
            _sfxSource.pitch = UnityEngine.Random.Range(0.985f, 1.015f);
            _sfxSource.PlayOneShot(_humanMoveClip, 0.85f);
        }

        public void PlayAiMove()
        {
            if (IsMuted) return;
            _sfxSource.pitch = UnityEngine.Random.Range(0.985f, 1.015f);
            _sfxSource.PlayOneShot(_aiMoveClip, 0.80f);
        }

        public void PlayAiWin()
        {
            if (IsMuted) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_aiWinClip, 0.85f);
        }

        public void PlayHumanWin()
        {
            if (IsMuted) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_humanWinClip, 0.85f);
        }

        public void PlayDraw()
        {
            if (IsMuted) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_drawClip, 0.80f);
        }

        public void PlayUiClick()
        {
            if (IsMuted) return;
            _uiSource.pitch = 1f;
            _uiSource.PlayOneShot(_uiClickClip, 0.65f);
        }

        public void PlayReset()
        {
            if (IsMuted) return;
            _uiSource.pitch = 1f;
            _uiSource.PlayOneShot(_resetClip, 0.65f);
        }

        public void Dispose()
        {
            for (int i = 0; i < _clips.Count; i++)
            {
                if (_clips[i] != null)
                {
                    UnityEngine.Object.Destroy(_clips[i]);
                }
            }

            _clips.Clear();
        }

        private AudioClip BuildClip(string name, float durationSeconds, Func<float, float> sampleAtTime)
        {
            int sampleCount = Mathf.Max(1, Mathf.RoundToInt(SampleRate * durationSeconds));
            float[] data = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / SampleRate;
                data[i] = Mathf.Clamp(sampleAtTime(t), -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, sampleCount, 1, SampleRate, false);
            clip.SetData(data, 0);
            _clips.Add(clip);
            return clip;
        }

        private AudioClip CreateHoverClip()
        {
            return BuildClip("SFX_Hover", 0.035f, t =>
            {
                float env = Mathf.Exp(-t * 140f) * Mathf.Clamp01(t / 0.002f);
                return Mathf.Sin(2f * Mathf.PI * 980f * t) * env * 0.14f;
            });
        }

        private AudioClip CreateClickClip()
        {
            return BuildClip("SFX_Click", 0.05f, t =>
            {
                float freq = Mathf.Lerp(1150f, 520f, Mathf.Clamp01(t / 0.03f));
                float env = Mathf.Exp(-t * 95f) * Mathf.Clamp01(t / 0.002f);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.25f;
            });
        }

        private AudioClip CreatePluckClip(string name, float freq, float duration, float amplitude, float harmonicMix)
        {
            return BuildClip(name, duration, t =>
            {
                float attack = Mathf.Clamp01(t / 0.004f);
                float env = Mathf.Exp(-t * 15f) * attack;
                float fundamental = Mathf.Sin(2f * Mathf.PI * freq * t);
                float harmonic = Mathf.Sin(2f * Mathf.PI * (freq * 2f) * t) * Mathf.Exp(-t * 28f) * harmonicMix;
                float knock = Mathf.Sin(2f * Mathf.PI * (freq * 0.5f) * t) * Mathf.Exp(-t * 60f) * 0.18f;
                return (fundamental + harmonic + knock) * env * amplitude;
            });
        }

        private AudioClip CreateCadenceClip(string name, float[] notes, float stepSeconds, float tailSeconds, float amplitude)
        {
            float totalDuration = (notes.Length - 1) * stepSeconds + tailSeconds;
            return BuildClip(name, totalDuration, t =>
            {
                float sum = 0f;
                for (int i = 0; i < notes.Length; i++)
                {
                    float localT = t - i * stepSeconds;
                    if (localT < 0f) continue;

                    float attack = Mathf.Clamp01(localT / 0.006f);
                    float env = Mathf.Exp(-localT * 10f) * attack;
                    float f = notes[i];
                    float tone = Mathf.Sin(2f * Mathf.PI * f * localT)
                               + Mathf.Sin(2f * Mathf.PI * (f * 2f) * localT) * 0.18f * Mathf.Exp(-localT * 18f);
                    sum += tone * env;
                }

                return sum * amplitude * 0.7f;
            });
        }

        private AudioClip CreateDyadClip(string name, float freqA, float freqB, float duration, float amplitude)
        {
            return BuildClip(name, duration, t =>
            {
                float attack = Mathf.Clamp01(t / 0.015f);
                float env = Mathf.Exp(-t * 6.5f) * attack;
                float a = Mathf.Sin(2f * Mathf.PI * freqA * t);
                float b = Mathf.Sin(2f * Mathf.PI * freqB * t) * 0.75f;
                return (a + b) * 0.5f * env * amplitude;
            });
        }

        private AudioClip CreateResetClip()
        {
            return BuildClip("SFX_Reset", 0.16f, t =>
            {
                float freq = Mathf.Lerp(420f, 760f, Mathf.Clamp01(t / 0.12f));
                float attack = Mathf.Clamp01(t / 0.008f);
                float env = Mathf.Exp(-t * 22f) * attack;
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.20f;
            });
        }
    }
}
