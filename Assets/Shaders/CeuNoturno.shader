// Céu noturno simples: degradê, estrelas, lua, árvores no horizonte e um gramado com névoa.
// Um shader roda na placa de vídeo, uma vez para cada ponto da tela onde o céu aparece.
Shader "MyHoney/CeuNoturno"
{
    Properties
    {
        _CorDoAlto ("Cor do alto", Color) = (0.05, 0.07, 0.15, 1)
        _CorDoHorizonte ("Cor do horizonte", Color) = (0.14, 0.18, 0.3, 1)
        _CorDasArvores ("Cor das árvores", Color) = (0.015, 0.02, 0.035, 1)
        _Estrelas ("Força das estrelas", Range(0, 2)) = 0.7
        _QuantasEstrelas ("Quantidade de estrelas", Range(0, 0.1)) = 0.03
        _Lua ("Cor da lua", Color) = (0.85, 0.88, 0.95, 1)
        _TamanhoDaLua ("Tamanho da lua (graus)", Range(0.3, 4)) = 1.5
        _AlturaDasArvores ("Altura das árvores", Range(0, 0.3)) = 0.1
        _CorDoChao ("Cor do gramado", Color) = (0.1, 0.13, 0.15, 1)
        _CorDaNevoa ("Cor da névoa", Color) = (0.17, 0.21, 0.3, 1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CorDoAlto, _CorDoHorizonte, _CorDasArvores, _Lua, _CorDoChao, _CorDaNevoa;
                float _Estrelas, _QuantasEstrelas, _TamanhoDaLua, _AlturaDasArvores;
            CBUFFER_END

            struct Entrada { float4 pos : POSITION; };
            struct Saida { float4 pos : SV_POSITION; float3 direcao : TEXCOORD0; };

            Saida Vert(Entrada e)
            {
                Saida s;
                s.pos = TransformObjectToHClip(e.pos.xyz);
                s.direcao = e.pos.xyz; // para onde este ponto do céu fica, visto da câmera
                return s;
            }

            // Números "sorteados", mas sempre iguais para a mesma posição: as estrelas não mudam de lugar.
            float3 Sorteio(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            float Ruido(float3 p)
            {
                float3 c = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                float a = lerp(lerp(Sorteio(c).x, Sorteio(c + float3(1,0,0)).x, f.x),
                               lerp(Sorteio(c + float3(0,1,0)).x, Sorteio(c + float3(1,1,0)).x, f.x), f.y);
                float b = lerp(lerp(Sorteio(c + float3(0,0,1)).x, Sorteio(c + float3(1,0,1)).x, f.x),
                               lerp(Sorteio(c + float3(0,1,1)).x, Sorteio(c + 1).x, f.x), f.y);
                return lerp(a, b, f.z);
            }

            half4 Frag(Saida s) : SV_Target
            {
                float3 d = normalize(s.direcao);
                half3 cor = lerp(_CorDoHorizonte.rgb, _CorDoAlto.rgb, pow(saturate(d.y), 0.5));

                // Estrelas: divide o céu em cubinhos e põe um ponto em alguns deles.
                float3 g = d * 90;
                float3 sorte = Sorteio(floor(g) + 100);
                float longe = length(frac(g) - 0.5 - (sorte - 0.5) * 0.6);
                float temEstrela = step(1 - _QuantasEstrelas, sorte.x);
                cor += temEstrela * smoothstep(0.13, 0.02, longe) * _Estrelas * (0.3 + 0.7 * sorte.y) * saturate(d.y * 4);

                // A lua fica de onde vem a luz principal da cena: girar a luz "Lua" move as duas.
                float3 paraALua = normalize(_MainLightPosition.xyz);
                float raio = radians(_TamanhoDaLua);
                float angulo = acos(clamp(dot(d, paraALua), -1, 1));
                float disco = smoothstep(raio, raio * 0.94, angulo);
                float manchas = lerp(0.72, 1, Ruido((d - paraALua) / raio * 1.6 + 7));
                cor += _Lua.rgb * 0.1 * exp(-angulo / (raio * 2.5)); // a claridade em volta
                cor = lerp(cor, _Lua.rgb * manchas, disco);

                // Árvores: tudo abaixo de uma linha irregular fica quase preto.
                float3 volta = float3(normalize(d.xz + 1e-5), 0);
                float copa = _AlturaDasArvores * (0.45 + 0.4 * Ruido(volta * 7) + 0.15 * Ruido(volta * 45) + 0.06 * Ruido(volta * 160));
                cor = lerp(_CorDasArvores.rgb, cor, smoothstep(copa - 0.002, copa + 0.002, d.y));

                // Gramado: olhando para baixo, acha o ponto do chão que está nessa direção.
                if (d.y < 0)
                {
                    float metros = 4.5 / max(-d.y, 0.001); // os olhos dela ficam uns 4,5 m acima do chão
                    float2 chao = d.xz * metros;
                    float mato = 0.6 * Ruido(float3(chao * 0.7, 3)) + 0.4 * Ruido(float3(chao * 5, 9));
                    half3 grama = _CorDoChao.rgb * (0.35 + 1.1 * lerp(mato, 0.5, saturate(metros / 40)));
                    float nevoa = saturate(metros / 45) * (0.65 + 0.35 * Ruido(float3(chao * 0.08, 5)));
                    grama = lerp(grama, _CorDaNevoa.rgb, nevoa);
                    cor = lerp(cor, grama, smoothstep(0.0, 0.07, -d.y)); // a névoa some no pé das árvores
                }

                // Um chiado mínimo, para o degradê escuro não formar faixas.
                cor += (frac(52.9829 * frac(dot(s.pos.xy, float2(0.06711, 0.00584)))) - 0.5) / 2550;
                return half4(max(cor, 0), 1);
            }
            ENDHLSL
        }
    }
}
