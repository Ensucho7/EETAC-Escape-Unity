using UnityEngine;

// Efectes mono generats una sola vegada, sense fitxers externs.
sealed class SoAntenaER
{
    const int Hz = 44100;
    const float Tau = Mathf.PI * 2;
    readonly AudioSource motor, radio, avis;
    readonly AudioClip pip, final, encert, error;
    float espera;

    static AudioClip Clip(string nom, float durada, System.Func<float,float> mostra)
    {
        var dades = new float[Mathf.RoundToInt(Hz * durada)];
        for(int i=0;i<dades.Length;i++) dades[i]=mostra(i/(float)Hz);
        var clip=AudioClip.Create(nom,dades.Length,1,Hz,false);
        clip.SetData(dades,0);
        return clip;
    }

    static float Toc(float t, float freq, float durada)
    {
        if(t<=0 || t>=durada) return 0;
        float fase=Tau*freq*t;
        float env=Mathf.Min(1,t/.006f,(durada-t)/.035f);
        return env*Mathf.Exp(-3*t/durada)*(Mathf.Sin(fase)+.13f*Mathf.Sin(2*fase));
    }

    public SoAntenaER(Camera vista)
    {
        if(!Object.FindAnyObjectByType<AudioListener>()) vista.gameObject.AddComponent<AudioListener>();
        AudioSource Font(AudioClip clip)
        {
            var a=vista.gameObject.AddComponent<AudioSource>();
            a.playOnAwake=false;
            a.spatialBlend=0;
            a.loop=clip!=null;
            a.clip=clip;
            a.volume=0;
            return a;
        }
        var aleatori=new System.Random(271);
        float anterior=0;
        radio=Font(Clip("ER · Interferència",2,t=>{
            float soroll=(float)aleatori.NextDouble()*2-1;
            float resultat=soroll-anterior;
            anterior=soroll;
            return resultat*.44f*(.74f+.22f*Mathf.Sin(Tau*7*t));
        }));
        motor=Font(Clip("ER · Gir",1,t=>{
            float fase=Tau*217*t+4*Mathf.Sin(Tau*3*t)+.32f*Mathf.Sin(Tau*19*t);
            float pressio=.55f+.29f*Mathf.Sin(Tau*5*t)+.14f*Mathf.Sin(Tau*13*t);
            return pressio*(.62f*Mathf.Sin(fase)+.21f*Mathf.Sin(2*fase)+.12f*Mathf.Sin(3*fase));
        }));
        avis=Font(null);
        pip=Clip("ER · Balisa",.09f,t=>Toc(t,880,.09f));
        encert=Clip("ER · Validació",.42f,t=>.5f*Toc(t,740,.2f)+.55f*Toc(t-.12f,1110,.3f));
        error=Clip("ER · Revisa",.24f,t=>.46f*Toc(t,252,.24f));
        final=Clip("ER · Connexió i victòria",1.24f,t=>
            .58f*Toc(t,740,.18f)+.55f*Toc(t-.115f,1110,.24f)+
            .43f*Toc(t-.43f,659,.28f)+.45f*Toc(t-.57f,988,.32f)+.52f*Toc(t-.71f,1318,.53f));
    }

    static void Bucle(AudioSource font,float nivell,float dt)
    {
        font.volume=Mathf.MoveTowards(font.volume,nivell,dt*1.1f);
        if(font.volume>0 && !font.isPlaying) font.Play();
        if(font.volume==0 && font.isPlaying) font.Stop();
    }

    public void Actualitza(float nivell,bool gira,bool fi,float dt,float volum)
    {
        motor.pitch=fi ? .76f : 1f;
        Bucle(motor,gira ? volum*(fi?.10f:.16f) : 0,dt);
        Bucle(radio,volum*.065f*Mathf.Pow(1-nivell,2),dt);
        avis.volume=volum;
        espera-=dt;
        if(nivell>.22f && espera<=0 && volum>0)
        {
            avis.PlayOneShot(pip,.12f);
            espera=Mathf.Lerp(1.05f,.19f,Mathf.InverseLerp(.22f,1,nivell));
        }
    }

    public void Atura(bool tot=true)
    {
        motor.Stop(); radio.Stop();
        motor.volume=radio.volume=espera=0;
        if(tot) avis.Stop();
    }

    public void Confirma(float volum) { Atura(); avis.volume=volum; avis.PlayOneShot(encert,.42f); }
    public void Error(float volum) { avis.volume=volum; avis.PlayOneShot(error,.32f); }

    public void Connecta(float volum)
    {
        Atura();
        avis.volume=volum;
        if(volum>0) avis.PlayOneShot(final,.44f);
    }

    public void Destrueix()
    {
        if(motor) { Object.Destroy(motor.clip); Object.Destroy(motor); }
        if(radio) { Object.Destroy(radio.clip); Object.Destroy(radio); }
        if(avis) Object.Destroy(avis);
        Object.Destroy(encert); Object.Destroy(error); Object.Destroy(pip); Object.Destroy(final);
    }
}
