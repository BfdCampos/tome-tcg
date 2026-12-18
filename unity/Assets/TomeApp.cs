using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Tome;

public sealed class TomeApp : MonoBehaviour {
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Boot(){
  new GameObject("Tome",typeof(TomeApp));
 }
 Board ui;
 void Start(){
  Application.targetFrameRate=60;
  if(Camera.main==null&&Camera.allCamerasCount==0)new GameObject("Main Camera",typeof(Camera));
  foreach(var cam in Camera.allCameras){
   cam.cullingMask=0;
   cam.clearFlags=CameraClearFlags.SolidColor;
   cam.backgroundColor=new Color32(16,16,29,255);
  }
  var audioSource=gameObject.AddComponent<AudioSource>();
  gameObject.AddComponent<AudioListener>();
  ui=new Board(audioSource);
  if(Environment.GetCommandLineArgs().Contains("-gallery"))StartCoroutine(Gallery());
  if(Environment.GetCommandLineArgs().Contains("-beamTest")){
   Application.runInBackground=true;
   StartCoroutine(BeamStudy());
  }else if(Environment.GetCommandLineArgs().Contains("-tomeTest")){
   Application.runInBackground=true;
   StartCoroutine(Smoke());
  }
 }
 // Render a reproducible comparison without changing the saved deck or its card definitions.
 System.Collections.IEnumerator BeamStudy(){
  yield return new WaitForSeconds(.45f);
  for(int i=0;i<2;i++){
   ui.StageBeamCheck(i==0?10:30,i==0?30:10);
   string prefix=Application.dataPath+"/../"+(i==0?"thin":"thick");
   yield return new WaitForSeconds(.45f);
   ScreenCapture.CaptureScreenshot(prefix+"-charge.png");
   yield return new WaitForSeconds(.62f);
   ScreenCapture.CaptureScreenshot(prefix+"-contact.png");
   yield return new WaitForSeconds(.4f);
   ScreenCapture.CaptureScreenshot(prefix+"-push.png");
   yield return new WaitForSeconds(.85f);
  }
  yield return new WaitForSeconds(.25f);
  Application.Quit();
 }
 System.Collections.IEnumerator Smoke(){
  yield return new WaitForSeconds(.45f);
  ScreenCapture.CaptureScreenshot(Application.dataPath+"/../home.png");
  yield return new WaitForSeconds(.3f);
  ui.testTap=new Vector2(160,562);
  yield return new WaitForSeconds(.3f);
  ScreenCapture.CaptureScreenshot(Application.dataPath+"/../open.png");
  yield return new WaitForSeconds(.3f);
  ui.testTap=new Vector2(200,752);
  yield return new WaitForSeconds(.4f);
  ScreenCapture.CaptureScreenshot(Application.dataPath+"/../field.png");
  yield return new WaitForSeconds(.4f);
  ui.testTap=new Vector2(313,372);
  yield return new WaitForSeconds(.5f);
  ScreenCapture.CaptureScreenshot(Application.dataPath+"/../quest.png");
  yield return new WaitForSeconds(.2f);
  ui.testTap=new Vector2(40,100);
  yield return new WaitForSeconds(.2f);
  for(int i=0;i<60&&!ui.Finished;i++){
   ui.testTap=new Vector2(75,712);
   yield return new WaitForSeconds(.1f);
   if(i==0){
    yield return new WaitForSeconds(.25f);
    ScreenCapture.CaptureScreenshot(Application.dataPath+"/../ready.png");
    yield return new WaitForSeconds(.2f);
   }
   ui.testTap=new Vector2(295,530);
   if(i==0){
    yield return new WaitForSeconds(.22f);
    ScreenCapture.CaptureScreenshot(Application.dataPath+"/../lifting.png");
   }
   yield return new WaitForSeconds(.43f);
   if(i==0){yield return new WaitForSeconds(.25f); ScreenCapture.CaptureScreenshot(Application.dataPath+"/../tome.png");yield return new WaitForSeconds(.2f);}
   ui.testTap=new Vector2(200,610);
   yield return new WaitForSeconds(.1f);
   ui.testTap=new Vector2(201,777);
   if(i==0){
    yield return new WaitForSeconds(.5f);
    ScreenCapture.CaptureScreenshot(Application.dataPath+"/../charge.png");
    yield return new WaitForSeconds(.52f);
    ScreenCapture.CaptureScreenshot(Application.dataPath+"/../attack.png");
    yield return new WaitForSeconds(.43f);
    ScreenCapture.CaptureScreenshot(Application.dataPath+"/../push.png");
    yield return new WaitForSeconds(.97f);
    ScreenCapture.CaptureScreenshot(Application.dataPath+"/../result.png");
    yield return new WaitForSeconds(.3f);
   }else yield return new WaitForSeconds(2.5f);
   if(!ui.Finished)ui.testTap=new Vector2(201,777);
   yield return new WaitForSeconds(.2f);
   if(i==2){ScreenCapture.CaptureScreenshot(Application.dataPath+"/../learned.png");yield return new WaitForSeconds(.15f);}
  }
  Debug.Log("Duel finished: "+ui.Finished);
  ScreenCapture.CaptureScreenshot(Application.dataPath+"/../finish.png");
  yield return new WaitForSeconds(.5f);
  Application.Quit();
 }
 System.Collections.IEnumerator Gallery(){
  yield return new WaitForSeconds(.5f);
  ScreenCapture.CaptureScreenshot(Application.dataPath+"/../title.png");
  yield return new WaitForSeconds(.3f);
  ui.testTap=new Vector2(160,562);
  yield return new WaitForSeconds(.4f);
  ScreenCapture.CaptureScreenshot(Application.dataPath+"/../deal.png");
  yield return new WaitForSeconds(.3f);
  ui.testTap=new Vector2(200,752);
  yield return new WaitForSeconds(.6f);
  ScreenCapture.CaptureScreenshot(Application.dataPath+"/../board.png");
  if(Environment.GetCommandLineArgs().Contains("-checkScale")){
   yield return new WaitForSeconds(.45f);
   Screen.SetResolution(456,989,FullScreenMode.Windowed);
   yield return new WaitForSeconds(.8f);
   ScreenCapture.CaptureScreenshot(Application.dataPath+"/../board-large.png");
  }
 }
 void OnGUI(){
  if(ui==null)return;
  var safe=Screen.safeArea;
  float scale=Mathf.Min(safe.width/400,safe.height/GameScreen.CanvasHeight);
  if(scale<=0)return;
  var e=Event.current;
  var original=GUI.matrix;
  var canvas=Matrix4x4.TRS(new Vector3(safe.center.x-200*scale,Screen.height-safe.center.y-GameScreen.CanvasHeight*.5f*scale,0),Quaternion.identity,Vector3.one*scale);
  Vector2 pointer=canvas.inverse.MultiplyPoint3x4(e.mousePosition);
  GUI.matrix=canvas;
  try{
   ui.Draw(e.type==EventType.MouseUp&&e.button==0?pointer:new Vector2(-1,-1),pointer);
  }finally{GUI.matrix=original;}
 }
 class Board:GameScreen {
  public Vector2 testTap=new Vector2(-1,-1);
  readonly WizardView heroView=new WizardView(true),pipView=new WizardView(false);
  protected override void Wizard(bool hero,float x,float y,float w,float h,float charge,float release,float hurt,int colour,out float tipX,out float tipY){
   (hero?heroView:pipView).Draw(new Rect(x,y,w,h),time,charge,release,hurt,colour,out tipX,out tipY);
  }
  protected override void Rotate(float degrees,float x,float y){
   var pivot=new Vector3(x,y,0);
   GUI.matrix=GUI.matrix*Matrix4x4.Translate(pivot)*Matrix4x4.Rotate(Quaternion.Euler(0,0,degrees))*Matrix4x4.Translate(-pivot);
  }
  static Texture2D Radial(bool light){
   var tex=new Texture2D(128,128,TextureFormat.RGBA32,false);
   for(int y=0;y<128;y++)for(int x=0;x<128;x++){
    float d=Mathf.Clamp01(1-new Vector2(x-63.5f,y-63.5f).magnitude/64);
    tex.SetPixel(x,y,light?new Color(1,.85f,.34f,d*d):new Color(.07f,.03f,.09f,.85f*d*d*(3-2*d)));
   }
   tex.Apply(false,true);return tex;
  }
  readonly Dictionary<string,(Texture2D texture,Rect rect)> atlas=new Dictionary<string,(Texture2D,Rect)>();
  void Slice(string name,string sheet,int x,int y,int w,int h){
   var t=images[sheet];
   // The atlas bounds are measured in source pixels, before Unity's texture import scaling.
   float sw=sheet=="open"?1024:sheet=="wizards"?1774:1536;
   float sh=sheet=="open"?1536:sheet=="wizards"?887:1024;
   atlas[name]=(t,new Rect(x/sw,1-(y+h)/sh,w/sw,h/sh));
  }
  // Cache a page only when it is shown. The text stays live when editing or switching colours.
  readonly Material pageMaterial=new Material(Resources.Load<Shader>("Design/SpellPage"));
  readonly Dictionary<(string,int),RenderTexture> pages=new Dictionary<(string,int),RenderTexture>();
  static readonly Vector4[] ribbons={
   new Vector4(.810f,.066f,0,0),new Vector4(.798f,.069f,1,0),new Vector4(.797f,.066f,2,0)
  };
  protected override void SpellPage(string art,int colour,float x,float y,float w,float h){
   if(Event.current.type!=EventType.Repaint)return;
   bool fanned=w<=102;
   var key=(art,colour+(fanned?3:0));
   if(!pages.TryGetValue(key,out var page)){
    page=new RenderTexture(288,416,0,RenderTextureFormat.ARGB32){
     useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear
    };
    pages.Add(key,page);
   }
   if(!page.IsCreated()){
    var sheet=atlas["page"+colour];
    var uv=sheet.rect;
    pageMaterial.SetTexture("_Pages",sheet.texture);
    pageMaterial.SetVector("_Region",new Vector4(uv.x,uv.y,uv.width,uv.height));
    pageMaterial.SetVector("_Ribbon",ribbons[colour]);
    pageMaterial.SetFloat("_Fan",fanned?1:0);
    var previous=RenderTexture.active;
    Graphics.Blit(images[art],page,pageMaterial);
    RenderTexture.active=previous;
   }
   GUI.DrawTexture(new Rect(x,y,w,h),page);
  }
  // A projective texture pass keeps the far edge of a resting cover narrower.
  // Cache the finite set of pitch angles instead of redrawing each cover each frame.
  readonly Material coverMaterial=new Material(Resources.Load<Shader>("Design/Cover"));
  readonly RenderTexture[,,] covers=new RenderTexture[3,9,2];
  readonly int[,,] coverNumbers=new int[3,9,2];
  protected override void TiltedTome(int colour,float cx,float cy,float w,float h,float tilt){
   EngravedTome(colour,cx,cy,w,h,tilt,-1);
  }
  protected override void EngravedTome(int colour,float cx,float cy,float w,float h,float tilt,int count){
   if(Event.current.type!=EventType.Repaint)return;
   int pitch=Mathf.RoundToInt(Mathf.Clamp01(tilt)*8);
   // Keep two cached impressions per cover for the two sides of the field.
   int slot=coverNumbers[colour,pitch,0]==count?0:coverNumbers[colour,pitch,1]==count?1:cy<120?0:1;
   var cover=covers[colour,pitch,slot];
   if(!cover)cover=covers[colour,pitch,slot]=new RenderTexture(256,288,0,RenderTextureFormat.ARGB32){
    useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear
   };
   if(!cover.IsCreated()||coverNumbers[colour,pitch,slot]!=count){
    coverNumbers[colour,pitch,slot]=count;
    coverMaterial.SetTexture("_Digits",images["Numerals"]);
    coverMaterial.SetFloat("_Count",count);
    var piece=atlas["tome"+colour];
    var uv=piece.rect;
    coverMaterial.SetVector("_Region",new Vector4(uv.x,uv.y,uv.width,uv.height));
    coverMaterial.SetFloat("_Pitch",pitch/8f);
    var previous=RenderTexture.active;
    Graphics.Blit(piece.texture,cover,coverMaterial);
    RenderTexture.active=previous;
   }
   GUI.DrawTexture(new Rect(cx-w*.5f,cy-h*.5f,w,h),cover);
  }
  readonly Material tableMaterial=new Material(Resources.Load<Shader>("Design/Table"));
  readonly Dictionary<int,RenderTexture> surfaces=new Dictionary<int,RenderTexture>();
  void TablePiece(Rect bounds,int id,Vector4 shape){
   if(Event.current.type!=EventType.Repaint)return;
   if(!surfaces.TryGetValue(id,out var rt)){
    rt=new RenderTexture(id<4?256:448,id<4?224:320,0,RenderTextureFormat.ARGB32){
     useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear
    };
    surfaces.Add(id,rt);
   }
   if(!rt.IsCreated()){
    var piece=atlas["scroll"];
    var uv=piece.rect;
    tableMaterial.SetVector("_Region",new Vector4(uv.x,uv.y,uv.width,uv.height));
    tableMaterial.SetVector("_Shape",shape);
    var previous=RenderTexture.active;
    Graphics.Blit(piece.texture,rt,tableMaterial);
    RenderTexture.active=previous;
   }
   GUI.DrawTexture(bounds,rt);
  }
  protected override void TomeSocket(bool own,float cx,float cy,float w,float h,bool selected){
   var r=new Rect(cx-w*.80f,cy-h*.78f,w*1.6f,h*1.56f);
   TablePiece(r,(own?2:0)+(selected?1:0),new Vector4(0,0,selected?1:0,own?1:0));
  }
  protected override void ScrollPaper(float cx,float cy,float width,float height,float tilt){
   int pitch=Mathf.RoundToInt(Mathf.Clamp(tilt,-1,1)*4);
   if(pitch==0){base.ScrollPaper(cx,cy,width,height,0);return;}
   var r=new Rect(cx-width*.5f,cy-height*.5f,width,height);
   TablePiece(r,8+pitch,new Vector4(1,pitch/4f,0,0));
  }
  Font serif,body;
  const string Key="library-v1";
  Dictionary<string,Texture2D> images=new Dictionary<string,Texture2D>();
  Dictionary<string,Color> palette=new Dictionary<string,Color>();
  GUIStyle style;
  AudioSource source;
  DuelAudio duelAudio;
  protected override void PlayClash(int outcome,int colour,bool blocked){
   if(!muted)duelAudio.Play(outcome,colour,blocked);
  }
  AudioClip[] sounds=new AudioClip[3];
  Action<string> rename;
  string input;
  public Board(AudioSource audio){
   source=audio;duelAudio=new DuelAudio(source);
   if(PlayerPrefs.HasKey(Key))lib=JsonUtility.FromJson<Library>(PlayerPrefs.GetString(Key));
   foreach(var tex in Resources.LoadAll<Texture2D>("cards"))images.Add(tex.name,tex);
   artwork=images.Keys.OrderBy(x=>x,StringComparer.Ordinal).ToArray();
   foreach(var tex in Resources.LoadAll<Texture2D>("Design"))images[tex.name]=tex;
   serif=Resources.Load<Font>("Design/Almendra-Bold");
   body=Resources.Load<Font>("Design/CrimsonText-SemiBold");
   images["glow"]=Radial(true);images["shadow"]=Radial(false);
   for(int i=0;i<2;i++){
    int row=i*512;
    Slice("heart"+i,"status",20,row+28,510,468);
    Slice("bolt"+i,"status",603,row+4,382,500);
    Slice("shield"+i,"status",1068,row+5,430,496);
   }
   Slice("tome0","equipment",60,6,440,504);
   Slice("tome1","equipment",543,6,445,504);
   Slice("tome2","equipment",1024,6,455,504);
   Slice("scroll","equipment",10,511,649,501);
   Slice("dark","equipment",660,512,875,232);
   Slice("gold","equipment",660,745,875,240);
   Slice("hero","wizards",0,0,860,854);
   Slice("pip","wizards",878,93,896,760);
   Slice("page0","pages",13,150,494,776);
   Slice("slip","pages",13,580,494,191);
   Slice("page1","pages",514,150,485,776);
   Slice("page2","pages",1011,150,514,776);
   for(int i=0;i<3;i++){
    Slice("open"+i,"open",42,19+i*501,939,477);
    Slice("leafL"+i,"open",42,19+i*501,470,477);
    Slice("leafR"+i,"open",512,19+i*501,469,477);
   }

   for(int k=0;k<3;k++){
    var samples=new float[k==0?4400:24000];
    for(int i=0;i<samples.Length;i++){
     float t=i/44100f,phase=6.283185f*t*(k==0?740:k==1?195:392);
     samples[i]=.14f*Mathf.Exp(-t*(k==0?38:7))*(Mathf.Sin(phase)+.45f*Mathf.Sin(phase*1.5f)+.2f*Mathf.Sin(phase*2));
    }
    sounds[k]=AudioClip.Create("Bell",samples.Length,1,44100,false);
    sounds[k].SetData(samples,0);
   }
  }
  protected override void Sound(int note){if(!muted)source.PlayOneShot(sounds[note]);}
  protected override void Save(Library data){
   PlayerPrefs.SetString(Key,JsonUtility.ToJson(data));PlayerPrefs.Save();
  }
  protected override void Rename(string value,Action<string> apply){input=value;rename=apply;}
  Color Paint(string s){
   if(!palette.TryGetValue(s,out var c)){
    ColorUtility.TryParseHtmlString("#"+(s.Length==8?s.Substring(2)+s.Substring(0,2):s),out c);palette.Add(s,c);
   }
   return c;
  }
  protected override void Box(float x,float y,float w,float h,string colour,float radius=10){
   GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Paint(colour),0,Mathf.Min(radius,w/2,h/2));
  }
  protected override void PileNumber(int x,int y,int count,float alpha){
   Color old=GUI.color;
   GUI.color=new Color(1,1,1,alpha);
   if(count==0)Box(x+7,y+14,32,36,Paper,8);
   base.PileNumber(x,y,count,alpha);
   GUI.color=old;
  }
  protected override void PageLine(float x,float y,float w,float h,string text,int size,string colour,bool title=false){
   style.alignment=TextAnchor.MiddleLeft;
   Text(x,y,w,h,text,size,colour,title);
   style.alignment=TextAnchor.MiddleCenter;
  }
  protected override void Text(float x,float y,float w,float h,string text,int size,string colour,bool title=false){
   // Rasterize the font in physical pixels, independent of the logical board size.
   var transform=GUI.matrix;
   float px=Mathf.Sqrt(transform.m00*transform.m00+transform.m10*transform.m10);
   GUI.matrix=transform*Matrix4x4.Scale(new Vector3(1/px,1/px,1));
   x=Mathf.Round(x*px);y=Mathf.Round(y*px);w*=px;h*=px;
   style.normal.textColor=Paint(colour);
   style.font=title?serif:body;style.fontStyle=FontStyle.Normal;
   style.fontSize=Math.Min(Mathf.CeilToInt(h),Mathf.RoundToInt(size*px*(title?1.11f:1.2f)));
   var content=new GUIContent(text);
   while(style.fontSize>Math.Max(5,5*px)&&style.CalcSize(content).x>w-2)style.fontSize--;
   if(Paint(colour).grayscale>.53f){
    style.normal.textColor=new Color(.1f,.04f,.07f,.86f);
    GUI.Label(new Rect(x+.55f,y+1.15f,w,h),content,style);
    style.normal.textColor=Paint(colour);
   }
   GUI.Label(new Rect(x,y,w,h),content,style);
   GUI.matrix=transform;
  }
  protected override void Picture(string asset,float x,float y,float w,float h){
   Rect r=new Rect(x,y,w,h);
   if(atlas.TryGetValue(asset,out var piece))GUI.DrawTextureWithTexCoords(r,piece.texture,piece.rect);
   else if(asset=="stack"||asset=="shadow"||asset=="glow"||asset=="arena"||asset=="playmat"||asset=="logo")GUI.DrawTexture(r,images[asset]);
   else GUI.DrawTexture(r,images[asset],ScaleMode.ScaleAndCrop,true,0,Color.white,0,6);
  }
  readonly Material rayMaterial=new Material(Resources.Load<Shader>("Design/Ray"));
  readonly RenderTexture[] rays=new RenderTexture[3];
  static readonly string[] edges={"F02C08","069E45","0643E9"},cores={"FFB11A","8BFF35","1EDFFF"};
  protected override void Beam(float x1,float y1,float x2,float y2,int colour,float intensity){
   if(Event.current.type!=EventType.Repaint||intensity<=.01f)return;
   float dx=x2-x1,dy=y2-y1,length=Mathf.Sqrt(dx*dx+dy*dy);
   if(length<.25f)return;
   if(!rays[colour])rays[colour]=new RenderTexture(384,96,0,RenderTextureFormat.ARGB32);
   rayMaterial.SetColor("_Edge",Paint(edges[colour]));
   rayMaterial.SetColor("_Light",Paint(cores[colour]));
   rayMaterial.SetFloat("_Phase",time);
   var previous=RenderTexture.active;
   Graphics.Blit(Texture2D.whiteTexture,rays[colour],rayMaterial);
   RenderTexture.active=previous;
   var transform=GUI.matrix;
   Rotate(Mathf.Atan2(dy,dx)*Mathf.Rad2Deg,x1,y1);
   GUI.DrawTexture(new Rect(x1-2,y1-19*intensity,length+4,38*intensity),rays[colour]);
   GUI.matrix=transform;
  }
  readonly Material skyMaterial=new Material(Resources.Load<Shader>("Design/Sky"));
  RenderTexture sky;
  float skyFrame=-1;
  void DrawSky(){
   if(Event.current.type!=EventType.Repaint)return;
   if(!sky)sky=new RenderTexture(768,1665,0,RenderTextureFormat.ARGB32);
   if(!sky.IsCreated()||Time.unscaledTime-skyFrame>=1/30f){
    skyFrame=Time.unscaledTime;
    skyMaterial.SetFloat("_Moment",skyFrame);
    var previous=RenderTexture.active;
    Graphics.Blit(images["playmat"],sky,skyMaterial);
    RenderTexture.active=previous;
   }
   GUI.DrawTexture(new Rect(0,0,400,CanvasHeight),sky);
  }
  public void Draw(Vector2 tap,Vector2 pointer){
   var e=Event.current;
   float py=pointer.y-Inset;
   if(e.type==EventType.MouseDown&&e.button==0){
    pointerDown=true;
    if(rename==null)Grab(pointer.x,py);
   }
   if(e.type==EventType.MouseDrag&&pointerDown)DragTo(pointer.x,py);
   if(e.type==EventType.MouseLeaveWindow||!Application.isFocused||
      (e.type==EventType.KeyDown&&e.keyCode==KeyCode.Escape)||
      (e.type==EventType.MouseDown&&e.button==1)){
    pointerDown=false;CancelDrag();
   }
   if(e.rawType==EventType.MouseUp&&e.button==0){
    bool pressed=pointerDown;
    pointerDown=false;
    if(!pressed||Drop(pointer.x,py)){e.Use();return;}
   }
   if(style==null)style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,padding=new RectOffset(),richText=false,wordWrap=false,clipping=TextClipping.Overflow};
   if(Event.current.type!=EventType.Repaint&&Event.current.type!=EventType.MouseUp&&rename==null)return;
   if(rename==null&&Event.current.type==EventType.MouseUp&&tap.x<0)return;
   if(rename!=null)tap=new Vector2(-1,-1);
   tap.y-=Inset;
   if(testTap.x>=0){tap=testTap;testTap=new Vector2(-1,-1);}
   mouseX=pointer.x;mouseY=pointer.y-Inset;
   if(Background=="sky")DrawSky();else Picture(Background,0,0,400,CanvasHeight);
   // A logical GUI group would clip physical-pixel text on larger windows.
   GUI.matrix*=Matrix4x4.Translate(Vector3.up*Inset);
   Frame(tap.x,tap.y,Time.unscaledTime);
   if(rename!=null){
    Box(0,-Inset,400,CanvasHeight,"E5111021",0);
    var field=new GUIStyle(GUI.skin.textField){font=body,fontSize=23,alignment=TextAnchor.MiddleCenter};
    input=GUI.TextField(new Rect(24,151,352,60),input,22,field);
    var button=new GUIStyle(GUI.skin.button){font=serif,fontSize=21};
    if(GUI.Button(new Rect(24,230,165,55),"Cancel",button))rename=null;
    if(GUI.Button(new Rect(211,230,165,55),"Done",button)){rename?.Invoke(input);rename=null;}
   }
  }
 }
}

namespace Tome {
 public abstract partial class GameScreen {
  internal void StageBeamCheck(int a,int b){
   game=new Match(new Library(),43);
   me.power=a;pip.power=b;
   play=new Move{colour=0};
   enemy=new Move{colour=1};
   time=Time.unscaledTime;
   Clash();
  }
 }
}
