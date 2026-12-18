using System;
using UnityEngine;

// Cues share the same time origin. Pre-rendering each layer keeps the duel
// independent of frame rate without storing all 18 combinations as clips.
public sealed class DuelAudio {
    const int Rate = 32000;
    const float Launch = .82f, Collision = 1.2f, Hit = 1.52f;
    readonly AudioSource source;
    readonly AudioClip[] spells = new AudioClip[3];
    readonly AudioClip[] endings = new AudioClip[3];
    readonly AudioClip shield;

    public DuelAudio(AudioSource source) {
        this.source = source;
        // The three spells form a D major chord.
        spells[0] = Spell(293.66f, 0);
        spells[1] = Spell(369.99f, 1);
        spells[2] = Spell(440f, 2);
        for (int i = -1; i <= 1; i++) endings[i + 1] = Ending(i);

        var glass = new Layer();
        glass.Tone(Hit, .43f, 588, 583, .065f, .003f);
        glass.Tone(Hit, .34f, 1383, 1376, .038f, .002f);
        glass.Tone(Hit + .04f, .55f, 1760, 1760, .024f, .006f);
        glass.Air(Hit, .11f, .025f);
        shield = glass.Render("Crystal shield", .15f);
    }

    public void Play(int outcome, int colour, bool block) {
        source.PlayOneShot(spells[Mathf.Clamp(colour, 0, 2)]);
        source.PlayOneShot(endings[Math.Sign(outcome) + 1]);
        if (block) source.PlayOneShot(shield);
    }

    static AudioClip Spell(float root, int element) {
        var phrase = new Layer();
        phrase.Tone(0, .83f, root * .5f, root, .090f, .55f);
        phrase.Tone(.08f, .73f, root * .751f, root * 1.5f, .046f, .47f);
        phrase.Air(.13f, .69f, .042f);
        float[] notes = { 1, 1.5f, 2, 3, 4 };
        for (int i = 0; i < notes.Length; i++) {
            float start = .06f + i * .154f;
            phrase.Bell(start, root * notes[i], .041f, .38f);
        }
        // A short, pitched attack gives way to the breath of the projectile.
        phrase.Tone(Launch, .29f, root * 1.72f, root * .25f, .106f, .012f);
        phrase.Tone(Launch, .23f, 190, 64, .114f, .006f);
        phrase.Air(Launch - .048f, .43f, .135f);
        if (element == 0) {
            for (int i = 0; i < 6; i++) phrase.Air(Launch + i * .051f, .031f, .056f);
        } else if (element == 1) {
            phrase.Tone(.87f, .27f, 740, 1110, .042f, .076f);
            phrase.Tone(.93f, .29f, 1110, 740, .025f, .062f);
        } else {
            for (int i = 0; i < 4; i++) phrase.Tone(.85f + i * .069f, .14f,
                420 + i * 94, 960 + i * 115, .048f, .014f);
        }
        phrase.Air(Collision, .16f, .095f);
        phrase.Tone(Collision, .21f, 244, 75, .112f, .004f);
        phrase.Bell(Collision, 1174.66f, .044f, .32f);
        return phrase.Render("Conjure " + element, .29f);
    }

    static AudioClip Ending(int outcome) {
        var ending = new Layer();
        ending.Air(Hit, .17f, .089f);
        ending.Tone(Hit, .29f, 185, 58, .14f, .007f);
        if (outcome > 0) {
            ending.Bell(Hit, 587.33f, .078f, .64f);
            ending.Bell(Hit + .087f, 739.99f, .065f, .54f);
            ending.Bell(Hit + .174f, 880, .056f, .47f);
        } else if (outcome < 0) {
            ending.Tone(Hit, .43f, 330, 147, .096f, .025f);
            ending.Tone(Hit + .009f, .34f, 495, 220, .043f, .033f);
            ending.Bell(Hit + .119f, 293.66f, .063f, .48f);
        } else {
            ending.Bell(Hit, 660, .074f, .43f);
            ending.Bell(Hit + .13f, 660, .054f, .43f);
            ending.Bell(Hit + .13f, 440, .054f, .50f);
        }
        return ending.Render("Clash " + outcome, .30f);
    }

    sealed class Layer {
        readonly float[] samples = new float[Rate * 22 / 10];
        readonly System.Random random = new System.Random(297);

        // Rounded attack and a parabolic tail that reaches zero at note end.
        static float Envelope(float t, float attack) {
            if (t < attack) {
                float u = t / attack;
                return u * (2 - u);
            }
            float fade = (1 - t) / (1 - attack);
            return fade * fade;
        }

        public void Bell(float start, float pitch, float gain, float length) {
            Tone(start, length, pitch, pitch, gain, .007f);
            Tone(start, length * .61f, pitch * 2.011f, pitch * 2, gain * .27f, .004f);
        }

        public void Tone(float start, float length, float from, float to, float gain, float attack) {
            int offset = (int)(Rate * start), count = (int)(Rate * length);
            double phase = 0;
            for (int i = 0; i < count && i + offset < samples.Length; i++) {
                float t = i / (float)count;
                phase += 2 * Math.PI / Rate * (from + (to - from) * t);
                samples[offset + i] += gain * Envelope(t, attack / length) * (float)Math.Sin(phase);
            }
        }

        public void Air(float start, float length, float gain) {
            int offset = (int)(Rate * start), count = (int)(Rate * length);
            float fast = 0, slow = 0;
            for (int i = 0; i < count && i + offset < samples.Length; i++) {
                float t = i / (float)count;
                float noise = (float)random.NextDouble() * 2 - 1;
                fast += (.42f - .30f * t) * (noise - fast);
                slow += .048f * (noise - slow);
                samples[offset + i] += gain * Envelope(t, .23f) * (fast - slow);
            }
        }

        public AudioClip Render(string label, float ceiling) {
            float peak = 0;
            foreach (float value in samples) peak = Math.Max(peak, Math.Abs(value));
            if (peak > ceiling) {
                float trim = ceiling / peak;
                for (int i = 0; i < samples.Length; i++) samples[i] *= trim;
            }
            var clip = AudioClip.Create(label, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
