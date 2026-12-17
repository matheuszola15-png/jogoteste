using UnityEngine;

// Sons gerados por código (sem arquivos de áudio por enquanto).
public class Sfx : MonoBehaviour
{
    public const int Shot = 0, Boom = 1, Swing = 2, Hit = 3, Hurt = 4, Pick = 5, Ui = 6, Win = 7;
    AudioSource src;
    AudioClip[] clips;
    const int SR = 44100;

    void Awake()
    {
        src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        clips = new AudioClip[8];
        clips[Shot] = Noise(0.13f, 3f, 2200f, 0.55f);
        clips[Boom] = Noise(0.55f, 2f, 420f, 1f);
        clips[Swing] = Tone(0, 340f, 110f, 0.13f, 0.35f);
        clips[Hit] = Tone(1, 190f, 80f, 0.08f, 0.25f);
        clips[Hurt] = Tone(2, 150f, 55f, 0.22f, 0.35f);
        clips[Pick] = Tone(3, 720f, 1150f, 0.09f, 0.25f);
        clips[Ui] = Tone(3, 520f, 540f, 0.05f, 0.18f);
        clips[Win] = Tone(0, 380f, 820f, 0.6f, 0.3f);
    }

    public void Play(int i, float vol = 1f)
    {
        if (clips != null && i >= 0 && i < clips.Length && clips[i] != null) src.PlayOneShot(clips[i], vol);
    }

    AudioClip Noise(float len, float pow, float cutoff, float gain)
    {
        int n = (int)(SR * len);
        float[] d = new float[n];
        float a = cutoff * 2f * Mathf.PI / SR;
        a = a / (a + 1f);
        float y = 0f;
        for (int i = 0; i < n; i++)
        {
            float x = (Random.value * 2f - 1f) * Mathf.Pow(1f - i / (float)n, pow);
            y += a * (x - y);
            d[i] = Mathf.Clamp(y * gain * 2.5f, -1f, 1f);
        }
        AudioClip c = AudioClip.Create("noise", n, 1, SR, false);
        c.SetData(d, 0);
        return c;
    }

    // wave: 0 triângulo, 1 quadrada, 2 serra, 3 seno
    AudioClip Tone(int wave, float f0, float f1, float len, float gain)
    {
        int n = (int)(SR * len);
        float[] d = new float[n];
        float ph = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float f = f0 * Mathf.Pow(f1 / f0, t);
            ph += f / SR;
            float p = ph - Mathf.Floor(ph);
            float s;
            if (wave == 0) s = 4f * Mathf.Abs(p - 0.5f) - 1f;
            else if (wave == 1) s = p < 0.5f ? 1f : -1f;
            else if (wave == 2) s = 2f * p - 1f;
            else s = Mathf.Sin(p * Mathf.PI * 2f);
            float env = Mathf.Exp(-t * 5f) * Mathf.Min(1f, i / 80f);
            d[i] = s * env * gain;
        }
        AudioClip c = AudioClip.Create("tone", n, 1, SR, false);
        c.SetData(d, 0);
        return c;
    }
}
