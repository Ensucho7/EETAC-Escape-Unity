using UnityEngine;

internal sealed class PanellER
{
    static readonly Color fons = new Color32(8,28,38,243), clar = new Color32(242,246,241,255),
        gris = new Color32(178,204,208,255), or = new Color32(255,181,64,255),
        verd = new Color32(78,232,197,255), ratlla = new Color32(45,76,88,255);
    GUIStyle estil;
    float ample, alt;

    void Bloc(float x,float y,float w,float h,Color c)
    {
        GUI.color=c;
        GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
    }

    void Text(float x,float y,float w,string s,int mida,Color c,bool fort=false,TextAnchor pos=TextAnchor.MiddleLeft)
    {
        GUI.color=Color.white;
        estil.fontSize=mida;
        estil.fontStyle=fort ? FontStyle.Bold : FontStyle.Normal;
        estil.normal.textColor=c;
        estil.alignment=pos;
        GUI.Label(new Rect(x,y,w,mida+10),s,estil);
    }

    void Marca(Camera cam,Vector3 punt,string nom,Color c,bool evitaObjectiu=false)
    {
        Vector3 p=cam.WorldToViewportPoint(punt);
        if(p.z<=0 || p.x<0 || p.x>1 || p.y<0 || p.y>1) return;
        float x=Mathf.Clamp(ample*p.x,54,ample-54), y=Mathf.Clamp(alt*(1-p.y),52,alt-40);
        if (evitaObjectiu && x < 422 && y < 159) return;
        Bloc(x-5,y-5,10,10,fons); Bloc(x-3,y-3,6,6,c);
        Bloc(x-1,y-20,2,15,c); Bloc(x-50,y-46,100,26,fons);
        Text(x-50,y-45,100,nom,14,c,true,TextAnchor.MiddleCenter);
    }

    void Estat(RepteER j)
    {
        if(j.Obert){
            float x=ample/2-250,y=alt/2-96;
            Bloc(x,y,500,192,fons); Bloc(x,y,500,4,verd);
            Text(x,y+22,500,"ER     /     2 DE 2 PROVES SUPERADES",15,verd,true,TextAnchor.MiddleCenter);
            Text(x,y+59,500,"Porta desbloquejada",32,clar,true,TextAnchor.MiddleCenter);
            Text(x,y+126,500,"R     Torna a jugar",18,gris,true,TextAnchor.MiddleCenter);
            return;
        }
        bool porta=j.Sintonitzat, rx=j.Connectat && !porta;
        bool prop=porta?j.APorta:rx?j.AlMonitor:j.AProp;
        Vector3 desti=porta?j.Porta:rx?j.Monitor:j.Centre+Vector3.up*1.04f;
        Color accent=porta?verd:or;
        Bloc(24,24,370,80,fons); Bloc(24,24,4,80,accent);
        Text(44,34,335,porta?"ER    /    SORTIDA":rx?"ER    /    PROVA  2 DE 2":"ER    /    PROVA  1 DE 2",14,accent,true);
        Text(44,59,340,porta?"Torna a la porta de l’aula":rx?"Sintonitza el receptor de la taula":"Orienta l’antena cap a la torre",19,clar,true);
        Bloc(ample/2-2,alt/2-2,4,4,clar);
        string info;
        if(prop) info=porta?"E     Desbloqueja la porta":rx?"E     Configura el filtre RX":"E     Ajusta l’antena";
        else {
            var v=j.Vista.WorldToViewportPoint(desti);
            bool visible=v.z>0 && v.x>.05f && v.x<.95f && v.y>.1f && v.y<.9f;
            if(visible) Marca(j.Vista,desti,porta?"PORTA":rx?"RECEPTOR":"ANTENA",accent);
            var local=j.Vista.transform.InverseTransformPoint(desti);
            info=visible?"WASD   Mou-te       /       Ratolí   Mira al voltant":
                local.x<0?"<     Gira a l’esquerra":"Gira a la dreta     >";
            if(j.APorta && !j.Connectat && local.z<0) info="Porta bloquejada   /   Cal superar les dues proves";
        }
        Bloc(ample/2-245,alt-72,490,44,fons);
        Text(ample/2-245,alt-64,490,info,17,prop?accent:clar,true,TextAnchor.MiddleCenter);
    }

