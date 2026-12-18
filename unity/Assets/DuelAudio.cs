using System;
using UnityEngine;

// Cues share the same time origin. Pre-rendering each layer keeps the duel
// independent of frame rate without storing all 18 combinations as clips.
public sealed class DuelAudio {
    const int Rate = 32000;
    const float Launch = .72f, Collision = .90f, Push = 1.32f, Hit = 1.60f;
    readonly AudioSource source;
    readonly AudioClip beam;
    readonly AudioClip[] surges = new AudioClip[3];
    readonly AudioClip[] endings = new AudioClip[3];
    readonly AudioClip shield;
    readonly AudioClip objective,questComplete;

    public DuelAudio(AudioSource source) {
        this.source = source;
        // The common clip has its own peak trim. The colour and outcome
        // layers are completely silent until the beam breaks through.
        beam = Beam();
        surges[0] = Surge(293.66f, 0);
        surges[1] = Surge(369.99f, 1);
        surges[2] = Surge(440f, 2);
        for (int i = -1; i <= 1; i++) endings[i + 1] = Ending(i);

        var glass = new Layer();
        glass.Tone(Hit, .43f, 588, 583, .065f, .003f);
        glass.Tone(Hit, .34f, 1383, 1376, .038f, .002f);
        glass.Tone(Hit + .04f, .55f, 1760, 1760, .024f, .006f);
        glass.Air(Hit, .11f, .025f);
        shield = glass.Render("Crystal shield", .15f);
        objective = Reward(false);
        questComplete = Reward(true);
    }

    public void Play(int outcome, int colour, bool block) {
        source.PlayOneShot(beam);
        source.PlayOneShot(surges[Mathf.Clamp(colour, 0, 2)]);
        source.PlayOneShot(endings[Math.Sign(outcome) + 1]);
        if (block) source.PlayOneShot(shield);
    }

    public void Quest(bool complete) {
        source.PlayOneShot(complete ? questComplete : objective);
    }

    static AudioClip Reward(bool complete) {
        // Both cues start with the familiar rising fourth.
        var cue = new Layer(complete ? 1.55f : .49f);
        cue.Bell(0, 880, .092f, .23f);
        cue.Tone(.012f, .11f, 880, 1174.66f, .023f, .056f);
        cue.Bell(.105f, 1174.66f, .103f, .37f);
        cue.Tone(.109f, .34f, 587.33f, 587.33f, .046f, .024f);
        if (!complete) return cue.Render("Objective twinkle", .17f);

        // Ascending chimes over a warm string swell. Let the low fifth
        // resolve to D major as the last objective is crossed out.
        cue.Ensemble(.012f, .46f, 220, .068f);
        cue.Ensemble(.055f, .42f, 440, .041f);
        cue.Bell(.205f, 1479.98f, .076f, .42f);
        cue.Bell(.314f, 1760, .066f, .46f);
        cue.Air(.22f, .34f, .028f);
        cue.Ensemble(.37f, 1.18f, 146.83f, .084f);
        cue.Ensemble(.39f, 1.14f, 293.66f, .062f);
        cue.Ensemble(.407f, 1.10f, 369.99f, .053f);
        cue.Ensemble(.424f, 1.07f, 440, .044f);
        cue.Bell(.433f, 587.33f, .082f, 1.09f);
        cue.Bell(.467f, 880, .068f, .98f);
        cue.Bell(.493f, 1174.66f, .078f, 1.04f);
        cue.Bell(.695f, 1760, .032f, .73f);
        cue.Bell(.81f, 2349.32f, .022f, .72f);
        return cue.Render("Quest fanfare", .245f);
    }

    static AudioClip Beam() {
        var phrase = new Layer();
        phrase.Tone(0, Launch, 147, 294, .086f, .54f);
        phrase.Tone(.08f, .64f, 220, 440, .04f, .49f);
        phrase.Air(.12f, .60f, .058f);
        float[] notes = { 294, 440, 587, 880, 1175 };
        for (int i = 0; i < notes.Length; i++) {
            phrase.Bell(.055f + i * .133f, notes[i], .046f, .27f);
        }
        phrase.Tone(Launch, .19f, 932, 147, .112f, .006f);
        phrase.Tone(Launch, .17f, 186, 64, .141f, .004f);
        phrase.Air(Launch, .23f, .164f);
        phrase.Air(Collision, .19f, .199f);
        phrase.Tone(Collision, .20f, 295, 76, .182f, .004f);
        phrase.Bell(Collision, 1174.66f, .064f, .32f);
        phrase.Arc(Collision, Push-Collision+.055f);
        return phrase.Render("Crossed beams", .36f);
    }

    static AudioClip Surge(float root, int element) {
        var phrase = new Layer();
        phrase.Tone(Push, .28f, root * .66f, root * 2, .125f, .17f);
        phrase.Air(Push, .30f, .17f);
        if (element == 0) {
            for (int i = 0; i < 6; i++) phrase.Air(Push + i * .046f, .032f, .099f);
        } else if (element == 1) {
            phrase.Tone(Push, .27f, 740, 1110, .042f, .076f);
            phrase.Tone(Push+.06f, .22f, 1110, 740, .025f, .062f);
        } else {
            for (int i = 0; i < 4; i++) phrase.Tone(Push + i * .052f, .12f,
                420 + i * 94, 960 + i * 115, .048f, .014f);
        }
        return phrase.Render("Breakthrough " + element, .24f);
    }

    static AudioClip Ending(int outcome) {
        var ending = new Layer();
        ending.Air(Hit, .17f, .16f);
        ending.Tone(Hit, .29f, 185, 58, .19f, .005f);
        if (outcome > 0) {
            ending.Bell(Hit, 587.33f, .078f, .59f);
            ending.Bell(Hit + .087f, 739.99f, .065f, .50f);
            ending.Bell(Hit + .174f, 880, .056f, .42f);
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
        readonly float[] samples;
        readonly System.Random random = new System.Random(297);

        public Layer(float seconds = 2.2f) {
            samples = new float[(int)(Rate * seconds)];
        }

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

        // Slightly detuned voices and staggered attacks soften the chord
        // beneath the bells. The upper harmonics die away first.
        public void Ensemble(float start, float length, float pitch, float gain) {
            Tone(start, length, pitch*.997f, pitch, gain*.66f, .087f);
            Tone(start+.014f, length-.014f, pitch*1.004f, pitch*1.001f, gain*.48f, .11f);
            Tone(start, length*.83f, pitch*2, pitch*2, gain*.29f, .058f);
            Tone(start, length*.64f, pitch*2.996f, pitch*3, gain*.13f, .067f);
        }

        // Accelerating tremolo and FM sidebands build pressure while the
        // two beams hold in place. Both oscillators follow the same envelope.
        public void Arc(float start, float length) {
            int offset=(int)(Rate*start), count=(int)(Rate*length);
            double phase=0, pulse=0;
            for (int i=0; i<count; i++) {
                float t=i/(float)count;
                phase+=2*Math.PI*(147+73*t*t)/Rate;
                pulse+=2*Math.PI*(8+21*t)/Rate;
                double carrier=Math.Sin(phase+(.4+.8*t)*Math.Sin(3*phase));
                double gain=(.072+.061*t)*(.75+.25*Math.Cos(pulse));
                float fade=Math.Min(1,Math.Min(24*t,9*(1-t)));
                samples[offset+i]+=fade*(float)(carrier*gain);
            }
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
