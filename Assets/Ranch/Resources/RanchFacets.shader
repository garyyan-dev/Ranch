Shader "Ranch/Facets"
{
    Properties
    {
        _Tint ("Daylight", Vector) = (1,1,1,1)
        _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float4 _Player;
                float4 _Dog;
            CBUFFER_END

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 color : COLOR;
            };

            Varyings Vert(float3 vertex : POSITION, float3 normal : NORMAL, half4 color : COLOR)
            {
                Varyings o;
                o.world = TransformObjectToWorld(vertex);
                o.pos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(normal);
                o.color = half4(SRGBToLinear(color.rgb),color.a);
                return o;
            }

            // Keep the shepherd and dog visible behind roofs and tree canopies.
            float Clearance(float3 pos, float3 actor, float height)
            {
                float dz = pos.z-actor.z;
                float2 projected = float2(pos.x-actor.x, .8*dz+.6*(pos.y-height));
                return dz < -.18 ? length(projected) : 2;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half n = saturate(dot(i.normal, sun.direction));
                half3 ambient = half3(.42,.46,.53) + .12 * i.normal.y;
                half3 light = ambient + n * sun.color * sun.shadowAttenuation;
                #if defined(_ADDITIONAL_LIGHTS)
                    uint count = GetAdditionalLightsCount();
                    for (uint j = 0; j < count; ++j)
                    {
                        Light fire = GetAdditionalLight(j, i.world);
                        half diffuse = saturate(dot(i.normal,fire.direction));
                        light += fire.color * fire.distanceAttenuation * (.25 + .75*diffuse);
                    }
                #endif
                half3 c = i.color.rgb;
                // Vertex alpha tags the river and grass surfaces.
                if (i.color.a < .25)
                {
                    float2 p = i.world.xz;
                    float phase = 1.7*sin(3*p.y + p.x) + sin(2.5*p.x + _Time.y);
                    float ripple = sin(25*p.y + 3*_Time.y + phase) + sin(11*p.x-13*p.y-_Time.y+phase);
                    c *= .86 + .1*sin(3*p.x+phase);
                    c += .042*saturate(ripple) + .43*smoothstep(1.82,2,ripple);
                    c += .12*smoothstep(1.55,2,abs(p.x-19));
                }
                else if (i.color.a < .75)
                {
                    float2 p = floor(i.world.xz*14)/14;
                    c *= 1 + .058*sin(2*p.x+sin(3*p.y))*cos(p.y*2.3) + .026*sin(dot(p,float2(281,132)))
                        + .065*sin(.7*p.x+sin(p.y))*cos(.87*p.y);
                }
                else if (i.color.a < .9)
                {
                    float d = min(Clearance(i.world,_Player.xyz,1.15),Clearance(i.world,_Dog.xyz,.68)+.18);
                    float threshold = frac(dot(floor(i.pos.xy),float2(.37,.63)));
                    clip(d-.57-.13*threshold);
                }
                return half4(c * light * _Tint.rgb,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
