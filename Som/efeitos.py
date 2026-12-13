"""Cria os efeitos sonoros do My Honey no ElevenLabs (gasta créditos) e trata cada um.

  python Som/efeitos.py gerar              todos os que ainda não existem em Som/Efeitos/brutos
  python Som/efeitos.py gerar Corrente     só este, de novo
  python Som/efeitos.py tratar             corta o silêncio, nivela e salva em Som/Efeitos
"""
import subprocess
import sys
import wave
from pathlib import Path

import numpy as np

from vozes import chamar

PASTA = Path(__file__).parent / "Efeitos"
BRUTOS = PASTA / "brutos"
R = 44100
SECO = " Close-up, dry recording in a quiet old wooden house, no music, no voices."

# Estes saíram agudos demais: corto mais cedo, para não chiarem.
AGUDO = {"Destrancar": 4500, "Disco": 2200, "CofreAbrir": 5000, "Corrente": 6000}

# nome: (descrição, segundos, pico em dB depois de tratado)
EFEITOS = {
    "Destrancar": ("A small old metal key slides into a lock and turns once, the lock clicks open.", 1.5, -6),
    "Cadeado": ("A small key turns inside an old rusty padlock and the shackle pops open with a metal click.", 1.6, -5),
    "Corrente": ("Bolt cutters snap an iron chain with one sharp metallic snap, "
                 "then the loose chain rattles and swings against a wooden door.", 2.2, -3),
    "Trinco": ("An old iron sliding bolt on a wooden door is slid open, metal scraping, ending in a clunk.", 1.3, -4),
    "CofreTravado": ("The handle of a small steel safe is forced and does not move, dull short metal clunk.", 0.9, -6),
    "CofreAbrir": ("The handle of a small steel safe turns, heavy bolts retract with a clunk, "
                   "and the thick door swings open with a low creak.", 2.2, -4),
    "Disco": ("One single soft mechanical click of a metal combination dial moving one notch.", 0.5, -10),
    "GavetaAbrir": ("A small old wooden drawer slides open, wood rubbing on wood.", 1.0, -8),
    "GavetaFechar": ("A small old wooden drawer slides closed and gently bumps shut.", 1.0, -8),
    # Uma caminhada inteira; tratar_passos() recorta as pisadas.
    "Passos": ("Foley: soft sock feet walking slowly on old wood, quiet padded thuds with a faint fabric brush, "
               "light weight, each step clearly separated.", 8, -8),
}


def gerar(nome):
    descricao, segundos, _ = EFEITOS[nome]
    audio = chamar("/sound-generation?output_format=mp3_44100_128", {
        "model_id": "eleven_text_to_sound_v3",
        "text": descricao + SECO,
        "duration_seconds": segundos,
        "prompt_influence": 0.6,  # de 0 a 1: alto segue a descrição mais de perto
    })
    BRUTOS.mkdir(parents=True, exist_ok=True)
    (BRUTOS / f"{nome}.mp3").write_bytes(audio)
    print("gerado", nome)


def ler(arquivo):
    cru = subprocess.run(["ffmpeg", "-v", "error", "-i", str(arquivo), "-ac", "1", "-ar", str(R), "-f", "s16le", "-"],
                         capture_output=True, check=True).stdout
    return np.frombuffer(cru, np.int16) / 32768


def gravar(x, arquivo, pico):
    x = x - x.mean()
    x = x / np.abs(x).max() * 10 ** (pico / 20)
    sobe, desce = int(0.003 * R), int(0.04 * R)  # entra e sai suave: cortar seco faz um estalo
    x[:sobe] *= np.linspace(0, 1, sobe)
    x[-desce:] *= np.linspace(1, 0, desce)
    with wave.open(str(arquivo), "w") as w:
        w.setparams((1, 2, R, 0, "NONE", ""))
        w.writeframes((x * 32767).astype("<i2").tobytes())


def filtrar(x, grave, agudo):
    """Tira o que está abaixo de "grave" e acima de "agudo" (em Hz), aos poucos, sem corte seco."""
    f = np.maximum(np.fft.rfftfreq(len(x), 1 / R), 1e-3)
    ganho = 1 / np.sqrt(1 + (grave / f) ** 6) / np.sqrt(1 + (f / agudo) ** 4)
    return np.fft.irfft(np.fft.rfft(x) * ganho, len(x))


def volume(x, janela=0.01):
    """Volume a cada 10 milésimos de segundo."""
    n = int(janela * R)
    return np.sqrt((x[: len(x) // n * n].reshape(-1, n) ** 2).mean(1))


def tratar(nome):
    x, pico = filtrar(ler(BRUTOS / f"{nome}.mp3"), 90, AGUDO.get(nome, 8000)), EFEITOS[nome][2]
    v = volume(x)
    soa = np.flatnonzero(v > v.max() * 0.03)
    x = x[max(0, soa[0] - 1) * R // 100: (soa[-1] + 4) * R // 100]
    gravar(x, PASTA / f"{nome}.wav", pico)
    print(f"{nome}: {len(x) / R:.2f} s")


def tratar_passos(quantos=7):
    """Recorta as pisadas da caminhada e fica com as mais limpas (as que têm silêncio em volta)."""
    x = filtrar(ler(BRUTOS / "Passos.mp3"), 90, 1800)
    v = volume(x)
    achadas, i = [], 5
    while i < len(v) - 30:
        if v[i] > v.max() * 0.1 and v[i] >= v[max(0, i - 5): i + 15].max():
            volta = max(v[max(0, i - 16): max(1, i - 7)].max(initial=0), v[i + 20: i + 28].max(initial=0))
            sujeira = volta / v[max(0, i - 6): i + 20].max()
            achadas.append((sujeira, i, x[max(0, i - 6) * R // 100: (i + 24) * R // 100]))
            i += 22
        i += 1
    achadas.sort(key=lambda a: a[0])
    for n, (_, _, pisada) in enumerate(achadas[:quantos], 1):
        pisada = amaciar(pisada)
        gravar(pisada, PASTA / f"PassoMenina{n}.wav", 20 * np.log10(np.abs(pisada).max()))
    print(f"{min(quantos, len(achadas))} pisadas")


def amaciar(x):
    """O que soa duro é o começo repentino: aqui o som sobe em 12 ms e some em 120 ms."""
    x = x.copy()
    sobe, some = int(0.012 * R), int(0.12 * R)
    x[:sobe] *= np.sin(np.linspace(0, np.pi / 2, sobe)) ** 2
    x = np.tanh(x / np.abs(x).max() * 1.2)
    x[-some:] *= np.linspace(1, 0, some) ** 1.5
    return x / np.sqrt((x ** 2).mean()) * 0.04  # todas com a mesma força


if __name__ == "__main__":
    match sys.argv[1:]:
        case ["gerar"]:
            for n in EFEITOS:
                if not (BRUTOS / f"{n}.mp3").exists():
                    gerar(n)
        case ["gerar", nome] if nome in EFEITOS:
            gerar(nome)
        case ["tratar"]:
            for n in EFEITOS:
                if not n.startswith("Passos"):
                    tratar(n)
            tratar_passos()
        case _:
            print(__doc__)
