using UnityEngine;

namespace EETAC
{
    // Àudio 100% procedural (cap fitxer extern): tictac del rellotge,
    // zumbit de la consola encesa i efectes de clic, pèrdua, èxit i porta.
    public class MVSo : MonoBehaviour
    {
        [SerializeField] AudioSource tictac;
        [SerializeField] AudioSource zumbit;
        [SerializeField] AudioSource efectes;
        [SerializeField] float intervalTictac = 1f;

        const int SampleRate = 22050;
        float comptador;
        AudioClip clipClic, clipStall, clipConfirmacio, clipTictac, clipPorta, clipHum;

        void Start()
        {
            clipClic = CreaTo(640f, 0.05f, false);
            clipStall = CreaTo(880f, 0.28f, true);
            clipConfirmacio = CreaDosTons(523f, 784f, 0.32f);
            clipTictac = CreaImpuls(0.035f, 1400f);
            clipPorta = CreaImpuls(0.9f, 220f);
            clipHum = CreaHum(0.2f);

            if (tictac != null) tictac.clip = clipTictac;
            if (zumbit != null) { zumbit.clip = clipHum; zumbit.loop = true; }
        }

        void Update()
        {
            if (tictac == null || clipTictac == null) return;
            comptador += Time.deltaTime;
            if (comptador >= intervalTictac)
            {
                comptador -= intervalTictac;
                tictac.PlayOneShot(clipTictac);
            }
        }

        public void ActivaZumbit(bool actiu)
        {
            if (zumbit == null || clipHum == null) return;
            if (actiu && !zumbit.isPlaying) zumbit.Play();
            else if (!actiu && zumbit.isPlaying) zumbit.Stop();
        }

        public void Clic() => Reprodueix(clipClic);
        public void Stall() => Reprodueix(clipStall);
        public void Confirmacio() => Reprodueix(clipConfirmacio);
        public void Porta() => Reprodueix(clipPorta);

        void Reprodueix(AudioClip clip)
        {
            if (efectes != null && clip != null) efectes.PlayOneShot(clip);
        }

        static AudioClip CreaTo(float freq, float dur, bool quadrada)
        {
            int n = (int)(SampleRate * dur);
            float[] dades = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float o = quadrada ? (Mathf.Sin(2f * Mathf.PI * freq * t) >= 0f ? 1f : -1f)
                                   : Mathf.Sin(2f * Mathf.PI * freq * t);
                dades[i] = o * Envolupant(i, n) * 0.22f;
            }
            return FesClip("MV_To", dades);
        }

        static AudioClip CreaDosTons(float f1, float f2, float dur)
        {
            int n = (int)(SampleRate * dur);
            float[] dades = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float f = i < n / 2 ? f1 : f2;
                dades[i] = Mathf.Sin(2f * Mathf.PI * f * t) * Envolupant(i, n) * 0.22f;
            }
            return FesClip("MV_Confirmacio", dades);
        }

        static AudioClip CreaImpuls(float dur, float freqTall)
        {
            int n = (int)(SampleRate * dur);
            float[] dades = new float[n];
            System.Random r = new System.Random(1234);
            float suavit = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float soroll = (float)r.NextDouble() * 2f - 1f;
                suavit = Mathf.Lerp(suavit, soroll, Mathf.Clamp01(freqTall / SampleRate * 6f));
                float decaiment = Mathf.Exp(-t / Mathf.Max(0.02f, dur * 0.28f));
                dades[i] = suavit * decaiment * 0.35f;
            }
            return FesClip("MV_Impuls", dades);
        }

        // 0,2 s amb 50/100/150 Hz: nombre enter de cicles, bucle sense tall.
        static AudioClip CreaHum(float dur)
        {
            int n = (int)(SampleRate * dur);
            float[] dades = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                dades[i] = (Mathf.Sin(2f * Mathf.PI * 50f * t) * 0.5f +
                            Mathf.Sin(2f * Mathf.PI * 100f * t) * 0.3f +
                            Mathf.Sin(2f * Mathf.PI * 150f * t) * 0.15f) * 0.08f;
            }
            return FesClip("MV_Zumbit", dades);
        }

        static float Envolupant(int i, int n)
        {
            float t = i / (float)Mathf.Max(1, n - 1);
            return Mathf.Min(1f, t * 12f) * Mathf.Min(1f, (1f - t) * 12f);
        }

        static AudioClip FesClip(string nom, float[] dades)
        {
            AudioClip c = AudioClip.Create(nom, dades.Length, 1, SampleRate, false);
            c.SetData(dades, 0);
            return c;
        }
    }
}