    void Filtre(RepteER j)
    {
        float x=(ample-760)/2,y=(alt-512)/2;
        Bloc(x,y,760,512,fons); Bloc(x,y,760,4,verd);
        Text(x+40,y+21,680,"ER    /    PROVA  2 DE 2                                      RECEPTOR    •    RX",15,verd,true);
        Text(x+40,y+54,680,"Aïlla el senyal de la torre",29,clar,true);
        Text(x+40,y+101,700,"Inclou tota la banda verda (440–444 MHz) sense captar els dos pics taronja.",17,gris);
        float X(float f)=>x+60+32*(f-430);
        float top=y+151;
        Bloc(x+40,top,680,168,new Color32(4,17,25,255));
        Bloc(X(j.Esquerra),top,j.Banda*32,137,new Color32(35,81,98,255));
        for(int i=430;i<=450;i++){
            Bloc(X(i),top,1,137,ratlla);
            if(i%2==0) Text(X(i)-23,top+139,46,i.ToString(),13,gris,false,TextAnchor.MiddleCenter);
        }
        for(int i=0;i<320;i++){
            float f=430+i/16f;
            float h=4+3*Mathf.Abs(Mathf.Sin(i*2.7f));
            bool banda=f>=440 && f<=444;
            if(banda) h+=65+16*Mathf.Cos((f-442)*1.5f);
            float pic=Mathf.Min(Mathf.Abs(f-439),Mathf.Abs(f-445));
            h+=Mathf.Max(0,1-pic*2)*100;
            Bloc(X(f),top+136-h,1.8f,h,banda?verd:pic<.5f?or:gris);
        }
        Bloc(X(j.Esquerra),top,2,137,clar); Bloc(X(j.Dreta),top,2,137,clar);
        Bloc(X(j.Esquerra),top,j.Banda*32,2,clar);
        Text(x+40,y+334,340,"A / D    Centre     "+j.CentreMHz+" MHz",20,clar,true);
        Text(x+393,y+334,340,"W / S    Amplada     "+j.Banda+" MHz",20,clar,true);
        string ajuda=!j.Validat?"Les línies blanques delimiten el filtre.":j.Banda<4?"El filtre és massa estret. Augmenta l’amplada.":!j.Complet?"Desplaça el filtre fins que cobreixi tota la banda verda.":"També reps interferències. Redueix l’amplada.";
        Text(x+40,y+389,680,ajuda,17,j.Validat?or:gris);
        Bloc(x+40,y+437,680,1,ratlla);
        Text(x+40,y+458,680,"E    Comprova el filtre                  Esc    Torna a l’aula",18,verd,true);
    }

    void Eix(float x,float y,string nom,string tecles,float graus,float percent)
    {
        Text(x,y,180,nom,18,clar,true);
        Text(x+163,y-4,120,graus.ToString("0.0")+"°",23,clar,true,TextAnchor.MiddleRight);
        Text(x,y+25,270,tecles,15,gris);
        for(int j=0;j<=32;j++) Bloc(x+8.75f*j,y+58,1,j%4==0 ? 11 : 6,gris);
        Bloc(x+280*percent-2,y+54,4,18,or);
    }

    void Ajust(RepteER joc)
    {
        bool fet=joc.Connectat;
        Color senyal=joc.EnMarge ? verd : or;
        Marca(joc.Vista,joc.Balisa,"TORRE TX",senyal);
        float x=ample-326, y=(alt-454)/2;
        Bloc(x-22,y-18,324,490,fons);
        Bloc(x-22,y-18,324,4,senyal);
        Text(x,y,280,"ER   /   RECEPTOR     01",15,senyal,true);
        Text(x,y+29,286,fet ? "Antena orientada" : joc.EnMarge ? "Sincronitzant…" : "Ajust de l’antena",26,clar,true);
        Bloc(x,y+82,280,1,ratlla);
        Eix(x,y+98,"Azimut","A / D     Esquerra i dreta",joc.Azimut,joc.Azimut/360);
        Eix(x,y+188,"Elevació","W / S     Amunt i avall",joc.Elevacio,(joc.Elevacio+10)/65);
        Bloc(x,y+279,280,1,ratlla);
        Text(x,y+294,134,"Potència RX",17,gris,true);
        Text(x+130,y+290,150,joc.Potencia.ToString("0.0")+" dBm",21,senyal,true,TextAnchor.MiddleRight);
        for(int j=0;j<28;j++) Bloc(x+j*10,y+331,8,19,j+.5f<28*joc.Nivell ? senyal : ratlla);
        Text(x,y+362,282,fet ? "Ara ves al receptor de la taula" : joc.EnMarge ? "Mantén la posició" :
            joc.Nivell>.85f ? "Afina els dos angles amb Maj" : "Busca la màxima potència",17,senyal,true);
        Bloc(x,y+401,280,5,ratlla);
        if(joc.Progres>0) Bloc(x,y+401,280*joc.Progres,5,verd);
        Text(x,y+420,285,fet ? "E   Torna a l’aula" : "Maj  Ajust fi     E  Surt     R  Reinicia",
            15,joc.Fi && !fet ? or : clar,true,TextAnchor.MiddleCenter);
    }

    public void Dibuixa(RepteER joc)
    {
        if(estil==null) estil=new GUIStyle(GUIStyle.none);
        Matrix4x4 matriu=GUI.matrix;
        Color color=GUI.color;
        float escala=Mathf.Min(Screen.width/1050f,Screen.height/620f);
        if(escala<=0) return;
        ample=Screen.width/escala; alt=Screen.height/escala;
        GUI.matrix=Matrix4x4.Scale(new Vector3(escala,escala,1));
        if (joc.Filtrant) Filtre(joc); else if (joc.Ajustant) Ajust(joc); else Estat(joc);
        GUI.matrix=matriu;
        GUI.color=color;
    }
}
