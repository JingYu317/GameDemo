using UnityEngine;
namespace NightShift {
 // Dedicated music source only. Attenuate 30 ms in sample time, independent of render frames.
 public sealed class ForgeDuck:MonoBehaviour {
    internal double strike;
    int rate;
    internal int frames,lowered;
    void Awake(){rate=AudioSettings.outputSampleRate;}
    void OnAudioFilterRead(float[] samples,int channels){
        System.Threading.Interlocked.Add(ref frames,samples.Length/channels);
        double end=System.Threading.Volatile.Read(ref strike);
        double t=AudioSettings.dspTime;
        if(t>end+.065||t+samples.Length/(channels*(double)rate)<end-.030)return;
        for(int i=0;i<samples.Length;i+=channels){
            double d=t+i/(double)(channels*rate)-end;
            float g=d<-.030?1:d<-.027?1-(float)(d+.030)*300:d<0?.1f:Mathf.Min(1,.1f+(float)d*15);
            if(d>=-.03&&d<0)lowered++;
            for(int j=0;j<channels;j++)samples[i+j]*=g;
        }
    }
 }
}
