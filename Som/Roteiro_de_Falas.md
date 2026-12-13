# My Honey: roteiro de falas

As palavras entre colchetes são instruções para a IA de voz (ElevenLabs v3/v4), não são faladas.
Origem: **design** = já estava no documento ou no jogo; **nova** = proposta, falta aprovar.

## As vozes

Homem: voz A2 do ElevenLabs, 1 semitom mais grave, sem sussurro (aprovada em 2026-12-13). Áudios em `Som/Homem`.
Mãe: voz A2, no tom original. Áudios em `Som/Mae`.
As duas com estabilidade 0,2, para não soarem robóticas.

| Personagem | Como é |
| --- | --- |
| O Homem | 45 a 55 anos, voz grave e rouca de quem bebe. Fala devagar e baixo. A doçura é falsa: assusta por ser calma, não por gritar. |
| A mãe | 30 a 35 anos, voz quente e cansada. Só grita uma vez. |
| A menina | Não fala. Só respiração, susto e choro contido. |

## O Homem, durante o jogo

| Arquivo | Quando toca | Fala | Origem |
| --- | --- | --- | --- |
| Honey1 | Patrulhando | [calm, low voice] My honey... | design |
| Honey2 | Patrulhando, chamando | [calling out softly] My honey? | design |
| Honey3 | Patrulhando, quase cantando | [slow, sing-song, slurred] My... honey... | design |
| Patrulha2 | Patrulhando | [drunk, low voice] Tá tarde... pra criança ficar de pé. | nova |
| Barulho1 | Ouviu um barulho | [suspicious, low voice] Quem tá aí? | nova |
| Barulho2 | Ouviu um barulho | [low voice, chuckles] Eu ouvi você, my honey. | nova |
| Viu1 | Começa a perseguir | [angry, hoarse] Volta aqui! | nova |
| Viu2 | Começa a perseguir | [angry, hoarse] Aí está você! | nova |
| Procura1 | Perdeu a menina de vista | [low voice, losing patience] Cadê você, my honey? | nova |
| Urso1 | Encarando o ursinho | [confused, low voice] Esse ursinho... | nova |

## O Homem, nas capturas

| Arquivo | Quando toca | Fala | Origem |
| --- | --- | --- | --- |
| Aviso | 1ª captura | [low voice, barely holding back anger] Se eu ver você perambulando por aí de novo, já era. Entendeu, mocinha? | design |
| Fim | 2ª captura | [low voice, tired] Já era, mocinha. | design |

O aviso gravado dura 5,3 s. Em `SegundaChance`, `segundosDaFala` precisa subir de 4,5 para 5,5, senão a tela escurece antes do fim.

## Abertura (briga na cozinha)

| Arquivo | Tempo | Quem | Fala | Origem |
| --- | --- | --- | --- | --- |
| Briga1 | 0 a 6 s, abafada | Mãe | [upset, voice trembling] Você... você bebeu de novo. | nova |
| Briga2 | 0 a 6 s, abafada | Homem | [angry, drunk] Fala baixo! | nova |
| Briga3 | 17 a 24 s | Mãe | [crying, voice breaking] A gente vai embora. Eu e ela. | nova |
| Briga4 | 17 a 24 s | Homem | [cold, low voice] Ninguém sai dessa casa. | nova |
| Foge | 27 a 29 s | Mãe | [shouting, desperate] Foge, filha! | design |
| Achei | 39 a 41 s | Homem | [calm, low voice] Achei você, my honey. | design |

## A menina (sem palavras)

Respiração calma, respiração ofegante, susto curto, suspiro ao soltar o ar e o despertar assustado.
