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
  if(Environment.GetCommandLineArgs().Contains("-tomeTest")){
   Application.runInBackground=true;
   StartCoroutine(Smoke());
  }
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
  for(int i=0;i<60&&!ui.Finished;i++){
   ui.testTap=new Vector2(42,571);
   yield return new WaitForSeconds(.1f);
   ui.testTap=new Vector2(323,470);
   yield return new WaitForSeconds(.1f);
   if(i==0){yield return new WaitForSeconds(.25f); ScreenCapture.CaptureScreenshot(Application.dataPath+"/../tome.png");yield return new WaitForSeconds(.2f);}
   ui.testTap=new Vector2(201,751);
   yield return new WaitForSeconds(.1f);
   ui.testTap=new Vector2(201,751);
   if(i==0){
    yield return new WaitForSeconds(.5f);
    ScreenCapture.CaptureScreenshot(Application.dataPath+"/../charge.png");
    yield return new WaitForSeconds(.52f);
    ScreenCapture.CaptureScreenshot(Application.dataPath+"/../attack.png");
    yield return new WaitForSeconds(1.4f);
    ScreenCapture.CaptureScreenshot(Application.dataPath+"/../result.png");
    yield return new WaitForSeconds(.3f);
   }else yield return new WaitForSeconds(2.5f);
   if(!ui.Finished)ui.testTap=new Vector2(201,751);
   yield return new WaitForSeconds(.2f);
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
 }
 void OnGUI(){
  if(ui==null)return;
  var safe=Screen.safeArea;
  float scale=Mathf.Min(safe.width/400,safe.height/800);
  if(scale<=0)return;
  GUI.matrix=Matrix4x4.TRS(new Vector3(safe.center.x-200*scale,Screen.height-safe.center.y-400*scale,0),Quaternion.identity,Vector3.one*scale);
  var e=Event.current;
  Vector2 tap=e.type==EventType.MouseUp&&e.button==0?e.mousePosition:new Vector2(-1,-1);
  ui.Draw(tap,scale);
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
   Slice("page1","pages",514,150,485,776);
   Slice("page2","pages",1011,150,514,776);
   for(int i=0;i<3;i++)Slice("open"+i,"open",42,19+i*501,939,477);
   images["card-back"]=Resources.Load<Texture2D>("card-back");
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
  protected override void Text(float x,float y,float w,float h,string text,int size,string colour,bool title=false){
   style.normal.textColor=Paint(colour);
   style.font=title?serif:body;style.fontStyle=FontStyle.Normal;
   style.fontSize=Math.Min(Mathf.CeilToInt(h),Mathf.RoundToInt(size*(title?1.11f:1.2f)));
   var content=new GUIContent(text);
   while(style.fontSize>9&&style.CalcSize(content).x>w-2)style.fontSize--;
   if(Paint(colour).grayscale>.53f){
    style.normal.textColor=new Color(.1f,.04f,.07f,.86f);
    GUI.Label(new Rect(x+.55f,y+1.15f,w,h),content,style);
    style.normal.textColor=Paint(colour);
   }
   GUI.Label(new Rect(x,y,w,h),content,style);
  }
  protected override void Picture(string asset,float x,float y,float w,float h){
   Rect r=new Rect(x,y,w,h);
   if(atlas.TryGetValue(asset,out var piece))GUI.DrawTextureWithTexCoords(r,piece.texture,piece.rect);
   else if(asset=="shadow"||asset=="glow"||asset=="arena"||asset=="logo")GUI.DrawTexture(r,images[asset]);
   else GUI.DrawTexture(r,images[asset],ScaleMode.ScaleAndCrop,true,0,Color.white,0,6);
  }
  public void Draw(Vector2 tap,float scale){
   if(style==null)style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,padding=new RectOffset(),richText=false,wordWrap=false,clipping=TextClipping.Overflow};
   if(Event.current.type!=EventType.Repaint&&Event.current.type!=EventType.MouseUp&&rename==null)return;
   if(rename==null&&Event.current.type==EventType.MouseUp&&tap.x<0)return;
   if(rename!=null)tap=new Vector2(-1,-1);
   if(testTap.x>=0){tap=testTap;testTap=new Vector2(-1,-1);}
   mouseX=Event.current.mousePosition.x;mouseY=Event.current.mousePosition.y;
   GUI.BeginGroup(new Rect(0,0,400,800));
   Frame(tap.x,tap.y,Time.unscaledTime);
   GUI.EndGroup();
   if(rename!=null){
    Box(0,0,400,800,"E5111021",0);
    var field=new GUIStyle(GUI.skin.textField){font=body,fontSize=23,alignment=TextAnchor.MiddleCenter};
    input=GUI.TextField(new Rect(24,151,352,60),input,22,field);
    var button=new GUIStyle(GUI.skin.button){font=serif,fontSize=21};
    if(GUI.Button(new Rect(24,230,165,55),"Cancel",button))rename=null;
    if(GUI.Button(new Rect(211,230,165,55),"Done",button)){rename?.Invoke(input);rename=null;}
   }
  }
 }
}
