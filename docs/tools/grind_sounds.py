"""The grind's own sounds: two loops without a seam (made as a spectrum, so the end meets the start) and three landings."""
import sys,wave,numpy as np
R=44100; out=sys.argv[1]; g=np.random.default_rng(645)
def save(n,x,peak):
    x=x/np.max(np.abs(x))*peak; w=wave.open(f'{out}/{n}.wav','wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((x*32767).astype('<i2').tobytes()); w.close()
    s=np.abs(np.fft.rfft(x)); f=np.fft.rfftfreq(len(x),1/R); print(n,f'{len(x)/R:.2f}s rms {np.sqrt(np.mean(x*x)):.3f} centre {np.sum(f*s)/np.sum(s):.0f} Hz seam {abs(x[0]-x[-1]):.3f} step {np.max(np.abs(np.diff(x))):.3f}')
def loop(sec,shape):
    n=int(R*sec); f=np.fft.rfftfreq(n,1/R); a=shape(f)*g.rayleigh(1,len(f)); return np.fft.irfft(a*np.exp(2j*np.pi*g.random(len(f))),n)
def res(f,parts): return sum(k*np.exp(-0.5*((f-c)/(c*w))**2) for c,w,k in parts)
def rough(sec,lo,hi,deep):
    e=loop(sec,lambda f:((f>lo)&(f<hi)).astype(float)); e/=np.max(np.abs(e)); return 1+deep*e
S=3.0
body=loop(S,lambda f:np.where(f>120,1,0)*0.16*(500/np.maximum(f,500))**0.7*np.exp(-f/3200)+res(f,[(430,.05,.35),(985,.03,.55),(1730,.022,.8),(2660,.02,.75),(3890,.018,.32),(5620,.02,.12)]))
body*=rough(S,9,38,.55)*rough(S,.6,3,.18); body=np.tanh(1.1*body/np.std(body)*.5); save('Grind_Metal_Loop',body,.6)
ring=loop(S,lambda f:res(f,[(2210,.004,1),(3340,.004,.9),(4870,.004,.5),(7150,.005,.18)])+.02*((f>5500)&(f<10000)))*rough(S,4,14,.3); save('Grind_Ring_Loop',ring,.5)
for i,b in enumerate((1.0,1.09,.93),1):
    n=int(R*.7); t=np.arange(n)/R; x=sum(k*np.sin(2*np.pi*c*b*t+g.random()*6.28)*np.exp(-t*d) for c,k,d in [(312,.9,11),(845,1,9),(1490,.8,10),(2380,.6,13),(3720,.4,18),(5480,.25,26)])
    h=np.fft.rfft(g.standard_normal(n)); f=np.fft.rfftfreq(n,1/R); h*=(f>700)*np.exp(-f/6000); z=np.fft.irfft(h,n); z/=np.max(np.abs(z)); x=x*.5+z*1.1*np.exp(-t*38)+.45*np.sin(2*np.pi*(150-60*t)*t)*np.exp(-t*24); x*=np.minimum(1,t/.0015)*np.minimum(1,(t[-1]-t)/.05); save(f'Grind_Land_0{i}',x,.8)
