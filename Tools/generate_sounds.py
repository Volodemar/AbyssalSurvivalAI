from array import array
from math import sin, tau, exp, cos
from pathlib import Path
from random import Random
import sys
import wave

root = Path(__file__).resolve().parents[1] / "Abyssal Survival AI" / "Assets" / "!AbyssalSurvivalAI" / "Audio"
root.mkdir(parents=True, exist_ok=True)
rate = 24000
rng = Random(137)


def render(name, seconds, sample):
    data = array("h")
    filtered = 0
    bass = 0
    for i in range(round(seconds * rate)):
        t = i/rate
        noise = rng.uniform(-1, 1)
        filtered += (noise-filtered)*.065
        bass += (filtered-bass)*.027
        value = sample(t, noise, filtered, bass)
        edge = min(1, t*900, (seconds-t)*200)
        data.append(round(max(-1,min(1,value*edge))*32760))
    if sys.byteorder != "little":
        data.byteswap()
    with wave.open(str(root/(name+".wav")), "wb") as file:
        file.setparams((1,2,rate,0,"NONE",""))
        file.writeframes(data.tobytes())


def bubbles(t, n, f, b):
    signal = 0
    for k in range(4):
        d = t - k*.056
        if d > 0:
            signal += .27*exp(-d*25)*sin(tau*d*(580 + 270*k + 1300*d))
    return signal + .45*f*exp(-t*14)


def switch(t, n, f, b):
    snap = exp(-t*120) + .5*exp(-abs(t-.046)*210)
    return (.23*n + .87*f)*snap + .28*exp(-t*43)*sin(tau*t*(144-350*t))


def warning(t, n, f, b):
    return sum(.245*exp(-abs(t-on)*36)*sin(tau*t*635) for on in (.066,.252))


def water(t, n, f, b):
    return (b*1.95 + f*.037 + .037*sin(tau*t*51))*(.67-.27*cos(tau*t/4)) * min(1,t*3,(8-t)*3)


render("Water", 8, water)
render("Switch", .15, switch)
render("Bubbles", .45, bubbles)
render("Warning", .49, warning)
