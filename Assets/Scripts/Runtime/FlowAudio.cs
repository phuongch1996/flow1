using System;
using UnityEngine;

namespace FLow
{
    internal sealed class FlowAudio
    {
        internal enum Cue { Tap, Jump, Eat, Land, Finish, Unlock, Booster, Rocket, Gold, Win, Lose }

        private const int SampleRate = 22050;
        private const string MusicKey = "FLow.MusicEnabled";
        private const string EffectsKey = "FLow.EffectsEnabled";
        private readonly AudioSource music;
        private readonly AudioSource effects;
        private readonly AudioSource eventLoop,spinTravel;
        private readonly AudioClip homeTrack;
        private readonly AudioClip gameTrack;
        private readonly AudioClip[] cues;
        private readonly AudioClip[] bites;
        private int nextBite;

        public bool MusicEnabled { get; private set; }
        public bool EffectsEnabled { get; private set; }

        public FlowAudio(GameObject owner)
        {
            int preset = PlayerPrefs.GetInt("FLow.AudioEnabled", 1);
            MusicEnabled = PlayerPrefs.GetInt(MusicKey, preset) != 0;
            EffectsEnabled = PlayerPrefs.GetInt(EffectsKey, preset) != 0;
            music = owner.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.volume = .32f;
            effects = owner.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            spinTravel=owner.AddComponent<AudioSource>();
            spinTravel.playOnAwake=false;
            spinTravel.volume=.48f;
            eventLoop = owner.AddComponent<AudioSource>();
            eventLoop.playOnAwake = false;
            eventLoop.loop = true;
            eventLoop.volume = .48f;

            homeTrack = MakeTrack("Flow Home", .29f, new[]
            {
                76, 0, 79, 81, 79, 0, 76, 74, 72, 0, 76, 79, 77, 0, 74, 0,
                76, 0, 81, 84, 83, 81, 79, 0, 77, 74, 76, 72, 74, 0, 67, 0
            });
            gameTrack = MakeTrack("Flow Puzzle", .25f, new[]
            {
                72, 0, 76, 0, 79, 76, 74, 0, 72, 0, 77, 76, 72, 0, 69, 0,
                76, 0, 79, 76, 74, 0, 72, 0, 74, 77, 79, 0, 77, 74, 71, 0
            });
            cues = new[]
            {
                MakeCue("Tap", .075f, 81, 77),
                MakeCue("Jump", .16f, 64, 79),
                MakeCue("Eat", .105f, 69, 58),
                MakeCue("Land", .09f, 54, 45),
                MakeCue("Slime complete", .27f, 72, 76, 81),
                MakeCue("Unlock", .36f, 74, 81, 86),
                MakeCue("Booster", .28f, 65, 72, 79),
                MakeCue("Rocket", .15f, 86, 67, 48),
                MakeCue("Gold", .31f, 83, 88, 95),
                MakeCue("Win", .63f, 72, 76, 79, 84, 88),
                MakeCue("Lose", .46f, 72, 67, 62)
            };
            bites = new[] { cues[(int)Cue.Eat], MakeCue("Eat high", .09f, 72, 60), MakeCue("Eat low", .11f, 65, 56) };
        }

