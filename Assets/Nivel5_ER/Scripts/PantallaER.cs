using UnityEngine;

// El monitor forma part d'una sola malla amb la taula. Només se substitueix
// la zona de pantalla de l'atles, sense alterar el material de la resta de la sala.
internal sealed class PantallaER
{
    const int W = 256, H = 144;
    readonly Texture2D pantalla;
    readonly Renderer monitor;
    readonly Color32[] pixels = new Color32[W*H];
    readonly Color32 fons = new Color32(9,28,39,255), graella = new Color32(29,62,74,255);
    readonly Color32 verd = new Color32(65,229,196,255), ambre = new Color32(255,174,61,255);
    int darrer = -1;

    public PantallaER(Renderer receptor)
    {
        monitor = receptor;
        pantalla = new Texture2D(W,H,TextureFormat.RGBA32,true);
        pantalla.wrapMode = TextureWrapMode.Clamp;
        var bloc = new MaterialPropertyBlock();
        bloc.SetTexture("_Monitor",pantalla);
        bloc.SetFloat("_Actiu",1);
        monitor.SetPropertyBlock(bloc);
    }

    void Rect(int x,int y,int w,int h,Color32 color)
    {
        for (int j=y; j<y+h; j++)
            for (int i=x; i<x+w; i++) pixels[(H-1-j)*W+i] = color;
    }

    // Matriu de punts del visor RX.
    static readonly string[] tipus = {
        "01110100011000110001100011000101110", // O
        "11110100011000111110101001001010001", // R
        "10001100010101000100010101000110001", // X
        "01111100001000010000100001000001111", // C
        "10001110011010110011100011000110001", // N
        "11111100001000011110100001000011111", // E
        "11111001000010000100001000010000100", // T
        "01110100011000111111100011000110001", // A
        "01111100001000001110000010000111110", // S
        "10001100010101000100001000010000100", // Y
        "10000100001000010000100001000011111", // L
        "01110100011000010111100011000101110"  // G
    };
    void Text(string s,int y,int mida,Color32 c)
    {
        int x=(W-(s.Length*6-1)*mida)/2;
        foreach(char lletra in s)
        {
            int k="ORXCNETASYLG".IndexOf(lletra);
            if(k>=0) for(int j=0;j<35;j++)
                if(tipus[k][j]=='1') Rect(x+j%5*mida,y+j/5*mida,mida,mida,c);
            x+=6*mida;
        }
    }

    public void Mostra(float nivell, bool connectat)
    {
        int valor = Mathf.RoundToInt(nivell*100) + (connectat ? 101 : 0);
        if (valor==darrer) return;
        darrer=valor;
        var tinta = connectat ? verd : ambre;
        Rect(0,0,W,H,fons);
        Text(connectat ? "CONNECTAT" : nivell < .12f ? "SENSE SENYAL" : "CERCANT",36,3,tinta);
        for(int i=0;i<24;i++) Rect(9+10*i,68,8,7,i<nivell*24 ? tinta : graella);
        for(int i=0;i<15;i++) Rect(16+i*16,85,1,48,graella);
        for(int j=0;j<5;j++) Rect(16,85+j*12,225,1,graella);
        int prev=109;
        for(int x=0;x<225;x++)
        {
            int y = 109 + Mathf.RoundToInt(19*nivell*Mathf.Sin(x*.14f) + 4*(1-nivell)*Mathf.Sin(x*2.35f));
            Rect(x+16,Mathf.Min(y,prev),1,2+Mathf.Abs(y-prev),tinta);
            prev=y;
        }
        pantalla.SetPixels32(pixels);
        pantalla.Apply();
    }
    public void Destrueix()
    {
        if (monitor) monitor.SetPropertyBlock(null);
        Object.Destroy(pantalla);
    }
}
