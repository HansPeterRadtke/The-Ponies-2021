"""Bake original dialogue. Supply a local Kokoro-82M-v1.0-ONNX tree as argument.
Requires numpy, scipy, pyworld, onnx, onnxruntime, ffmpeg with libvorbis.
The recordings in the reference library are never used as synthesis inputs.
"""
import sys,tempfile
from pathlib import Path
import time, json,subprocess
import numpy as np
from scipy import signal, ndimage
import onnxruntime as ort
import pyworld as pw

RATE=24000
SLOT=48000
BANKS=[
    ('Sorrel', 'af_bella', 'af_sarah', .18, 288, 1.035),
    ('Clover', 'bf_emma','af_heart', .34, 272, .987),
    ('Lyric', 'af_heart','af_nicole', .24, 255, .97),
    ('Pip','am_puck','am_fenrir',.19, 186, 1.02),
    ('Marigold','af_sky','jf_tebukuro',.22, 319, 1.035),
    ('Chime','af_kore','bf_isabella',.34, 232, .955),
]

def direct_pitch(source,dest):
    """Control the vocal fundamental before synthesis, leaving consonants and timing alone."""
    import onnx
    from onnx import helper,TensorProto
    model=onnx.load(str(source))
    graph=model.graph
    head=next(i for i,node in enumerate(graph.node) if node.name=='/encoder/F0_proj/Conv')
    output=graph.node[head].output[0]
    graph.node[head].output[0]='lark_predicted'
    graph.input.append(helper.make_tensor_value_info('lark_pitch',TensorProto.FLOAT,[1]))
    graph.node.insert(head+1,helper.make_node('Mul',['lark_predicted','lark_pitch'],[output]))
    onnx.save(model,str(dest))

class Studio:
    def __init__(self, path):
        opt=ort.SessionOptions()
        opt.intra_op_num_threads=2
        opt.inter_op_num_threads=1
        with tempfile.TemporaryDirectory() as tmp:
            graph=Path(tmp)/'singer.onnx'
            direct_pitch(path/'onnx/model.onnx',graph)
            self.model=ort.InferenceSession(str(graph),opt,providers=['CPUExecutionProvider'])
        self.voices={v:np.fromfile(path/'voices'/(v+'.bin'),'<f4').reshape(-1,256)
                     for cast in BANKS for v in cast[1:3]}
        self.vocab=json.loads((path/'tokenizer.json').read_text())['model']['vocab']

    def say(self,phonemes,cast,tempo,register):
        name,a,b,mix,_,speed=cast
        ids=[0]+[self.vocab[c] for c in phonemes]+[0]
        i=len(ids)-2
        style=self.voices[a][i]*(1-mix)+self.voices[b][i]*mix
        wave=self.model.run(None,dict(input_ids=np.array([ids],'i8'),
            lark_pitch=np.array([register],'f4'),style=style[None,:],speed=np.array([tempo*speed],'f4')))[0]
        return wave.ravel().astype(float)

def pitch(x):
    f,t=pw.dio(x,RATE, f0_floor=85, f0_ceil=590, frame_period=5.)
    f=pw.stonemask(x,f,t,RATE)
    return f[f>80]
# Compact phoneme scripts. The vowel settings, stress and breaths are authored,
# so a spelling dictionary never turns these into English sentences.
# Each part has three distinct readings. Times are real seconds at 1x.
SCRIPT = [
    ('Hello',1.72,1.04,1.,['hɛɪ, vˈɛlɪ nˈuː?', 'ˈɑː, ʃəvˈiːnə!', 'mˈɛlɪ dəɹˈoʊ?']),
    ('Answer',1.76,1.,.98,['mhm, dəɹˈɑː vˈiː.', 'tˈuːvɑː mɛlˈin!', 'ˈoʊ, bənˈɛsə.']),
    ('Tease',1.73,1.13,1.05,['pˈɪkə pˈɪkə, bˈɑːm!', 'ʃˈuː! tə nˈɪŋɡɑː!', 'ɡəɹˈiːbə, pˈɑː!']),
    ('Laugh',1.35,1.16,1.06,['əhˈɑː hɑ hˈɑː!', 'hˈiː hi, hˈiː!', 'hˈɑː! həhˈɑː!']),
    ('Admire',1.78,.975,1.035,['ˈuː, lˈʊmə bˈɛl!', 'ˈwɑː! səlˈiːnə!', 'ˈoʊ, ɹəvˈɑːʃə!']),
    ('Glad',.86,1.08,1.045,['tədˈɑː!', 'jˈɪpi!', 'wˈuːhˌuː!']),
    ('Protest',1.7,1.09,1.03,['nˈɑː! fɹˈɪvə nˈɑː!', 'ˈɛɪ, bɹətˈɑːkə!', 'pˈɑː! ɡənˈɛvi!']),
    ('Grumble',.86,.97,.9,['əˈʌ!', 'bˈɑː!', 'hˈʌmf!']),
    ('Sorry',1.75,.96,.93,['əm… sˈoʊɹə mˈiː.', 'ˈɑː, dəlˈuːnə.', 'oʊ, nˈɛlə suː.']),
    ('Quiet',1.76,.94,.94,['ʃˈʊ… mˈiːɹə loʊ.', 'vˈɛlə ʃənˈiː.', 'ˈuː, sˈɑːvə nɛɪ.']),
    ('Curious',.87,1.05,1.045,['hˈʌ?', 'mˈɛli?', 'ˈɛɪ?']),
    ('Rest',.89,.9,.87,['ˈɑː…', 'mˈm…', 'ˈuː…']),
    ('Gather',1.63,1.03,1.,['ʧˈiːnə vˈɑː!', 'ˈoʊ, pəmˈɛlə!', 'fəɹˈiː tˈɑː!']),
    ('Taste',1.59,1.02,1.02,['mˈm! pˈiːkə vˈuː!', 'sˈɑːvɪ bˈɛl!', 'ˈoʊ, ləʃˈiː!']),
    ('Lesson',1.71,1.,.99,['tˈɑːvə, mˈiːnə sə.', 'əɹˈiː, fˈɛlə də!', 'bˈɪnə səmˈɑː?']),
    ('Trade',1.76,1.03,1.,['hˈɛɪ, sˈiːvə bˈɛl!', 'vˈiːnə ɡəɹˈɑː!', 'tɹˈɛlə vˈuː?']),
]