        public void SetMusic(bool enabled)
        {
            MusicEnabled = enabled;
            PlayerPrefs.SetInt(MusicKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            if (!enabled) music.Stop();
            else if (music.clip != null && !music.isPlaying) music.Play();
        }

        public void SetEffects(bool enabled)
        {
            EffectsEnabled = enabled;
            PlayerPrefs.SetInt(EffectsKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            if (!enabled)
            {
                effects.Stop();
                eventLoop.Stop();
                StopSpinTravel();
            }
        }

        public void PlayMusic(bool gameplay)
        {
            var clip = gameplay ? gameTrack : homeTrack;
            if (music.clip != clip)
            {
                music.Stop();
                music.clip = clip;
            }
            if (MusicEnabled && !music.isPlaying) music.Play();
        }

        internal void PlayEventMusic(string id)
        {
            var clip = Resources.Load<AudioClip>("Flow/Events/" + id);
            if (clip == null) return;
            if (music.clip != clip)
            {
                music.Stop();
                music.clip = clip;
            }
            if (MusicEnabled && !music.isPlaying) music.Play();
        }

        internal void EventSound(string id)
        {
            if (!EffectsEnabled) return;
            var clip=Resources.Load<AudioClip>("Flow/Events/"+id);
            if (clip!=null) effects.PlayOneShot(clip,.48f);
        }

        internal void StartSpinTravel()
        {
            if(!EffectsEnabled)return;
            spinTravel.clip=Resources.Load<AudioClip>("Flow/Events/SpinStart");
            if(spinTravel.clip)spinTravel.Play();
        }
        internal void StopSpinTravel()
        {
            if(spinTravel && spinTravel.isPlaying)spinTravel.Stop();
        }

        internal void StartEventLoop(string id)
        {
            if (!EffectsEnabled) return;
            var clip=Resources.Load<AudioClip>("Flow/Events/"+id);
            if (clip==null) return;
            eventLoop.clip=clip;
            eventLoop.Play();
        }

        internal void StopEventLoop()
        {
            if (eventLoop!=null && eventLoop.isPlaying) eventLoop.Stop();
        }

        public void Play(Cue cue)
        {
            if (!EffectsEnabled) return;
            var clip = cues[(int)cue];
            if (cue == Cue.Eat)
            {
                clip = bites[nextBite];
                nextBite = (nextBite + 1) % bites.Length;
            }
            float volume = cue == Cue.Eat || cue == Cue.Rocket ? .19f : .52f;
            effects.PlayOneShot(clip, volume);
        }

        private static AudioClip MakeTrack(string name, float step, int[] melody)
        {
            int stepSamples = Mathf.RoundToInt(step * SampleRate);
            var samples = new float[stepSamples * melody.Length];
            int[] roots = { 48, 53, 45, 43 };
            int[] thirds = { 4, 4, 3, 4 };
            for (int i = 0; i < melody.Length; i++)
            {
                int chord = i / 8;
                int root = roots[chord];
                int note = melody[i];
                if (note > 0) AddNote(samples, i * stepSamples, stepSamples * 2, note, .17f);
                int arpeggio = i % 4;
                int harmony = arpeggio == 0 ? root : arpeggio == 1 ? root + 7
                    : arpeggio == 2 ? root + 12 + thirds[chord] : root + 7;
                AddNote(samples, i * stepSamples, stepSamples * 2, harmony, .095f);
                if (i % 4 == 0) AddNote(samples, i * stepSamples, stepSamples * 3, root - 12, .09f);
            }
            return Clip(name, samples);
        }

        private static AudioClip MakeCue(string name, float duration, params int[] notes)
        {
            var samples = new float[Mathf.RoundToInt(duration * SampleRate)];
            for (int i = 0; i < notes.Length; i++)
            {
                int offset = i * samples.Length / (notes.Length + 1);
                AddNote(samples, offset, samples.Length - offset, notes[i], .38f);
            }
            return Clip(name, samples);
        }

        private static void AddNote(float[] samples, int start, int length, int midi, float volume)
        {
            int end = Mathf.Min(samples.Length - start, length);
            double phaseStep = 2 * Math.PI * 440 * Math.Pow(2, (midi - 69) / 12.0) / SampleRate;
            for (int i = 0; i < end; i++)
            {
                float progress = i / (float)end;
                float envelope = Mathf.Min(1f, i / 120f) * (1f - progress) * (1f - progress);
                double phase = phaseStep * i;
                samples[start + i] += (float)(Math.Sin(phase) + .2 * Math.Sin(2 * phase)) * volume * envelope;
            }
        }

        private static AudioClip Clip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
