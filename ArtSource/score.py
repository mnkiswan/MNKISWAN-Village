"""Render the Homecoming score and ability cues with Python and NumPy."""
from pathlib import Path
import wave
import numpy as np
rate=32000
out=Path('Assets/MNKISWAN')
rng=np.random.default_rng(455)
def render(file,duration,notes,loop=False):
    mix=np.zeros(round(rate*duration))
    for start,pitch,length,volume,voice in notes:
        t=np.arange(round(length*rate))/rate
        f=440*2**((pitch-69)/12)
        p=2*np.pi*f*t
        if voice=='strings':
            a=(np.sin(p)+.44*np.sin(p*1.004)+.25*np.sin(2*p))*(1-np.exp(-5*t))*np.exp(-.55*t)
        elif voice=='bell':
            a=(np.sin(p)+.28*np.sin(2.01*p)+.11*np.sin(4.02*p))*np.exp(-2*t)
        elif voice=='drum':
            a=np.sin(p+22*(1-np.exp(-32*t)))*np.exp(-10*t)+.14*rng.standard_normal(len(t))*np.exp(-32*t)
        elif voice=='wind':
            a=np.cumsum(rng.standard_normal(len(t)))
            a=(a-np.roll(a,14))*.18*np.sin(np.pi*t/length)**2
        else:
            a=(np.sin(p+.28*np.sin(p*2))+.35*np.sin(2*p)+.14*np.sin(3*p))*np.exp(-3*t)
        a*=volume*np.minimum(1,t/.008)*np.minimum(1,(length-t)/.06)
        for delay,gain in [(0,1),(.19,.14),(.38,.08)]:
            ix=round((start+delay)*rate)
            idx=ix+np.arange(len(a))
            if loop:mix[idx%len(mix)]+=gain*a
            elif ix<len(mix):mix[ix:ix+len(a)]+=gain*a[:len(mix)-ix]
    mix=np.tanh(mix)
    if not loop:mix[-800:]*=np.linspace(1,0,800)
    with wave.open(str(out/file),'wb') as wav:
        wav.setparams((1,2,rate,0,'NONE',''))
        wav.writeframes((mix*.83*32767/np.max(np.abs(mix))).astype('<i2').tobytes())
for battle in (False,True):
    beat=.5 if battle else .75
    notes=[]
    for bar,root in enumerate([50,46,53,48,50,46,48,45,50,53,46,48,43,46,45,50]):
        chord=[root,root+(3 if root in [50,43,45] else 4),root+7,root+12]
        t=bar*4*beat
        for n in chord[:3]:notes.append((t,n,5*beat,.16,'strings'))
        for j in range(8):
            notes.append((t+j*beat/2,chord[[0,2,3,1,2,1,3,2][j]]+(0 if battle else 12),1.4,.19 if j%2==0 else .105,'pluck'))
            if battle and j in [0,3,4,6,7]:notes.append((t+j*beat/2,37 if j in [0,4] else 48,.42,.44 if j in [0,4] else .21,'drum'))
        for j,n in enumerate([[69,72,74],[77,76,72],[69,67,65],[67,72,69],[74,77,81],[79,77,74],[72,76,74],[69,64,67]][bar%8]):
            notes.append((t+[0,1.5,2.5][j]*beat,n+(12 if bar>=8 and not battle else 0),2.4,.29,'bell'))
    render('Audio/Battle.wav' if battle else 'Resources/Lanterns.wav',64*beat,notes,True)
for file,seq in [('Resources/Call.wav',[50,57,62,69,74]),('Resources/Bond.wav',[74,81,86,88,93]),('Audio/Heal.wav',[69,76,81]),('Audio/Win.wav',[62,69,74,77,81,84,86])]:
    render(file,2.3+len(seq)*.12,[(i*.12,n,2,.36,'bell') for i,n in enumerate(seq)])
render('Audio/Strike.wav',.55,[(0,38,.31,.6,'drum'),(0,60,.24,.5,'wind'),(.07,91,.39,.25,'bell')])
render('Audio/Dash.wav',.5,[(0,50,.35,.45,'wind'),(.04,54,.22,.15,'drum')])
