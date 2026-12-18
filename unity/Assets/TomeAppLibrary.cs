using UnityEngine;

public sealed partial class TomeApp {
    partial class Board {
        RenderTexture libraryPaper;
        readonly (string text,int y,int size,string ink)[] printedRows=new (string,int,int,string)[4];
        int printedCount;

        protected override void LibraryScroll(int x,int y){
            if(Event.current.type!=EventType.Repaint)return;
            if(!libraryPaper)libraryPaper=new RenderTexture(796,352,0,RenderTextureFormat.ARGB32){
                filterMode=FilterMode.Trilinear,useMipMap=true,autoGenerateMips=false,
                mipMapBias=-.45f,wrapMode=TextureWrapMode.Clamp
            };
            bool changed=!libraryPaper.IsCreated()||printedCount!=details.Count;
            for(int i=0;i<details.Count&&!changed;i++)changed=printedRows[i]!=details[i];
            if(changed){
                var paper=atlas["scroll"];
                var previous=RenderTexture.active;
                GL.PushMatrix();
                try{
                    Graphics.Blit(paper.texture,libraryPaper,paper.rect.size,paper.rect.position);
                    RenderTexture.active=libraryPaper;
                    GL.LoadPixelMatrix(0,398,0,176);
                    for(int i=0;i<details.Count;i++){
                        var row=printedRows[i]=details[i];
                        // The last variant runs beside the raised wax seal.
                        bool shortRow=row.y>104;
                        ParchmentInk.Print(i==0?headings:body,row.text,shortRow?164:199,
                            176-row.y,shortRow?238:308,row.size*.85f,Paint(row.ink));
                    }
                    printedCount=details.Count;
                }finally{
                    GL.PopMatrix();
                    RenderTexture.active=previous;
                }
                libraryPaper.GenerateMips();
            }
            GUI.DrawTexture(new Rect(x,y,398,176),libraryPaper);
        }
    }
}
