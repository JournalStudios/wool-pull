import numpy as np, wave, sys, os
sr=44100; out=sys.argv[1]; rng=np.random.default_rng(7)
def lowpass(x,cut):
    a=np.exp(-2*np.pi*cut/sr); y=np.zeros_like(x); s=0.0
    for i,v in enumerate(x): s=(1-a)*v+a*s; y[i]=s
    return y
def env(n,att,dec):
    t=np.arange(n)/sr; e=np.minimum(t/att,1.0)*np.exp(-np.maximum(t-att,0)/dec); return e
def save(name,x,peak=0.7):
    x=x/np.abs(x).max()*peak
    fade=int(0.004*sr); x[-fade:]*=np.linspace(1,0,fade)
    w=wave.open(os.path.join(out,name),'wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
    w.writeframes((x*32767).astype(np.int16).tobytes()); w.close()
# Collect: soft yarn "puff" - low sine thump with downward pitch + a breath of low-passed noise
for k,(f0,f1) in enumerate([(980,720),(900,660)]):
    n=int(0.085*sr); t=np.arange(n)/sr
    f=f1+(f0-f1)*np.exp(-t/0.02); ph=2*np.pi*np.cumsum(f)/sr
    tone=np.sin(ph)*env(n,0.006,0.028)
    noise=lowpass(rng.standard_normal(n),1400)*env(n,0.004,0.02)*0.35
    save(f"soft_collect_{k+1}.wav",tone+noise,0.6)
# Pop: rounded bubble "bloop" - sine sweeping up, soft attack, warm 2nd harmonic
for k,(f0,f1) in enumerate([(480,1000),(440,920)]):
    n=int(0.24*sr); t=np.arange(n)/sr
    f=f0+(f1-f0)*(1-np.exp(-t/0.035)); ph=2*np.pi*np.cumsum(f)/sr
    e=env(n,0.008,0.07)
    x=(np.sin(ph)+0.18*np.sin(2*ph))*e
    save(f"soft_pop_{k+1}.wav",x,0.75)
print("ok")
