using UnityEngine;
using UnityEngine.Video;
using UnityEngine.InputSystem;
namespace NightShift {
public sealed partial class DemoGame {
    VideoPlayer reel;
    RenderTexture filmSurface;
    float reelStart,fadeUntil;
    bool reelEnded,seenReel;
    int skipFrame=-1;
    bool PointerSkip(){
        foreach(var device in InputSystem.devices){
            if(device is Mouse m&&m.leftButton.wasPressedThisFrame)return true;
            if(device is Touchscreen panel&&panel.primaryTouch.press.wasPressedThisFrame)return true;
        }
        return false;
    }
    bool SkipFilm{
        get{
            if(Keyboard.current?.escapeKey.wasPressedThisFrame==true||Keyboard.current?.spaceKey.wasPressedThisFrame==true||PointerSkip())skipFrame=Time.frameCount;
            return skipFrame==Time.frameCount;
        }
    }
    void BeginReel(int stage){
#if NIGHTSHIFT_CAMPAIGN_CHECK
        if(System.Environment.GetEnvironmentVariable("LORE_CHECK")!="1")return;
#endif
        if(seenReel||stage>2)return;
        seenReel=true;
        var url=System.IO.Path.Combine(Application.streamingAssetsPath,"intro_lore.mp4");
        if(!System.IO.File.Exists(url))return;
        reelEnded=false;reelStart=Time.realtimeSinceStartup;
        filmSurface=new RenderTexture(1920,1080,0);filmSurface.Create();
        reel=gameObject.AddComponent<VideoPlayer>();reel.playOnAwake=false;
        reel.source=VideoSource.Url;reel.url=url;reel.renderMode=VideoRenderMode.RenderTexture;reel.targetTexture=filmSurface;
        reel.timeUpdateMode=VideoTimeUpdateMode.UnscaledGameTime;
        reel.audioOutputMode=VideoAudioOutputMode.Direct;
        reel.loopPointReached+=p=>{if(p==reel)reelEnded=true;};
        reel.errorReceived+=(p,error)=>{if(p==reel){Debug.LogWarning(error);reelEnded=true;}};
        reel.Play();Time.timeScale=0;
    }
    void CloseReel(){
        if(!reel)return;
        reel.Stop();Destroy(reel);reel=null;filmSurface.Release();Destroy(filmSurface);
        Time.timeScale=1;fadeUntil=Time.unscaledTime+.38f;navigationUntil=fadeUntil;requireFireRelease=true;
        ReleaseTouchInput();
    }
    internal bool LorePlaying=>reel;
    internal RenderTexture LoreImage=>reel&&reel.frame>=0?filmSurface:null;
    internal float LoreFade=>Mathf.Clamp01((fadeUntil-Time.unscaledTime)/.38f);
}
public sealed partial class DemoAudio{
    AudioSource[] impacts=new AudioSource[12];
    AudioSource diesel;
    int voice;
    System.Random takes=new System.Random();
    internal void Iron(string id,float gain=.7f){
        int i=voice++%impacts.Length;
        if(!impacts[i])impacts[i]=Source(false);
        var src=impacts[i];src.pitch=.92f+.16f*(float)takes.NextDouble();
        var clip=Resources.Load<AudioClip>("NightShift/Impact/"+id+takes.Next(3));
        if(clip){src.volume=effects.volume*gain;src.clip=clip;src.Play();}
    }
    internal void Engine(bool on){
        if(!on){if(diesel)diesel.Stop();return;}
        if(!diesel){diesel=Source(true);diesel.clip=Resources.Load<AudioClip>("NightShift/Impact/engine0");}
        diesel.volume=effects.volume*.38f;if(!diesel.isPlaying)diesel.Play();
    }
}
}
