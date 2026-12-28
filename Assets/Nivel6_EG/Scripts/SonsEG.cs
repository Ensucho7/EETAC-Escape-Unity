using System;
using UnityEngine;

namespace EETAC.EG
{
    // Sons curts generats per codi, per no haver d'afegir fitxers d'àudio.
    [RequireComponent(typeof(AudioSource))]
    public class SonsEG : MonoBehaviour
    {
        const int Hz = 22050;
        AudioSource font;
        AudioClip agafa, deixa, gira, pas, be, final, plotter;

        void Awake()
        {
            font = GetComponent<AudioSource>();
            var soroll = new System.Random(3);
            float Soroll() => (float)soroll.NextDouble() * 2 - 1;
            float To(float f, float t) => Mathf.Sin(2 * Mathf.PI * f * t);

            agafa = Clip("agafa", 0.12f, t => To(420 + 1800 * t, t) * Mathf.Exp(-t * 28) * 0.35f);
            deixa = Clip("deixa", 0.18f, t => (To(110, t) + Soroll() * 0.25f) * Mathf.Exp(-t * 26) * 0.5f);
            gira = Clip("gira", 0.07f, t => To(620, t) * Mathf.Exp(-t * 60) * 0.25f);
            pas = Clip("pas", 0.03f, t => Soroll() * Mathf.Exp(-t * 180) * 0.3f);
            be = Clip("be", 0.5f, t => (To(660, t) + To(990, t) * 0.5f) * Mathf.Exp(-t * 8) * 0.22f);
            final = Clip("final", 1.8f, t => (To(262, t) + To(330, t) + To(392, t) + To(523, t)) * Mathf.Min(1, t * 8) * Mathf.Exp(-t * 2.2f) * 0.13f);
            plotter = Clip("plotter", 3f, t => (Mathf.Sign(To(95 + 30 * Mathf.Sign(To(1.7f, t)), t)) * 0.07f + Soroll() * 0.03f) * (To(6, t) > -0.4f ? 1 : 0.2f));
        }

        static AudioClip Clip(string nom, float segons, Func<float, float> ona)
        {
            var dades = new float[(int)(segons * Hz)];
            for (int i = 0; i < dades.Length; i++) dades[i] = ona(i / (float)Hz);
            AudioClip c = AudioClip.Create(nom, dades.Length, 1, Hz, false);
            c.SetData(dades, 0);
            return c;
        }

        public void Toca(string nom)
        {
            AudioClip c = nom switch
            {
                "agafa" => agafa, "deixa" => deixa, "gira" => gira, "pas" => pas,
                "encaixa" => gira, "be" => be, "final" => final, _ => null
            };
            if (c != null) font.PlayOneShot(c);
        }

        public void TocaPlotter(Vector3 on) => AudioSource.PlayClipAtPoint(plotter, on, 0.9f);
    }
}
