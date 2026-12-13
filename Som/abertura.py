"""Trilha da abertura com as vozes. Base: o script do rascunho, feito pelo Modelador.

  python Som/abertura.py saida.wav

FALAS diz quem fala, quando e como. O resto (passos, louça, coração) é o som do rascunho.
"""
import subprocess, sys, wave
from pathlib import Path
import numpy as np

SOM = Path(__file__).parent
# (segundo em que começa, arquivo, volume, lado: -1 esquerda a 1 direita, atrás da porta?)
FALAS = [
    (0.3,  "Mae/Briga1",   1.20, 0.0,  True),   # Você... você bebeu de novo.
    (4.5,  "Homem/Briga2", 0.80, 0.0,  True),   # Fala baixo!
    (16.8, "Mae/Briga3",   1.30, -0.2, False),  # A gente vai embora. Eu e ela.
    (21.7, "Homem/Briga4", 0.90, 0.1,  False),  # Ninguém sai dessa casa.
    (27.0, "Mae/Foge",     1.00, -0.1, False),  # Foge, filha!
    (37.0, "Homem/Achei",  1.30, 0.0,  False),  # Achei você, my honey.
]
R=44100; A=str(SOM.parent/"Assets/Audio")+"/"; DUR=47.5; N=int(DUR*R); rs=np.random.RandomState(3); MIX=np.zeros((N+R*4,2)); 
def le(f): return np.frombuffer(subprocess.run(["ffmpeg","-v","error","-i",A+f,"-ac","1","-ar",str(R),"-f","f32le","-"],capture_output=True,check=True).stdout,np.float32).astype(float)
def filt(x,lo=0,hi=1e9,o=2): X=np.fft.rfft(x); f=np.fft.rfftfreq(len(x),1/R); X*=1/(1+(f/hi)**(2*o)); X*=(1-1/(1+(f/max(lo,1e-6))**(2*o))) if lo else 1; return np.fft.irfft(X,len(x))
def vel(x,k): return np.interp(np.arange(0,len(x)-1,k),np.arange(len(x)),x)
def ec(x,t60=.5,m=.25): n=int(t60*R); h=rs.normal(size=n)*np.exp(-6.9*np.arange(n)/n); h/=np.sqrt((h**2).sum()); L=len(x)+n; return np.pad(x,(0,n))+m*np.fft.irfft(np.fft.rfft(x,L)*np.fft.rfft(h,L),L)
def poe(x,t,v=1,pan=0): i=int(t*R); x=x[:len(MIX)-i]; MIX[i:i+len(x),0]+=x*v*min(1,1-pan); MIX[i:i+len(x),1]+=x*v*min(1,1+pan)
no=lambda x:x/np.abs(x).max()
def louca(s,dur=1.2):
    r=np.random.RandomState(s); t=np.arange(int(dur*R))/R; x=filt(r.normal(size=len(t)),900,9000)*np.exp(-t*38)*3
    for k in range(34): d=abs(r.normal(0,.16)) if k>7 else 0; f=r.uniform(1700,8800); a=r.uniform(.2,1)*np.exp(-d*3); e=np.where(t>d,np.exp(-(t-d)*r.uniform(16,55)),0); x+=a*np.sin(6.283*f*(t-d))*e
    return no(x)
def baque(f=70,dur=.5): t=np.arange(int(dur*R))/R; return no(np.sin(6.283*f*t*(1-.3*t))*np.exp(-t*13)+filt(rs.normal(size=len(t)),0,600)*np.exp(-t*30)*2)
ab=lambda x:filt(x,0,420,2)           # atras da porta
P=[no(le(f"Homem/Passo{i}.wav")) for i in range(1,7)]; RE=[no(le(f"Homem/Resmungo{i}.wav")) for i in range(1,5)]; BR=[no(le(f"Homem/Bravo{i}.wav")) for i in(1,2)]
# briga abafada ate a porta abrir (16.5), clara depois
for t,x in((8.2,RE[1]),(10.6,BR[0]),(13.6,RE[2])): # longe demais para entender: continuam resmungos
    poe(ec(no(ab(x)),.6,.5),t,.42)
