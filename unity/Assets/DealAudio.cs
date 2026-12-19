using UnityEngine;

public sealed partial class TomeApp {
    partial class Board {
        readonly AudioClip[] paperSounds=new AudioClip[4];

        protected override void DealSound(int index){
            if(muted||!source)return;
            int slot=index&3;
            if(!paperSounds[slot])paperSounds[slot]=PaperFlutter(slot);
            source.PlayOneShot(paperSounds[slot]);
        }

        static AudioClip PaperFlutter(int slot){
            const int rate=32000;
            var rng=new System.Random(518+slot);
            var pcm=new float[rate*(185-slot*7)/1000];
            float high=0,mid=0,low=0;
            for(int i=0;i<pcm.Length;i++){
                float t=(float)i/(pcm.Length-1);
                float noise=(float)rng.NextDouble()*2-1;
                // The edge lifts sharply, then flutters twice as it clears the stack.
                high+=(noise-high)*(.62f-.30f*t);
                mid+=(high-mid)*.19f;
                low+=(mid-low)*.055f;
                float Pulse(float centre,float width){
                    float x=(t-centre)/width;
                    return Mathf.Exp(-x*x);
                }
                float edge=Pulse(.095f,.053f)+.54f*Pulse(.30f,.08f)+.28f*Pulse(.56f,.10f);
                float air=Pulse(.39f,.31f);
                float fade=Mathf.Min(1,Mathf.Min(t*26,(1-t)*8));
                pcm[i]=fade*((high-mid)*.14f*edge+(mid-low)*.32f*air);
            }
            var clip=AudioClip.Create("Page flutter "+slot,pcm.Length,1,rate,false);
            clip.SetData(pcm,0);
            return clip;
        }
    }
}
