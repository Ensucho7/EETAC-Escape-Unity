Shader "EETAC/Capvespre"
{
    Properties
    {
        _BaseMap ("Aula", 2D) = "white" {}
        _Garraf ("Horitzó", 2D) = "white" {}
        _Ombres ("Profunditat des de les finestres", 2D) = "white" {}
        _Cartells ("Cartells", 2D) = "white" {}
        _Hora ("Posta de sol", Range(0, 1)) = 0
        _Secret ("Planetari", Range(0, 1)) = 0
        _Sortida ("Sortida", Range(0, 1)) = 0
        _Planol ("Plànol", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Garraf); SAMPLER(sampler_Garraf);
            TEXTURE2D(_Ombres); SAMPLER(sampler_Ombres);
            TEXTURE2D(_Cartells); SAMPLER(sampler_Cartells);
            CBUFFER_START(UnityPerMaterial)
                float _Hora, _Secret, _Sortida, _Planol;
            CBUFFER_END

            struct Attributes { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct Interpoladors
            {
                float4 clipPos : SV_POSITION;
                float3 pos : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            Interpoladors Vert(Attributes v)
            {
                Interpoladors o;
                o.pos = TransformObjectToWorld(v.vertex.xyz);
                o.clipPos = TransformWorldToHClip(o.pos);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                return o;
            }

            float Estels(float2 uv)
            {
                float2 cell = floor(uv);
                float3 p = frac(cell.xyx * float3(.1031,.1030,.0973));
                p += dot(p,p.yzx+33.33);
                float3 h = frac((p.xxy+p.yxx)*p.zyx);
                float2 d = frac(uv)-.1-.8*h.xy;
                float r = dot(d,d);
                return step(.78,h.z) * (.8+.35*sin(_Time.y*2+h.y*72)) *
                    (1.5*saturate(1-r*420) + .10*saturate(1-r*19));
            }

            half3 Planetari(float3 dir)
            {
                float2 uv = dir.xz / (dir.y+.55);
                uv.x += .006*_Time.y;
                float x = uv.x*5 + .31*_Time.y;
                float y = uv.y + .28*sin(x*.72) + .095*cos(x*2.7+.3*_Time.y) + .04*sin(x*5);
                float cinta = exp2(-abs(y)*6)*smoothstep(-.05,.08,y) * (.72+.19*cos(x*13)+.09*sin(x*41));
                half3 cel = lerp(half3(.028,.013,.105),half3(.006,.060,.155),dir.y);
                cel += lerp(half3(.29,.11,.95),half3(.035,.95,.8),.5+.5*cos(x)) * cinta;
                cel += half3(.6,.9,1)*Estels(uv*36) + .36*Estels(uv*79);
                return cel;
            }

            half3 Paisatge(float3 dir, float nit)
            {
                float2 uv = float2(atan2(dir.z,-dir.x),2*asin(dir.y))/PI+.5;
                half3 vista = SAMPLE_TEXTURE2D(_Garraf,sampler_Garraf,uv).rgb;
                float2 s = float2(.652,.552-.12*_Hora);
                float r = length((uv-s)*float2(2,1));
                half3 cel = vista * half3(.065,.14,.48) + half3(.003,.012,.06);
                cel += smoothstep(.49,.57,uv.y)*Estels(uv*float2(101,50));
                cel += step(uv.y,.5)*smoothstep(.58,.85,vista.r)*half3(1,.51,.19);
                float lluna = length((uv-float2(.394,.567))*float2(2,1));
                cel += half3(.65,.94,1)*(.13*exp2(-lluna*19)+1-smoothstep(.026,.028,lluna));
                float horitzo = smoothstep(.51,.524,uv.y)*smoothstep(.2,.52,vista.r);
                vista += half3(1,.32,.045)*(.71*exp2(-r*9)+.85*exp2(-r*23));
                vista += half3(1,.99,.75)*(1-smoothstep(.024,.025,r))*horitzo;
                float3 color = lerp(vista,cel,nit);
                // Un vol creua el campus de tant en tant.
                float2 avio = uv - float2(frac(.026*_Time.y+.23),.563);
                avio.y -= .044*(uv.x-.5);
                float2 a = avio*float2(200,100);
                float fusellatge = length(float2(a.x*.09,a.y));
                float ales = abs(a.x+.54*abs(a.y)) + .19*abs(a.y);
                float cua = abs(a.x+.82+.31*abs(a.y)) + .22*abs(a.y);
                float silueta = min(fusellatge,min(ales*.52,cua*.91));
                color = lerp(color,half3(.021,.013,.046),1-smoothstep(.079,.111,silueta));
                color += half3(1,.24,.14)*saturate(1-length(a+float2(.75,0))*5)*step(.73,frac(_Time.y));
                color += .21*exp2(-abs(avio.y)*1040)*smoothstep(-.095,-.012,avio.x)*step(avio.x,-.005);
                return color;
            }
            // El mapa guarda la distància fins al primer obstacle, vista des del sol.
            float Ombra(float2 uv, float x)
            {
                float d = SAMPLE_TEXTURE2D_LOD(_Ombres,sampler_Ombres,uv,0).r;
                return smoothstep(-.003, .005, d - x);
            }

            float Sol(float3 p)
            {
                float2 finestra = p.zy + (p.x+4.88)*float2(.52,.213);
                float2 uv = (finestra + float2(4.05,-.9))/float2(8.1,2.2);
                float2 marc = abs(float2(frac(finestra.x/1.61+.5)-.5,finestra.y-1.99));
                float llum = 1-smoothstep(.435,.477,marc.x);
                llum *= 1-smoothstep(1,1.08,marc.y);
                llum *= smoothstep(.008,.064,abs(finestra.y-2.62));
                llum *= 1-smoothstep(3.9,3.98,abs(finestra.x));
                float x = (p.x+4.88)*24/255;
                float2 t = float2(.001,.002);
                return llum * .25*(Ombra(uv+t,x) + Ombra(uv-t,x) +
                       Ombra(uv+float2(-t.x,t.y),x) + Ombra(uv+float2(t.x,-t.y),x));
            }

            half4 Frag(Interpoladors i) : SV_Target
            {
                float3 p = i.pos;
                float3 n = i.normal;
                float3 dir = normalize(p-_WorldSpaceCameraPos);
                float nit = lerp(.22*_Secret,1,smoothstep(.07,1,_Hora));
                half3 base = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                if (abs(p.x+4.881)<.0008 && n.x>.99) return half4(Paisatge(dir,nit),1);
                if (p.y>3.255 && _Secret>0) return half4(lerp(base*half3(.16,.15,.28),Planetari(dir),_Secret),1);

                if (p.x>4.999 && p.x<5.001 && n.x<-.99)
                {
                    float idx = clamp(round(-p.z/2.7),-1,1);
                    float2 d = float2(-p.z-idx*2.7,p.y-2.02)/float2(1.02,1.53);
                    float bord = max(abs(d.x),abs(d.y));
                    base *= lerp(.28,1,smoothstep(.5,.546,bord));
                    if (bord<.5) base = SAMPLE_TEXTURE2D_LOD(_Cartells,sampler_Cartells,
                        float2((idx+1.5+d.x)/3,.5+d.y),0).rgb;
                }

                float llum = Sol(p)*saturate(dot(n,float3(-1,.213,.52))*1.65);
                float finestra = saturate(.5-p.x*.1);
                half3 ambient = lerp(half3(.19,.168,.325),half3(.48,.33,.365),finestra);
                ambient = lerp(ambient,half3(.087,.16,.34)+finestra*half3(.072,.048,.155),nit);
                half3 col = base * ambient;
                col += base * llum * lerp(half3(2.75,1.18,.345),half3(.085,.245,.44),nit) * (1-.51*abs(n.z));
                col += half3(.005,.004,.015);
                // Reflex de la posta als taulells i al terra
                float mirall = saturate(dot(reflect(dir,n),normalize(float3(-1,.213,.52))));
                col += llum * pow(mirall,18) * lerp(half3(.71,.31,.09),half3(.05,.13,.28),nit);
                float blau = saturate(1-abs(p.z-4.9)*.35);
                col += base * blau * half3(.11,.35,.47) * nit;
                col += _Secret * base * (p.y*.07) * lerp(half3(.4,.02,.83),half3(.02,.85,.77),
                         .5 + .5*sin(2*p.x+p.z+_Time.y));
                if (abs(p.y-3.2975)<.001 && n.y<-.9 && p.x<4.2)
                    col = lerp(half3(1,.79,.52),half3(.35,.68,1),nit);
                // Pissarra, pantalla de projecció i ordinador
                if ((p.z>4.84 && p.z<4.86 && p.x<2.94 && n.z<-.9) || (p.z>4.36 && p.z<4.38 && n.z<-.9)
                    || (p.z>3.36 && p.z<3.86 && p.y>1.0 && p.y<1.6 && p.x>2.1 && p.x<3.1))
                    col += base * half3(.25,.44,.47);
                // Balises de la porta i del fragment
                float3 dist = p-float3(4.08,1.43,5.46);
                col += _Sortida*half3(.045,.65,.59)*exp2(-2*dot(dist,dist));
                if (p.z>5.26 && p.z<5.67 && dot(dist,dist)<.29)
                    col += half3(.2,.94,.85)*(.9+.16*sin(_Time.y*4));
                // Dispersió de llum a prop de les finestres
                float halo = saturate(dot(dir,normalize(float3(-1,.18,.52))));
                col += lerp(half3(.42,.117,.02),half3(.016,.054,.144),nit)*pow(halo,19)
                       *finestra*saturate(distance(p,_WorldSpaceCameraPos)*.26);
                if (_Planol>0)
                {
                    float3 graella = abs(frac(p*4+.5)-.5)/max(fwidth(p*4),.0001);
                    graella += abs(n)*8;
                    float ratlla = 1-saturate(min(min(graella.x,graella.y),graella.z));
                    float contorn = saturate(length(fwidth(n))*2);
                    float escombrat = frac(.3*p.y-.27*_Time.y);
                    half3 tinta = half3(.003,.035,.15) + half3(.01,.21,.37)*(ratlla+.5*base.r);
                    tinta += half3(.1,.75,1)*(contorn+.4*pow(escombrat,14));
                    col = lerp(col,tinta,_Planol);
                }
                float2 uv = i.clipPos.xy/_ScaledScreenParams.xy-.5;
                col *= 1-.61*dot(uv,uv);
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