for t,s in((3.6,1),(13.15,2)): poe(ec(no(ab(louca(s))+.35*filt(louca(s),0,2500)),.6,.4),t,.5); poe(no(ab(baque())),t,.5)
poe(ec(louca(5),.5,.3),20.62,.6,-.2)
# casa: ar grave
t=np.arange(len(MIX))/R; dr=no(filt(rs.normal(size=len(t)),25,110))*.10*(.7+.3*np.sin(t*.5)); g=np.interp(t,[0,2,24,24.4,28,36,39.1,39.3,41,43,47.5],[0,.6,1,1.5,1.5,2.4,3,0,0,.5,.5]); MIX+=(dr*g)[:,None]
# passos dela: leves
def pe(t,v=.13): poe(filt(vel(P[rs.randint(6)],1.35),150,5000),t,v,rs.uniform(-.1,.1))
for x in np.arange(6.3,12.7,.58): pe(x,.12)
for x in(14.2,14.75,17.0): pe(x,.10)
for x in np.arange(29.5,32.3,.235): pe(x,.26)
CR=no(le("Portas/creak1.ogg")); poe(le("Portas/doorOpen_1.ogg"),15.7,.6); poe(ec(vel(CR,.75),.5,.3),16.0,.5)
for q in(32.55,33.95):
    for d in(.42,.62,.88): poe(no(le("Portas/metalLatch.ogg")),q+d-.02,.55); poe(baque(110,.25),q+d,.35)
# homem: cadeira, porta escancarada e corrida
poe(ec(baque(95,.5),.5,.4),32.7,.9,-.4); poe(no(le("Portas/doorClose_4.ogg")),33.45,.8,-.3)
tt=32.45
while tt<36.0: k=(tt-32.45)/3.5; poe(ec(P[rs.randint(6)],.4,.35),tt,.35+.65*k,-.35*(1-k)); poe(baque(60,.2),tt,.2+.4*k); tt+=.30
for x in(36.45,37.15): poe(P[rs.randint(6)],x,.8)
# coracao e respiracao
def bate(t,v): poe(baque(48,.3),t,v); poe(baque(42,.3),t+.17,v*.7)
x=24.2
while x<39: bate(x,.35+.4*(x>29)); x+=.95 if x<26 else .62 if x<36 else .46
def resp(t,d,v,s): n=int(d*R); e=np.sin(np.pi*np.arange(n)/n)**1.5; poe(no(filt(rs.normal(size=n),500 if s else 300,2600 if s else 1500))*e,t,v)
x=29.6
while x<38.6: resp(x,.28,.10,1); resp(x+.33,.30,.08,0); x+=.72
MIX[int(39.15*R):int(41*R)]*=np.exp(-np.arange(int(41*R)-int(39.15*R))/R*14)[:,None]
resp(41.05,.55,.34,1); x=41.9; k=0
while x<46.8: resp(x,.45+.06*k,.16*.86**k,0); resp(x+.62+.06*k,.45+.06*k,.15*.86**k,1); x+=1.25+.12*k; k+=1
for i,x in enumerate((41.3,41.85,42.5,43.25,44.1)): bate(x,.40*.8**i)
# Vozes numa faixa separada. Enquanto alguém fala, o resto abaixa para 30% e volta aos poucos.
FUNDO=MIX; MIX=np.zeros_like(FUNDO); quem_fala=np.zeros(len(FUNDO))
for t,nome,v,lado,porta in FALAS:
    w=wave.open(str(SOM/(nome+".wav"))); x=no(np.frombuffer(w.readframes(w.getnframes()),np.int16)/32768.0)
    i=int(t*R); quem_fala[i:i+len(x)]=1
    # Atrás da porta: sem agudos, mas menos abafado que os resmungos, para dar para entender um pouco.
    poe(ec(no(filt(x,0,750,2)),.6,.4) if porta else ec(x,.45,.15),t,v,lado)
passo=R//100; media=np.convolve(quem_fala[::passo],np.ones(21)/21,"same") # média de 0,2 s
quem_fala=np.interp(np.arange(len(quem_fala)),np.arange(0,len(quem_fala),passo),media)
M=(FUNDO*(1-.7*quem_fala)[:,None]+MIX)[:N]; M=np.tanh(M*1.1); M=M/np.abs(M).max()*.9
f=wave.open(sys.argv[1],"wb"); f.setnchannels(2); f.setsampwidth(2); f.setframerate(R); f.writeframes((M*32767).astype("<i2").tobytes()); f.close()
def db(x): return 20*np.log10(np.sqrt((x**2).mean())+1e-6)
for t,nome,*_ in FALAS:
    i,j=int(t*R),int((t+1.4)*R); print(f"{t:5.1f}s {nome:13} voz {db(MIX[i:j]):6.1f} dB, fundo {db(FUNDO[i:j]*(1-.7*quem_fala[i:j])[:,None]):6.1f} dB")
