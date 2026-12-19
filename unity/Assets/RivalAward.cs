using UnityEngine;

public sealed partial class TomeApp {
    partial class Board {
        // Both halos can be visible together. Give Pip his own render target.
        RenderTexture rivalHalo;
        protected override void RivalAscension(float age,bool complete){
            if(Event.current.type!=EventType.Repaint)return;
            if(!rivalHalo)rivalHalo=HudTexture(400,436);
            questLight.SetFloat("_Moment",age);
            questLight.SetFloat("_Complete",complete?1:0);
            questLight.SetFloat("_Rival",1);
            PaintEffect(questLight,Texture2D.whiteTexture,rivalHalo,new Rect(193,104,200,218));
            questLight.SetFloat("_Rival",0);
        }
    }
}
