Shader "Tideway/Enamel"
{
    Properties
    {
        _Body ("Body", Color) = (1,1,1,1)
        _Dots ("Pips", Color) = (0,0,0,1)
        _Hidden ("Undealt", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Off ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _Body, _Dots;
            float _Hidden;
            struct appdata { float4 pos:POSITION; float3 normal:NORMAL; float3 face:TEXCOORD0; };
            struct varyings { float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 face:TEXCOORD1; };
            varyings vert(appdata v)
            {
                varyings o;
                o.pos = UnityObjectToClipPos(v.pos);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.face = v.face;
                return o;
            }
            fixed4 frag(varyings i) : SV_Target
            {
                float3 n = normalize(i.n);
                float2 p = i.face.xy;
                float face = floor(i.face.z + 0.5);
                float d = 4;
                if (fmod(face, 2) > 0.5) d = length(p);
                if (face > 1.5) d = min(d, min(length(p-.485),length(p+.485)));
                if (face > 3.5) d = min(d, length(abs(p)-.485));
                if (face > 5.5) d = min(d, length(float2(abs(p.x)-.485,p.y)));
                float r = face < 1.5 ? .208 : .139;
                float pip = (1 - smoothstep(r-.012,r+.012,d)) * (1-_Hidden);
                float rim = 1 - smoothstep(.006,.024,abs(d-r-.017));
                float3 key = normalize(float3(-.43,.7,-.85));
                float lambert = saturate(dot(n,key));
                float lift = saturate(n.y*.5+.5);
                float3 l = float3(.49,.43,.40) + .57*lambert + .15*lift;
                float spec = pow(saturate(dot(n,normalize(key+float3(0,0,-1)))),42);
                float fresnel = pow(1-saturate(-n.z),3);
                float3 c = _Body.rgb*l;
                c += spec*.34 + fresnel*float3(.26,.29,.22);
                c += .045 * sin(3*p.x + 2*p.y) * _Body.rgb;
                c = lerp(c,_Dots.rgb*(.86+.19*saturate(d/r)) + .03*spec, pip);
                c *= 1 - .32*rim*(1-_Hidden);
                float inset = 1-smoothstep(.006,.023,abs(max(abs(p.x),abs(p.y))-.755));
                c = lerp(c,float3(.97,.77,.44),inset*_Hidden*.72);
                return fixed4(c,1);
            }
            ENDCG
        }
    }
}
