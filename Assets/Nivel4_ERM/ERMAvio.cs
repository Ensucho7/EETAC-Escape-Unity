using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EETAC
{
    public class ERMAvio : MonoBehaviour
    {
        Mesh paper, espurnes;
        Transform llum;
        Color tinta;
        float fase;
        bool volant;

        public void Prepara(Material solid, Material glow, int index)
        {
            tinta = index == 0 ? new Color32(255, 158, 37, 255) :
                    index == 1 ? new Color32(28, 222, 209, 255) : new Color32(255, 94, 89, 255);
            tinta = tinta.linear;
            fase = index * 2.1f;
            paper = CreaMalla(transform, solid);
            llum = new GameObject("Espurnes").transform;
            llum.SetParent(transform, false);
            espurnes = CreaMalla(llum, glow);
            Dibuixa(index);
        }

        static Mesh CreaMalla(Transform pare, Material material)
        {
            Mesh malla = new Mesh { name = pare.name };
            pare.gameObject.AddComponent<MeshFilter>().sharedMesh = malla;
            var renderer = pare.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return malla;
        }

        void Dibuixa(int index)
        {
            var punts = new List<Vector3>();
            var colors = new List<Color>();
            var cares = new List<int>();
            void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color, float opacitat = 1)
            {
                int i = punts.Count;
                punts.Add(a); punts.Add(b); punts.Add(c);
                colors.Add(color);
                color.a = opacitat;
                colors.Add(color); colors.Add(color);
                cares.Add(i); cares.Add(i + 1); cares.Add(i + 2);
            }
            void Desa(Mesh malla)
            {
                malla.SetVertices(punts);
                malla.SetColors(colors);
                malla.SetTriangles(cares, 0);
                punts.Clear(); colors.Clear(); cares.Clear();
            }

            var nas = new Vector3(0, .018f, .21f);
            var quilla = new Vector3(0, -.078f, -.115f);
            var ivori = new Color(1f, .92f, .73f);
            for (int s = -1; s <= 1; s += 2)
            {
                var plec = new Vector3(.018f * s, .004f, -.13f);
                var ala = new Vector3(.156f * s, .036f, -.16f);
                var vora = new Vector3(.168f * s, .064f, -.158f);
                Triangle(nas, quilla, plec, Color.Lerp(tinta, Color.black, .66f));
                Triangle(nas, ala, vora, tinta);

                // Les franges formen part del paper per evitar superfícies superposades.
                Vector3 anterior = plec;
                void Franja(float fins, Color color)
                {
                    var seguent = Vector3.Lerp(plec, ala, fins);
                    Triangle(nas, anterior, seguent, color);
                    anterior = seguent;
                }
                Franja(.14f, Color.Lerp(ivori, tinta, .4f));
                Franja(.56f, s < 0 ? ivori : new Color(.83f, .75f, .63f));
                for (int j = 0; j <= index; j++)
                {
                    Franja(.63f + j * .12f, tinta);
                    Franja(.68f + j * .12f, ivori);
                }
                Franja(1, ivori);
            }
            Desa(paper);

            for (int i = 0; i < 7; i++)
            {
                var angle = Quaternion.Euler(0, i * 360f / 7, 0);
                var centre = angle * new Vector3(.154f, .04f + i * .023f, 0);
                var radi = i % 2 == 0 ? .022f : .012f;
                var color = Color.Lerp(tinta, ivori, .55f);
                for (int j = 0; j < 4; j++)
                {
                    var eix = Quaternion.Euler(0, j * 90, 0) * Vector3.right * radi;
                    Triangle(centre, centre + eix, centre + eix * .16f + Vector3.up * radi * .18f, color, 0);
                    Triangle(centre, centre + eix, centre + eix * .16f - Vector3.up * radi * .18f, color, 0);
                    Triangle(centre, centre + Vector3.up * radi * 1.45f, centre + eix * .18f, color, 0);
                    Triangle(centre, centre - Vector3.up * radi * 1.45f, centre + eix * .18f, color, 0);
                }
            }
            Desa(espurnes);
        }

        void Update()
        {
            if (volant) return;
            float t = Time.time + fase;
            llum.localRotation = Quaternion.Euler(0, t * 38, 0);
            llum.localPosition = Vector3.up * (.022f * Mathf.Sin(t * 2));
            llum.localScale = Vector3.one * (1 + .12f * Mathf.Cos(t * 3));
        }

        public void Vola(Vector3 desti)
        {
            if (volant) return;
            volant = true;
            llum.gameObject.SetActive(false);
            StartCoroutine(Enlaira(desti));
        }

        IEnumerator Enlaira(Vector3 desti)
        {
            var cua = new GameObject("Estela");
            cua.transform.SetParent(transform, false);
            var estela = cua.AddComponent<TrailRenderer>();
            estela.sharedMaterial = llum.GetComponent<MeshRenderer>().sharedMaterial;
            estela.time = .52f;
            estela.minVertexDistance = .023f;
            estela.startWidth = .032f;
            estela.endWidth = 0;
            estela.startColor = Color.Lerp(tinta, Color.white, .65f);
            estela.endColor = new Color(tinta.r, tinta.g, tinta.b, 0);

            Vector3 a = transform.position;
            Vector3 b = a + transform.forward * .9f + Vector3.up * .32f;
            Vector3 c = Vector3.Lerp(a, desti, .58f) + transform.right * 1.1f;
            c.y = Mathf.Min(2.85f, desti.y + .7f);
            for (float t = 0; t < 1; t += Time.deltaTime / 1.65f)
            {
                float u = 1 - t;
                Vector3 pos = u*u*u*a + 3*u*u*t*b + 3*u*t*t*c + t*t*t*desti;
                Vector3 dir = u*u*(b-a) + 2*t*u*(c-b) + t*t*(desti-c);
                float gir = -36 * Mathf.Sin(t * 2 * Mathf.PI);
                transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir) * Quaternion.Euler(0, 0, gir));
                transform.localScale = Vector3.one * Mathf.SmoothStep(1, 0, (t - .74f) / .26f);
                yield return null;
            }
            transform.position = desti;
            GetComponent<MeshRenderer>().enabled = false;
            estela.emitting = false;
            yield return new WaitForSeconds(estela.time);
            gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            Destroy(paper);
            Destroy(espurnes);
        }
    }
}
