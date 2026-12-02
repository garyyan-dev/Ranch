using UnityEngine;

namespace BorderCollieRanch
{
    public sealed class RanchAudio
    {
        readonly AudioSource source;
        readonly AudioSource dialogueVoice;
        readonly AudioSource dogVoice;
        readonly AudioSource sheepVoice;
        readonly AudioClip dogBark;
        readonly AudioClip[] sheepCalls;
        readonly AudioClip whistle;
        readonly AudioClip command;
        readonly AudioClip cropRaidAlert;
        readonly AudioClip wood;
        readonly AudioClip reward;
        readonly AudioClip harvest;
        readonly AudioClip shear;
        readonly AudioClip sow;
        readonly AudioSource[] ambience = new AudioSource[2];
        int activeAmbience;
        readonly AudioClip[] weatherClips = new AudioClip[3];
        readonly System.Collections.Generic.List<AudioClip> generated = new();
        int weatherIndex = -1;
        float nextBark;
        float nextSheepCall;

        public RanchAudio(GameObject owner)
        {
            source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            dialogueVoice = owner.AddComponent<AudioSource>();
            dialogueVoice.playOnAwake = false;
            dialogueVoice.volume = .90f;
            dogVoice = owner.AddComponent<AudioSource>();
            dogVoice.playOnAwake = false;
            dogBark = Resources.Load<AudioClip>("RanchVoice/DogBark");
            dogVoice.clip = dogBark;
            sheepVoice = owner.AddComponent<AudioSource>();
            sheepVoice.playOnAwake = false;
            sheepCalls = new[] { Resources.Load<AudioClip>("RanchVoice/SheepCall1"), Resources.Load<AudioClip>("RanchVoice/SheepCall2") };
            nextSheepCall = Time.unscaledTime + 2f;
            for (int i = 0; i < ambience.Length; i++)
            {
                ambience[i] = owner.AddComponent<AudioSource>();
                ambience[i].playOnAwake = false;
                ambience[i].loop = true;
                ambience[i].volume = 0f;
            }
            whistle = Clip("口哨", 0.34f, (t, p) =>
                Mathf.Sin(6.2831853f * (840f * t + 440f * t * t)) * Envelope(p, 4f) * .56f +
                Mathf.Sin(6.2831853f * 1810f * t) * Envelope(p, 4f) * .07f);
            cropRaidAlert = Clip("庄稼警报", .34f, (t, _) =>
            {
                float beat = t < .17f ? t : t - .17f;
                float frequency = t < .17f ? 740f : 920f;
                return Mathf.Sin(6.2831853f * frequency * beat) * Envelope(beat / .17f, 3f) * .36f;
            });
            command = Clip("指令", .11f, (t, p) =>
                Mathf.Sin(6.2831853f * (480f * t + 870f * t * t)) * Mathf.Exp(-32f * t) * Mathf.Min(1f, p * 13f));
            wood = Clip("木门", .19f, (t, p) =>
                (Mathf.Sin(6.2831853f * 110f * t) + .35f * Mathf.Sin(6.2831853f * 233f * t)) *
                Mathf.Exp(-25f * t) * Mathf.Min(1f, p * 23f) * .6f);
            reward = Clip("收获", .32f, (t, p) =>
            {
                float tail = Mathf.Max(0f, t - .09f);
                float first = Mathf.Sin(6.2831853f * 523.25f * t) * Envelope(p, 7f);
                float second = Mathf.Sin(6.2831853f * 783.99f * tail) * Envelope(tail / .23f, 6f);
                return (first + second) * .46f;
            });
            harvest = Clip("割麦", .9f, (t, _) => Noise(t) * Envelope(Mathf.Repeat(t * 4f, 1f), 6f) * .34f);
            shear = Clip("剪羊毛", 1.15f, (t, _) => Noise(t) * Envelope(Mathf.Repeat(t * 3.6f, 1f), 13f) * .42f);
            weatherClips[(int)RanchWeather.Clear] = Clip("晴天鸟鸣", 6f, (t, _) =>
            {
                float chirp = Mathf.Repeat(t, 2f) - .23f;
                return chirp >= 0f && chirp < .22f
                    ? Mathf.Sin(6.2831853f * (1200f + chirp * 2450f) * chirp) * Envelope(chirp / .22f, 3f) * .21f
                    : 0f;
            });
            weatherClips[(int)RanchWeather.Rain] = Resources.Load<AudioClip>("RanchWeather/Rain");
            weatherClips[(int)RanchWeather.Wind] = Resources.Load<AudioClip>("RanchWeather/Wind");
            sow = Clip("撒种", 1.1f, (t, _) => Noise(t, 1600) * Envelope(Mathf.Repeat(t * 4.5f, 1f), 13f) * .2f);
        }

        static float Envelope(float t, float fade) => Mathf.Min(1f, t * 25f) * Mathf.Pow(1f - Mathf.Clamp01(t), fade);

        AudioClip Clip(string name, float seconds, System.Func<float, float, float> wave)
        {
            const int sampleRate = 22050;
            float[] samples = new float[Mathf.RoundToInt(seconds * sampleRate)];
            for (int i = 0; i < samples.Length; i++)
                samples[i] = wave((float)i / sampleRate, (float)i / samples.Length);
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            generated.Add(clip);
            return clip;
        }

