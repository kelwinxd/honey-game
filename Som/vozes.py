"""Cria as vozes do My Honey no ElevenLabs. Roda fora do jogo: o Unity só recebe os áudios prontos.

  python Som/vozes.py creditos        quanto resta no mês (não gasta nada)
  python Som/vozes.py opcoes homem    gera opções de voz para escolher de ouvido (gasta créditos)
  python Som/vozes.py salvar homem_A2.mp3     guarda a opção escolhida na conta
  python Som/vozes.py falar homem Honey1 "[whispers] My honey..."   gera uma fala em Som/Falas (gasta créditos)
  python Som/vozes.py grave entrada.mp3 1.5 saida.wav   baixa o tom em semitons, sem mudar a velocidade
"""
import base64
import json
import subprocess
import sys
import urllib.error
import urllib.request
from pathlib import Path

PASTA = Path(__file__).parent
API = "https://api.elevenlabs.io/v1"
# De 0 a 1. Alto: voz firme, sempre igual, e meio robótica. Baixo: oscila, respira e muda a cada tomada.
ESTABILIDADE = 0.2
ESCOLHIDAS = PASTA / "vozes_escolhidas.json"  # personagem -> código da voz na conta

# A descrição é em inglês porque o modelo de criação de voz a entende melhor. As falas são em português.
PERSONAGENS = {
    "homem": {
        "descricao": "A Brazilian man in his early fifties, native Brazilian Portuguese speaker. Deep, low, "
                     "gravelly voice, hoarse from years of drinking and smoking. Speaks slowly and quietly, "
                     "close to the microphone, calm and cold. Perfect audio quality.",
        # Texto neutro: o filtro do ElevenLabs recusou as falas de ameaça, e para escolher a voz ele basta.
        "texto": "[quietly] A chuva parou faz tempo. [sighs] Essa casa é velha, a madeira estala a noite inteira. "
                 "[whispers] Apaga a luz da cozinha e fecha a porta. Amanhã eu conserto o relógio da sala.",
    },
    "mae": {
        "descricao": "A Brazilian woman in her early thirties, native Brazilian Portuguese speaker. Warm, "
                     "gentle, tired voice, slightly breathy. Natural and intimate, never theatrical. "
                     "Perfect audio quality.",
        "texto": "[warmly] Boa noite, meu amor. Deixei o seu copo de leite na mesa. [sighs] Hoje o dia foi comprido... "
                 "[worried] Você ouviu esse barulho lá fora? [shouting] Filha! Vem pra dentro, depressa!",
    },
}


def chave():
    """Lê a chave do arquivo .env, que o git ignora. Ela nunca aparece na tela."""
    for linha in (PASTA.parent / ".env").read_text(encoding="utf-8").splitlines():
        nome, _, valor = linha.partition("=")
        if nome.strip() == "ELEVENLABS_API_KEY":
            return valor.strip().strip("\"'")
    sys.exit("Não achei ELEVENLABS_API_KEY no arquivo .env")


def chamar(caminho, corpo=None):
    """Sem corpo, só consulta (GET). Com corpo, pede para criar algo (POST)."""
    dados = json.dumps(corpo).encode() if corpo else None
    pedido = urllib.request.Request(
        API + caminho, dados, {"xi-api-key": chave(), "Content-Type": "application/json"})
    try:
        with urllib.request.urlopen(pedido, timeout=180) as resposta:
            conteudo = resposta.read()
            return json.loads(conteudo) if "json" in resposta.headers["Content-Type"] else conteudo
    except urllib.error.HTTPError as erro:
        sys.exit(f"O ElevenLabs recusou ({erro.code}): {erro.read().decode(errors='replace')[:500]}")


def creditos():
    conta = chamar("/user/subscription")
    usados, limite = conta["character_count"], conta["character_limit"]
    print(f"Plano {conta['tier']}: {usados} usados de {limite}, restam {limite - usados}")


