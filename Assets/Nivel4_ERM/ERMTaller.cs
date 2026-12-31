using UnityEngine;
using UnityEngine.UI;

namespace EETAC
{
    public class ERMTaller : MonoBehaviour
    {
        [SerializeField] ERMAula aula;

        [Header("Pont de Pratt")]
        [SerializeField] Button[] trams;
        [SerializeField] RectTransform[] barres;
        [SerializeField] Button validaPont;
        [SerializeField] Text estatPont;
        [SerializeField] GameObject reforcos;
        readonly int[] posicions = new int[3];

        [Header("Cable a tracció")]
        [SerializeField] Button[] cables;
        [SerializeField] Button validaCable;
        [SerializeField] Text estatCable;
        readonly int[] seccions = { 60, 75, 90, 120 };
        int seccio;

        [Header("Pany de la porta")]
        [SerializeField] Button[] tecles;
        [SerializeField] Button esborra;
        [SerializeField] Text entrada, estatPany;
        string codi = "";

        void Start()
        {
            for (int i = 0; i < trams.Length; i++)
            {
                int tram = i;
                trams[i].onClick.AddListener(() => GiraBarra(tram));
            }
            validaPont.onClick.AddListener(ComprovaPont);

            for (int i = 0; i < cables.Length; i++)
            {
                int cable = i;
                cables[i].onClick.AddListener(() => TriaCable(cable));
            }
            validaCable.onClick.AddListener(ComprovaCable);

            for (int i = 0; i < tecles.Length; i++)
            {
                int xifra = i;
                tecles[i].onClick.AddListener(() => PremTecla(xifra));
            }
            esborra.onClick.AddListener(Esborra);
        }

        void GiraBarra(int i)
        {
            posicions[i] = (posicions[i] + 1) % 3;
            barres[i].gameObject.SetActive(posicions[i] != 0);
            barres[i].localRotation = Quaternion.Euler(0, 0, posicions[i] == 1 ? 36 : -36);
            estatPont.text = "Cada tram necessita una diagonal.";
        }

        void ComprovaPont()
        {
            if (posicions[0] == 0 || posicions[1] == 0 || posicions[2] == 0)
                estatPont.text = "Encara hi ha trams sense reforçar.";
            else if (posicions[0] != 2 || posicions[1] != 1 || posicions[2] != 1)
                estatPont.text = "Fes que les diagonals baixin cap al centre del pont.";
            else
            {
                reforcos.SetActive(true);
                aula.Resol(barres.Length + 1); // La maqueta ja té una diagonal fixa.
            }
        }

        void TriaCable(int i)
        {
            seccio = seccions[i];
            for (int j = 0; j < cables.Length; j++)
                cables[j].targetGraphic.color = i == j ? Color.white : new Color(1, 1, 1, .03f);
            estatCable.text = "Tensió  =  18 000 / " + seccio + "  =  " + (18000 / seccio) + " MPa";
        }

        void ComprovaCable()
        {
            if (seccio == 0) estatCable.text = "Selecciona un cable.";
            else if (18000 > seccio * 200) estatCable.text = "Supera els 200 MPa. Cal més secció.";
            else if (seccio > 18000 / 200) estatCable.text = "Resisteix, però hi ha un cable més lleuger que també serveix.";
            else aula.Resol(seccio / 10);
        }

        void Esborra()
        {
            codi = "";
            entrada.text = "_   _   _";
            estatPany.text = "Introdueix les tres xifres.";
        }

        void PremTecla(int xifra)
        {
            if (codi == "") estatPany.text = "Introdueix les tres xifres.";
            codi += xifra;
            entrada.text = string.Join("   ", codi.PadRight(3, '_').ToCharArray());
            if (codi.Length == 3 && !aula.ProvaCodi(codi))
            {
                Esborra();
                if (entrada.gameObject.activeInHierarchy)
                    estatPany.text = "Codi incorrecte. Torna-ho a provar.";
            }
        }
    }
}
