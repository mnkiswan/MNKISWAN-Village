Shader "Village/LanternSteel"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(float3 pos : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(pos);
                o.uv = uv;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float x = abs(i.uv.x);
                float glint = pow(saturate(1-abs(frac(i.uv.y*.7-_Time.y*.65)-.5)*6),3);
                float3 metal = i.uv.x < 0 ? float3(.08,.32,.44) : float3(.15,.65,.72);
                float rune = abs(frac(i.uv.y*6)-.5)*.8+x;
                float light = max(1-smoothstep(.08,.16,x),1-smoothstep(.025,.085,abs(rune-.42)));
                return half4(lerp(metal,float3(.66,1,.97),max(light,step(.78,x)))+glint*.36,1);
            }
            ENDHLSL
        }
    }
}