def opcoes(nome):
    personagem = PERSONAGENS[nome]
    resultado = chamar("/text-to-voice/design?output_format=mp3_44100_128", {
        "model_id": "eleven_ttv_v3",
        "voice_description": personagem["descricao"],
        "text": personagem["texto"],
    })
    destino = PASTA / "Opcoes"
    destino.mkdir(exist_ok=True)
    # Cada rodada ganha uma letra, para uma nova não apagar as opções anteriores.
    rodada = next(l for l in "ABCDEFGHIJKLMNOPQRSTUVWXYZ" if not (destino / f"{nome}_{l}.json").exists())
    codigos = {}
    for i, previa in enumerate(resultado["previews"], 1):
        arquivo = destino / f"{nome}_{rodada}{i}.mp3"
        arquivo.write_bytes(base64.b64decode(previa["audio_base_64"]))
        codigos[arquivo.name] = previa["generated_voice_id"]  # preciso dele para salvar a voz escolhida
        print(f"{arquivo.name}: {previa['duration_secs']:.1f} s")
    (destino / f"{nome}_{rodada}.json").write_text(json.dumps(codigos, indent=2), encoding="utf-8")


def escolhidas():
    return json.loads(ESCOLHIDAS.read_text(encoding="utf-8")) if ESCOLHIDAS.exists() else {}


def salvar(arquivo):
    nome, rodada = arquivo.split("_")[0], arquivo.split("_")[1][0]
    codigos = json.loads((PASTA / "Opcoes" / f"{nome}_{rodada}.json").read_text(encoding="utf-8"))
    voz = chamar("/text-to-voice", {
        "voice_name": f"My Honey - {nome}",
        "voice_description": PERSONAGENS[nome]["descricao"],
        "generated_voice_id": codigos[arquivo],
    })
    ESCOLHIDAS.write_text(json.dumps(escolhidas() | {nome: voz["voice_id"]}, indent=2), encoding="utf-8")
    print(f"Voz salva: {nome}")


def falar(nome, arquivo, texto):
    audio = chamar(f"/text-to-speech/{escolhidas()[nome]}?output_format=mp3_44100_128", {
        "model_id": "eleven_v4",
        "text": texto,
        "language_code": "pt",
        "voice_settings": {"stability": ESTABILIDADE, "similarity_boost": 0.75},
    })
    destino = PASTA / "Falas"
    destino.mkdir(exist_ok=True)
    (destino / f"{arquivo}.mp3").write_bytes(audio)
    print(f"{arquivo}.mp3 pronto")


def grave(entrada, semitons, saida):
    # 12 semitons são uma oitava, que é metade da frequência. Daí a conta 2 ** (-semitons / 12).
    tom = 2 ** (-float(semitons) / 12)
    tratar(entrada, f"rubberband=pitch={tom}", saida)
    # Nivela pelo ponto mais alto (-3 dB): todas as falas chegam ao Unity com o mesmo teto de volume.
    medida = subprocess.run(["ffmpeg", "-hide_banner", "-i", saida, "-af", "volumedetect", "-f", "null", "-"],
                            capture_output=True, text=True).stderr
    pico = float(medida.split("max_volume:")[1].split("dB")[0])
    tratar(entrada, f"rubberband=pitch={tom},volume={-3 - pico}dB", saida)


def tratar(entrada, filtros, saida):
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", entrada, "-af", filtros,
                    "-ac", "1", "-ar", "44100", "-c:a", "pcm_s16le", saida], check=True)


if __name__ == "__main__":
    match sys.argv[1:]:
        case ["creditos"]:
            creditos()
        case ["opcoes", nome] if nome in PERSONAGENS:
            opcoes(nome)
        case ["salvar", arquivo]:
            salvar(arquivo)
        case ["falar", nome, arquivo, texto] if nome in PERSONAGENS:
            falar(nome, arquivo, texto)
        case ["grave", entrada, semitons, saida]:
            grave(entrada, semitons, saida)
        case _:
            print(__doc__)
