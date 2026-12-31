using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace EETAC
{
    public class ERMVol : MonoBehaviour
    {
        [SerializeField] Shader paper;
        [SerializeField] MeshRenderer[] aula;
        [SerializeField] Texture2D indicadors, bitllet;
        [SerializeField] Vector3[] taules;
        [SerializeField] AudioClip clic, vol, encert, pany;

        readonly ERMAvio[] avions = new ERMAvio[3];
        readonly RawImage[] barres = new RawImage[3];
        AudioSource so;
        Material solid, llum;
        MaterialPropertyBlock propietats;
        Text comptador, finalAvions;
        RectTransform targeta;
        int trobats;
        float hora, secret, sortida;
        Coroutine transicio;
        bool planol;

        public void Prepara(Text objectiu, Text pistes, Text ajuda, RectTransform[] marques, Button repeteix)
        {
            propietats = new MaterialPropertyBlock();
            so = gameObject.AddComponent<AudioSource>();
            so.playOnAwake = false;
            solid = new Material(paper);
            llum = new Material(paper) { renderQueue = 3010 };
            llum.SetFloat("_Desti", (int)UnityEngine.Rendering.BlendMode.One);
            llum.SetFloat("_Escriu", 0);
            for (int i = 0; i < avions.Length; i++)
            {
                var avio = new GameObject("Avió de paper " + (i + 1));
                avio.transform.SetParent(transform, false);
                avio.transform.position = taules[i];
                avio.transform.LookAt(new Vector3(0, taules[i].y, 0));
                avions[i] = avio.AddComponent<ERMAvio>();
                avions[i].Prepara(solid, llum, i);
            }
            gameObject.AddComponent<ERMEstels>().Prepara(llum);

            Capcalera(objectiu, new Rect(0,0,680,100), new Vector2(376,-82));
            Capcalera(pistes, new Rect(0,114,468,100), new Vector2(-270,-82));
            for (int i=0; i<barres.Length; i++)
            {
                var barra = Imatge("Progrés",pistes.transform.parent,null);
                barra.anchoredPosition = new Vector2(130+30*i,25);
                barra.sizeDelta = new Vector2(21,6);
                barres[i] = barra.GetComponent<RawImage>();
                barres[i].color = Color.clear;
            }
            Retalla(ajuda.transform.parent, new Rect(0,358,864,60));
            ajuda.fontSize = 24;
            StartCoroutine(AmagaAjuda(ajuda.transform.parent.gameObject));
            for (int i = 0; i < marques.Length; i++)
            {
                Retalla(marques[i], new Rect(8+109*i,246,96,96));
                marques[i].sizeDelta = Vector2.one * 71;
            }
            var icona = Imatge("Avions", objectiu.transform.parent, indicadors);
            Retalla(icona, new Rect(0,423,176,62));
            icona.anchoredPosition = new Vector2(-251,-87);
            comptador = Etiqueta(icona, objectiu, new Vector2(26,0), 26, Color.white);
            comptador.text = "0 / 3";

            var fons = repeteix.transform.parent;
            foreach (Transform fill in fons) if (fill != repeteix.transform) fill.gameObject.SetActive(false);
            var ombra = Imatge("Fons",fons,null);
            ombra.sizeDelta = new Vector2(6200,5400);
            ombra.GetComponent<RawImage>().color = new Color(.015f,.025f,.09f,.76f);
            targeta = Imatge("Targeta d’embarcament",fons,bitllet);
            targeta.sizeDelta = new Vector2(1260,564);
            repeteix.transform.SetParent(targeta,false);
            var boto = (RectTransform)repeteix.transform;
            boto.anchorMin = boto.anchorMax = Vector2.one*.5f;
            boto.anchoredPosition = new Vector2(451,-167);
            boto.localScale = Vector3.one*.66f;
            finalAvions = Etiqueta(targeta, objectiu, new Vector2(-98,-172), 47, new Color(.06f,.09f,.18f));
        }

        IEnumerator AmagaAjuda(GameObject ajuda)
        {
            var grup = ajuda.AddComponent<CanvasGroup>();
            yield return new WaitForSeconds(7);
            while (grup.alpha > 0)
            {
                grup.alpha = Mathf.Max(0,grup.alpha-Time.deltaTime*2);
                yield return null;
            }
            ajuda.SetActive(false);
        }

        void Capcalera(Text t, Rect retall, Vector2 pos)
        {
            var pare = (RectTransform)t.transform.parent;
            Retalla(pare,retall);
            pare.anchoredPosition = pos;
            t.rectTransform.sizeDelta = new Vector2(retall.width-126,46);
            t.rectTransform.anchoredPosition = new Vector2(47,-13);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 17;
            t.resizeTextMaxSize = 26;
        }

        void Retalla(Transform pare, Rect retall)
        {
            var imatge = pare.GetComponent<RawImage>();
            imatge.texture = indicadors;
            imatge.uvRect = new Rect(retall.x/1024, 1-retall.yMax/512, retall.width/1024, retall.height/512);
            imatge.rectTransform.sizeDelta = retall.size;
        }

        static RectTransform Imatge(string nom, Transform pare, Texture2D textura)
        {
            var imatge = new GameObject(nom,typeof(RawImage)).GetComponent<RawImage>();
            imatge.transform.SetParent(pare,false);
            imatge.raycastTarget = false;
            imatge.texture = textura;
            if (textura) imatge.SetNativeSize();
            return imatge.rectTransform;
        }

        static Text Etiqueta(Transform pare, Text model, Vector2 pos, int mida, Color color)
        {
            var t = new GameObject("Avions trobats",typeof(Text)).GetComponent<Text>();
            t.transform.SetParent(pare,false);
            t.raycastTarget = false;
            t.font = model.font;
            t.fontSize = mida;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = color;
            t.rectTransform.anchoredPosition = pos;
            t.rectTransform.sizeDelta = new Vector2(155,70);
            return t;
        }
        public int BuscaAvio(Camera vista)
        {
            for (int i = 0; i < avions.Length; i++)
            {
                if (avions[i] == null) continue;
                Vector3 p = vista.WorldToViewportPoint(taules[i]);
                if (p.z > 0 && p.y > -.18f && p.y < .97f && Mathf.Abs(p.x-.5f) < .31f &&
                    Vector3.Distance(vista.transform.position,taules[i]) < 1.8f)
                    return i;
            }
            return -1;
        }

        public string Enlaira(int i)
        {
            so.PlayOneShot(vol,.36f);
            avions[i].Vola(new Vector3(0,2.95f,0));
            avions[i] = null;
            trobats++;
            comptador.text = trobats+" / 3";
            if (trobats == 3)
            {
                StartCoroutine(ObreCel());
                return "Mira amunt! Has encès el planetari";
            }
            return trobats == 1 ? "Primer vol! Busca dos avions més" : "Dos en vol. En falta un!";
        }

        public void Clic()
        {
            so.PlayOneShot(clic,.24f);
        }

        public void CanviaLlum(int reptes, bool obert)
        {
            so.PlayOneShot(obert ? pany : encert,.35f);
            barres[reptes-1].color = new Color(.36f,1,.84f);
            if (obert) planol = false;
            if (transicio != null) StopCoroutine(transicio);
            transicio = StartCoroutine(Posta(reptes/3f, obert));
        }

        IEnumerator Posta(float novaHora, bool obert)
        {
            float inici = hora;
            for (float t=0; t<1; t+=Time.deltaTime*.65f)
            {
                hora = Mathf.SmoothStep(inici,novaHora,t);
                if (obert) sortida = Mathf.SmoothStep(0,1,t);
                Actualitza();
                yield return null;
            }
            hora = novaHora;
            if (obert) sortida = 1;
            Actualitza();
            transicio = null;
        }

        IEnumerator ObreCel()
        {
            yield return new WaitForSeconds(.65f);
            for (float t=0; t<1; t+=Time.deltaTime*.6f)
            {
                secret = Mathf.SmoothStep(0,1,t);
                Actualitza();
                yield return null;
            }
            secret = 1;
            Actualitza();
            GetComponent<ERMEstels>().Constellacio();
        }

        void Actualitza()
        {
            propietats.SetFloat("_Planol",planol ? 1 : 0);
            propietats.SetFloat("_Hora",hora);
            propietats.SetFloat("_Secret",secret);
            propietats.SetFloat("_Sortida",sortida);
            foreach (var malla in aula) malla.SetPropertyBlock(propietats);
        }

        public bool AlternaPlanol()
        {
            planol = !planol;
            Actualitza();
            return planol;
        }

        public void Final()
        {
            so.PlayOneShot(encert,.35f);
            finalAvions.text = trobats+" / 3";
            StartCoroutine(Embarca());
        }

        IEnumerator Embarca()
        {
            for (float t=0; t<1; t+=Time.deltaTime*1.65f)
            {
                float f = Mathf.Pow(1-t,4);
                targeta.anchoredPosition = new Vector2(0,-850*f);
                targeta.localRotation = Quaternion.Euler(0,0,-12*f);
                yield return null;
            }
            targeta.anchoredPosition = Vector2.zero;
            targeta.localRotation = Quaternion.identity;
        }

        void OnDestroy()
        {
            Destroy(solid);
            Destroy(llum);
        }
    }
}