def render(studio,row,cast,k,voice):
    part,limit,tempo,energy,words=row
    register=(1.225,1.24,1.14,1.14,1.30,1.11)[voice]
    x=studio.say(words[k],cast,tempo*(1.025,.98,1.06)[k],register*energy)
    x=signal.sosfilt(signal.butter(2,70,btype='highpass',fs=RATE,output='sos'),x)
    gate=ndimage.maximum_filter1d(abs(x),360)
    idx=np.flatnonzero(gate>.012*gate.max())
    assert len(idx)>500
    x=x[max(0,idx[0]-400):idx[-1]+1081]
    voiced=pitch(x)
    median=np.median(voiced) if len(voiced)>18 else cast[4]
    # Subtle variation. Never use resampling to turn one performer into another.
    shift=np.clip((cast[4]*energy/median)**.51,.97,1.09)
    x=signal.resample_poly(x,100,round(100*shift))
    if len(x)>RATE*limit:
        speed=len(x)/(RATE*limit)
        assert speed<1.88,(cast[0],part,k,speed)
        x=np.frombuffer(subprocess.check_output(['ffmpeg','-v','error','-threads','1',
            '-ar','24000','-ac','1','-f','f32le','-i','-','-af','atempo='+str(speed),
            '-f','f32le','-'],input=x.astype('<f4').tobytes()),'<f4').astype(float)
    assert .125*RATE<len(x)<SLOT-600,(part,k,len(x))
    rms=np.sqrt(np.maximum(0,ndimage.uniform_filter1d(x*x,1400)))
    x=x/(.036+rms)**.26
    level=.115 if part not in ('Rest','Quiet','Sorry','Grumble') else .087
    x=.82*np.tanh(x*level/(.82*np.sqrt(np.mean(x*x))))
    x*=np.interp(np.arange(len(x)),[0,140,len(x)-440,len(x)-1],[0,1,1,0])
    return np.pad(x,(360,SLOT-360-len(x)))

def main():
    out=Path('Assets/Resources/BriarSpeech')
    out.mkdir(parents=True,exist_ok=True)
    studio=Studio(Path(sys.argv[1]))
    for i,cast in enumerate(BANKS):
        name=cast[0]
        if len(sys.argv)>2 and name not in sys.argv[2:]: continue
        parts=[]
        for row in SCRIPT:
            for k in range(3):
                parts.append(render(studio,row,cast,k,i))
            print(name,row[0],len(parts),flush=True)
        path=out/(name+'.ogg')
        subprocess.run(['ffmpeg','-loglevel','error','-y','-threads','1','-ar',str(RATE),'-ac','1','-f','f32le','-i','-',
            '-map_metadata','-1','-c:a','libvorbis','-q:a','5',str(path)],check=True,input=np.concatenate(parts).astype('<f4').tobytes())
        check=np.frombuffer(subprocess.check_output(['ffmpeg','-v','error','-i',str(path),'-f','f32le','-']),'<f4')
        assert len(check)>=len(parts)*SLOT-480 and np.max(np.abs(check))<1
        print(name,'OK',len(parts),round(float(np.max(abs(check))),3),path.stat().st_size,flush=True)

if __name__=='__main__':
    main()
