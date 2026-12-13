"""Bake the two Briar speech banks. Requires Python 3, numpy, scipy, FFmpeg with flite and libvorbis.
Run from the checkout root. The game only needs the baked banks. No network or microphone input.
"""
from pathlib import Path
import subprocess
import numpy as np
from scipy import signal, ndimage

RATE = 24000
SLOT = 38400  # 1.6 seconds. Keep in sync with OrchardVoice.cs.
# Each row has three alternate readings. The curves are changes in semitones.
# The same sounds recur across phrases (meli, tavi, roona, bini).
SCRIPT = [
    ("Meli", ["Meli navoo, tavi?", "Oh tavi, mila na?", "Luma neki, bini?"], [0, 3, -2, 1, 5]),
    ("Answer", ["Daro nee, somela.", "Mella voon, tali.", "Ah, tavi roona."], [2, -1, 3, -1, -3]),
    ("Tease", ["Piki piki, pomelo!", "Tili bini, ta da!", "Lulu tik a toka!"], [0, 3, 0, 4, -1, 2]),
    ("Laugh", ["Ha ha, hee hee!", "Hee hee hee!", "Ha ha ha!"], [5, 1, 4, 0, 2, -1]),
    ("Admire", ["Ooh, luma bella!", "Vella, shini lo!", "Ooh, melli sora!"], [-2, 4, 5, 2, -1]),
    ("Glad", ["Ah, meli!", "Ooh la!", "Bini!"], [2, 4, 0, 2]),
    ("Protest", ["Bah! Nemi, taka no!", "Ha! Vona, teki!", "Nee nah! Toka me!"], [4, -2, 2, 3, -3]),
    ("Grumble", ["Nuh uh.", "Bah, noo.", "Humph!"], [-1, -3, 1, -4]),
    ("Sorry", ["Mm, soma mili.", "Oh, nelli soo.", "Sora, meli."], [-2, -3, 0, -2, -4]),
    ("Quiet", ["Shh, loma mooni.", "Hmm, mira loona.", "Sola, tavi nae."], [-3, 1, -1, -3, -2]),
    ("Curious", ["Eh, roona?", "Melli?", "Hmm?"], [-1, -2, 1, 5]),
    ("Rest", ["Ahh.", "Mmm.", "Ooh."], [0, -1, -3, -5]),
]

def render(text, timbre, kind, contour, variant):
    data = subprocess.check_output([
        'ffmpeg', '-v', 'error', '-f', 'lavfi', '-i', f"flite=text='{text}':voice={timbre}",
        '-ar', str(RATE), '-ac', '1', '-f', 'f32le', '-'])
    x = np.frombuffer(data, dtype='<f4').astype(float)
    x = signal.sosfilt(signal.butter(2, 105, btype="high", fs=RATE, output='sos'), x)
    envelope = ndimage.maximum_filter1d(abs(x), 240)
    nz = np.flatnonzero(envelope > .018 * max(envelope))
    x = x[max(0,nz[0]-300):nz[-1]+500]
    # Reshape the cadence and resonances together, with little catches of breath.
    t = np.linspace(0, 1, len(x))
    semitones = np.interp(t, np.linspace(0,1,len(contour)),contour)
    semitones += .42 * np.sin(t*29 + variant) + .17 * np.cos(t*46)
    shift = (1.245 if timbre == 'slt' else 1.35) * [1, .968, 1.019][variant]
    timeline = np.cumsum(1 / (shift * 2**(semitones/12)))
    limit = .71 if kind in ('Glad','Grumble','Curious','Rest') else 1.43
    timeline *= min(1, limit*RATE / timeline[-1])
    hi = signal.resample_poly(x, 4, 1)
    y = np.interp(np.interp(np.arange(int(timeline[-1])),timeline,np.arange(len(x)))*4, np.arange(len(hi)), hi)
    # A little presence for small speakers and a soft exhaled component for private speech.
    high = signal.sosfilt(signal.butter(2, 2050, btype="high", fs=RATE, output='sos'), y)
    y += high*(.12 if timbre == 'slt' else .31)
    y = signal.sosfilt(signal.butter(4, 9050, fs=RATE, output='sos'), y)
    volume = ndimage.uniform_filter1d(abs(y), 840)
    y /= (.12*volume.max()+volume)**.34
    rng = np.random.default_rng(len(data)+variant)
    air = signal.sosfilt(signal.butter(2, [850,4400], btype="bandpass", fs=RATE, output='sos'),rng.normal(size=len(y)))
    y += air * ndimage.uniform_filter1d(abs(y), 490)*(.46 if kind in ('Quiet','Rest') else .09)
    y = .78*np.tanh(y*.154/(np.sqrt(np.mean(y*y))+.0001))
    y *= np.interp(np.arange(len(y)), [0,240,len(y)-620,len(y)-1], [0,1,1,0])
    if kind in ('Quiet','Rest','Sorry'): y *= .76
    return np.pad(y,(480,SLOT-480-len(y)))

def main():
    out = Path('Assets/Resources/BriarSpeech')
    out.mkdir(parents=True,exist_ok=True)
    for name, timbre in [('Sorrel','slt'), ('Clover','awb')]:
        lines = [render(text,timbre,kind,curve,i) for kind,words,curve in SCRIPT for i,text in enumerate(words)]
        samples = np.concatenate(lines).astype('<f4')
        path = str(out/(name+'.ogg'))
        subprocess.run(['ffmpeg','-v','error','-y','-f','f32le','-ar',str(RATE),'-ac','1','-i','-',
            '-map_metadata','-1','-c:a','libvorbis','-q:a','5',path],input=samples.tobytes(),check=True)
        check = np.frombuffer(subprocess.check_output(['ffmpeg','-v','error','-i',path,'-f','f32le','-']),'<f4')
        assert len(check) >= len(samples)-480 and np.max(np.abs(check)) < 1
        print(name,len(lines),len(check)/RATE,round(float(np.max(abs(check))),3),Path(path).stat().st_size)

if __name__ == '__main__':
    main()
