using UnityEngine;

// The caller owns the active render target and a bottom-left pixel matrix.
// Request each block together so the font atlas cannot repack between lines.
public static class ParchmentInk {
    const int GlyphSize=96;

    struct Extents {
        public float left,right,bottom,top;
        public float Width=>right-left;
        public bool Visible=>right>left&&top>bottom;
    }

    static Extents Measure(Font font,string text){
        var bounds=new Extents{left=float.MaxValue,right=float.MinValue,
                               bottom=float.MaxValue,top=float.MinValue};
        if(string.IsNullOrEmpty(text))return bounds;
        float advance=0;
        foreach(char ch in text){
            if(!font.GetCharacterInfo(ch,out var g,GlyphSize,FontStyle.Normal))continue;
            bounds.left=Mathf.Min(bounds.left,advance+g.minX);
            bounds.right=Mathf.Max(bounds.right,advance+g.maxX);
            bounds.bottom=Mathf.Min(bounds.bottom,g.minY);
            bounds.top=Mathf.Max(bounds.top,g.maxY);
            advance+=g.advance;
        }
        return bounds;
    }

    public static void Print(Font font,string text,float cx,float cy,float width,float height,
                             Color32 pigment,bool leftAlign=false){
        if(string.IsNullOrEmpty(text)||width<=0||height<=0)return;
        font.RequestCharactersInTexture(text,GlyphSize,FontStyle.Normal);
        var b=Measure(font,text);
        if(!b.Visible||!font.material.SetPass(0))return;
        float scale=Mathf.Min(width/b.Width,height/(b.top-b.bottom));
        Draw(font,text,b,cx,cy-(b.top+b.bottom)*scale*.5f,scale,pigment,leftAlign);
    }

    public static void Attack(Font font,int amount,Texture2D atlas,Rect bolt,
                              float cx,float cy,float width,float height){
        // DrawTexture uses a top-left destination. Keep the rest of the
        // lettering in its normal bottom-left pixel matrix.
        var target=RenderTexture.active;
        GL.PushMatrix();
        try{
            GL.LoadPixelMatrix(0,target.width,target.height,0);
            var icon=new Rect(cx-width*.42f,target.height-cy-height*.29f,width*.33f,height*.58f);
            Graphics.DrawTexture(icon,atlas,bolt,0,0,0,0);
        }finally{
            GL.PopMatrix();
        }
        Print(font,amount.ToString(),cx+width*.18f,cy,width*.48f,height*.54f,
              new Color32(255,248,224,255));
    }

    // The short lines used in the narrow tome columns are a single paragraph
    // on a loose page. Wrap to measured ink width and reserve four normal rows.
    public static void Paragraph(Font font,string[] source,float x,float cy,float width,float height,
                                 float lineStep,Color32 pigment){
        var words=string.Join(" ",source).Split(' ');
        font.RequestCharactersInTexture("Hg "+string.Join(" ",source),GlyphSize,FontStyle.Normal);
        var metrics=Measure(font,"Hg");
        float scale=height/Mathf.Max(1,metrics.top-metrics.bottom);
        var rows=new System.Collections.Generic.List<string>();
        for(int attempt=0;attempt<6;attempt++){
            rows.Clear();
            string row="";
            foreach(var word in words){
                string next=row.Length==0?word:row+" "+word;
                if(row.Length>0&&Measure(font,next).Width*scale>width){
                    rows.Add(row);
                    row=word;
                }else row=next;
            }
            if(row.Length>0)rows.Add(row);
            if(rows.Count<=4||rows.Count*scale<=4*height/(metrics.top-metrics.bottom))break;
            scale*=.92f;
        }
        float fit=Mathf.Min(1f,4f/Mathf.Max(1,rows.Count),scale*(metrics.top-metrics.bottom)/height);
        PrintLines(font,rows.ToArray(),x,cy,width,height*fit,lineStep*fit,pigment,true);
    }

    // cy is the first row's centre. Each row shares one baseline offset and
    // scale, even if only one contains capitals or letters with descenders.
    public static void PrintLines(Font font,string[] lines,float cx,float cy,float width,float height,
                                  float lineStep,Color32 pigment,bool leftAlign=false){
        if(lines==null||lines.Length==0||width<=0||height<=0)return;
        font.RequestCharactersInTexture("Hg"+string.Concat(lines),GlyphSize,FontStyle.Normal);
        var reference=Measure(font,"Hg");
        float widest=0,top=reference.top,bottom=reference.bottom;
        var bounds=new Extents[lines.Length];
        for(int i=0;i<lines.Length;i++){
            var b=bounds[i]=Measure(font,lines[i]);
            if(!b.Visible)continue;
            widest=Mathf.Max(widest,b.Width);
            top=Mathf.Max(top,b.top);
            bottom=Mathf.Min(bottom,b.bottom);
        }
        if(widest<=0||!font.material.SetPass(0))return;
        float scale=Mathf.Min(width/widest,height/(top-bottom));
        float baseline=cy-(top+bottom)*scale*.5f;
        for(int i=0;i<lines.Length;i++){
            if(bounds[i].Visible)
                Draw(font,lines[i],bounds[i],cx,baseline-i*lineStep,scale,pigment,leftAlign);
        }
    }

    static void Draw(Font font,string text,Extents bounds,float cx,float baseline,
                     float scale,Color32 pigment,bool leftAlign){
        float x=cx-(leftAlign?bounds.left:(bounds.left+bounds.right)*.5f)*scale;
        Color ink=pigment;
        if(QualitySettings.activeColorSpace==ColorSpace.Linear)ink=ink.linear;
        float opacity=ink.a;
        GL.Begin(GL.QUADS);
        foreach(char ch in text){
            if(!font.GetCharacterInfo(ch,out var g,GlyphSize,FontStyle.Normal))continue;
            float x0=x+g.minX*scale,x1=x+g.maxX*scale;
            float y0=baseline+g.minY*scale,y1=baseline+g.maxY*scale;
            // A light variation in pressure lets the underlying fibres show.
            ink.a=opacity*(.94f+.01f*(ch%6));
            GL.Color(ink);
            Vertex(x0,y0,g.uvBottomLeft);
            Vertex(x0,y1,g.uvTopLeft);
            Vertex(x1,y1,g.uvTopRight);
            Vertex(x1,y0,g.uvBottomRight);
            x+=g.advance*scale;
        }
        GL.End();
    }

    static void Vertex(float x,float y,Vector2 uv){
        GL.TexCoord2(uv.x,uv.y);
        GL.Vertex3(x,y,0);
    }
}