        public void Dispose()
        {
            foreach (AudioClip clip in generated)
                Object.Destroy(clip);
            generated.Clear();
        }

        static float Noise(float time, int frequency = 11025)
        {
            int index = Mathf.FloorToInt(time * frequency);
            uint bits = unchecked((uint)(index * 747796405 + 2891336453L));
            bits = (bits ^ (bits >> 16)) * 2246822519u;
            return (bits & 65535u) / 32768f - 1f;
        }

        public void SetWeather(RanchWeather weather, bool playing)
        {
            int index = playing ? (int)weather : -1;
            if (index != weatherIndex)
            {
                weatherIndex = index;
                if (index >= 0 && weatherClips[index] != null)
                {
                    activeAmbience = 1 - activeAmbience;
                    AudioSource incoming = ambience[activeAmbience];
                    incoming.clip = weatherClips[index];
                    incoming.volume = 0f;
                    incoming.Play();
                }
            }
            for (int i = 0; i < ambience.Length; i++)
            {
                AudioSource channel = ambience[i];
                bool active = i == activeAmbience && index >= 0 && channel.clip == weatherClips[index];
                float target = index == (int)RanchWeather.Rain ? .22f : .18f;
                channel.volume = Mathf.MoveTowards(channel.volume, active ? target : 0f, Time.unscaledDeltaTime * .14f);
                if (!active && channel.isPlaying && channel.volume <= 0f)
                    channel.Stop();
            }
        }

        public void Work(RanchWork work) => source.PlayOneShot(work switch
        {
            RanchWork.Shear => shear,
            RanchWork.Harvest => harvest,
            _ => sow
        }, .57f);

        internal float PlayMerchant(MerchantLine line) => PlayDialogue($"Merchant/{line}");

        internal float PlayFarmer(FarmerLine line) => PlayDialogue($"Farmer/{line}");

        float PlayDialogue(string path)
        {
            AudioClip clip = Resources.Load<AudioClip>($"RanchVoice/{path}");
            dialogueVoice.clip = clip;
            if (clip == null)
                return 0f;
            dialogueVoice.Play();
            return clip.length;
        }

        public void StopDialogue()
        {
            dialogueVoice.Stop();
            dialogueVoice.clip = null;
        }

        public void UpdateHerdBark(HerdSimulation sim)
        {
            if (!sim.DogIsDriving || dogBark == null || Time.unscaledTime < nextBark)
                return;
            Vector2 offset = sim.Dog - sim.Player;
            dogVoice.panStereo = Mathf.Clamp(offset.x / 13f, -.72f, .72f);
            dogVoice.pitch = sim.Session.ActiveDog switch
            {
                DogBreed.Corgi => 1.15f,
                DogBreed.GermanShepherd => .88f,
                DogBreed.Labrador => .94f,
                _ => 1f
            };
            dogVoice.volume = Mathf.Lerp(.56f, .19f, offset.magnitude / 24f);
            dogVoice.Play();
            nextBark = Time.unscaledTime + Random.Range(4.8f, 6.2f);
        }

        public void UpdateSheepCalls(HerdSimulation sim)
        {
            if (Time.unscaledTime < nextSheepCall || dialogueVoice.isPlaying || sheepVoice.isPlaying)
                return;
            var flock = sim.Session.Flock;
            int start = Random.Range(0, flock.Count);
            for (int i = 0; i < flock.Count; i++)
            {
                Sheep sheep = flock[(start + i) % flock.Count];
                if ((sheep.Position - sim.Player).sqrMagnitude > 12f * 12f)
                    continue;
                SheepCall(sheep, sim.Player);
                return;
            }
            nextSheepCall = Time.unscaledTime + 1.4f;
        }

        public void SheepCall(Sheep sheep, Vector2 listener, bool startled = false)
        {
            Vector2 offset = sheep.Position - listener;
            float distance = offset.magnitude;
            if (distance > 17f || dialogueVoice.isPlaying || sheepVoice.isPlaying)
                return;
            int sample = Random.Range(0, sheepCalls.Length);
            sheepVoice.clip = sheepCalls[sample] ?? sheepCalls[1 - sample];
            if (sheepVoice.clip == null)
                return;
            sheepVoice.panStereo = Mathf.Clamp(offset.x / 14f, -.63f, .63f);
            sheepVoice.pitch = (sheep.Adult ? 1f : 1.17f) * Random.Range(.93f, 1.06f) * (startled ? 1.07f : 1f);
            sheepVoice.volume = (startled ? .61f : .48f) * Mathf.Lerp(1f, .13f, distance / 17f);
            sheepVoice.Play();
            nextSheepCall = Time.unscaledTime + Random.Range(5f, 8f);
        }

        public void Whistle() => source.PlayOneShot(whistle, .55f);
        public void CropRaidAlert() => source.PlayOneShot(cropRaidAlert, .66f);
        public void Command() => source.PlayOneShot(command, .29f);
        public void Wood() => source.PlayOneShot(wood, .45f);
        public void Reward() => source.PlayOneShot(reward, .45f);
    }
}
