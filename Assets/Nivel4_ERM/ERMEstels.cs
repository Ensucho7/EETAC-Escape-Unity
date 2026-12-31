using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EETAC
{
    public class ERMEstels : MonoBehaviour
    {
        Material llum;
        Mesh estels;

        public void Prepara(Material material)
        {
            llum = material;
            var pols = new GameObject("Pols en suspensió").AddComponent<ParticleSystem>();
            pols.transform.SetParent(transform,false);
            pols.transform.position = new Vector3(-1,1.3f,0);
            pols.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = pols.main;
            main.startSpeed = .048f;
            main.startSize = new ParticleSystem.MinMaxCurve(.005f,.016f);
            main.prewarm = true;
            main.maxParticles = 210;
            main.startColor = new Color(1,.75f,.41f,.68f);
            var emissio = pols.emission;
            emissio.rateOverTime = 42;
            var caixa = pols.shape;
            caixa.shapeType = ParticleSystemShapeType.Box;
            caixa.scale = new Vector3(7,2.4f,8);
            var color = pols.colorOverLifetime;
            color.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white,0), new GradientColorKey(Color.white,1) },
                new[] { new GradientAlphaKey(0,0), new GradientAlphaKey(1,.5f), new GradientAlphaKey(0,1) });
            color.color = g;
            pols.GetComponent<ParticleSystemRenderer>().sharedMaterial = llum;
            pols.Play();
        }

        public void Constellacio()
        {
            StartCoroutine(Dibuixa());
        }

        IEnumerator Dibuixa()
        {
            Vector3 a = new Vector3(-2,3.18f,.3f), b = new Vector3(1.85f,3.18f,1.47f);
            Vector3 c = new Vector3(.27f,3.18f,-1.69f), d = new Vector3(-.2f,3.18f,-.41f);
            Vector3 e = new Vector3(-.94f,3.18f,-.16f), f = new Vector3(-.8f,3.18f,-1.37f);
            Vector3[] punts = { a,b,c,d,b,e,a,e,f,d };
            MarcaEstels(new[] { a,b,c,d,e,f });
            var linia = new GameObject("Constel·lació de l’avió").AddComponent<LineRenderer>();
            linia.transform.SetParent(transform,false);
            linia.sharedMaterial = llum;
            linia.startWidth = linia.endWidth = .021f;
            linia.startColor = new Color(.25f,.9f,1,.75f);
            linia.endColor = new Color(1,.75f,.45f,.85f);
            linia.positionCount = 1;
            linia.SetPosition(0,a);
            for (int i=1; i<punts.Length; i++)
            {
                linia.positionCount = i+1;
                for (float t=0; t<1; t+=Time.deltaTime*4)
                {
                    linia.SetPosition(i,Vector3.Lerp(punts[i-1],punts[i],t));
                    yield return null;
                }
                linia.SetPosition(i,punts[i]);
            }
        }

        void MarcaEstels(Vector3[] centres)
        {
            var punts = new List<Vector3>();
            var colors = new List<Color>();
            var cares = new List<int>();
            foreach (var centre in centres)
            {
                int inici = punts.Count;
                punts.Add(centre);
                colors.Add(Color.white);
                for (int i=0; i<16; i++)
                {
                    float angle = i*Mathf.PI/8;
                    float radi = i%4 == 0 ? .19f : .042f;
                    punts.Add(centre + radi*new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle)));
                    colors.Add(new Color(.65f,.92f,1,i%4 == 0 ? 0 : .85f));
                    cares.Add(inici);
                    cares.Add(inici+1+i);
                    cares.Add(inici+1+(i+1)%16);
                }
            }
            var nodes = new GameObject("Estels de l’avió");
            nodes.transform.SetParent(transform,false);
            estels = new Mesh { name = nodes.name };
            estels.SetVertices(punts);
            estels.SetColors(colors);
            estels.SetTriangles(cares,0);
            nodes.AddComponent<MeshFilter>().sharedMesh = estels;
            nodes.AddComponent<MeshRenderer>().sharedMaterial = llum;
        }

        void OnDestroy()
        {
            if (estels) Destroy(estels);
        }
    }
}
