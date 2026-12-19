using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Tome;

public sealed partial class TomeApp : MonoBehaviour {
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Boot(){
  new GameObject("Tome",typeof(TomeApp));
 }
 Board ui;
 void OnDestroy()=>ui?.DisposeMenu();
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
  ui.checkPointer=new Vector2(-1,-1);
  yield return new WaitForSeconds(.45f);
  ScreenCapture.CaptureScreenshot(Application.dataPath+"/../home.png");
  yield return new WaitForSeconds(.3f);
  ui.testTap=new Vector2(160,562);
  yield return new WaitForSeconds(2.50f);
  ScreenCapture.CaptureScreenshot(Application.dataPath+"/../open.png");
  yield return new WaitForSeconds(.3f);
  ui.testTap=new Vector2(200,752);
  yield return new WaitForSeconds(1.32f);
  ScreenCapture.CaptureScreenshot(Application.dataPath+"/../field.png");
  yield return new WaitForSeconds(.4f);
  ui.testTap=new Vector2(313,372+GameScreen.PlayerDrop);
  yield return new WaitForSeconds(.79f);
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
   ui.testTap=new Vector2(320,530+GameScreen.PlayerDrop);
   if(i==0){
    yield return new WaitForSeconds(.22f);
    ScreenCapture.CaptureScreenshot(Application.dataPath+"/../lifting.png");
   }
   yield return new WaitForSeconds(.43f);
   if(i==0){yield return new WaitForSeconds(.25f); ScreenCapture.CaptureScreenshot(Application.dataPath+"/../tome.png");yield return new WaitForSeconds(.2f);}
   ui.testTap=new Vector2(200,610);
   yield return new WaitForSeconds(.1f);
   ui.testTap=new Vector2(201,807);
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
   if(!ui.Finished&&i==0)yield return new WaitForSeconds(2.3f);
   else if(!ui.Finished)ui.testTap=new Vector2(201,807);
   yield return new WaitForSeconds(.2f);
   if(i==2){ScreenCapture.CaptureScreenshot(Application.dataPath+"/../learned.png");yield return new WaitForSeconds(.15f);}
  }
  Debug.Log("Duel finished: "+ui.Finished);
  ScreenCapture.CaptureScreenshot(Application.dataPath+"/../finish.png");
  yield return new WaitForSeconds(.5f);
  Application.Quit();
 }
 System.Collections.IEnumerator Gallery(){
  bool run=Application.runInBackground;
  Application.runInBackground=true;
  ui.checkPointer=new Vector2(-1,-1);
  yield return new WaitForSeconds(.5f);
  ScreenCapture.CaptureScreenshot(Application.dataPath+"/../title.png");
  yield return new WaitForSeconds(.3f);
  if(Environment.GetCommandLineArgs().Contains("-gridCheck")){
   ui.testTap=new Vector2(89,640);
   yield return new WaitForSeconds(.52f);
   ScreenCapture.CaptureScreenshot(Application.dataPath+"/../grid.png");
   yield return new WaitForSeconds(.2f);
   ui.LibraryWheel(1.45f);
   yield return new WaitForSeconds(.78f);
   ScreenCapture.CaptureScreenshot(Application.dataPath+"/../scrolled.png");
   yield return new WaitForSeconds(.2f);
   ui.testTap=new Vector2(43,36);
   yield return new WaitForSeconds(.32f);
  }
  if(Environment.GetCommandLineArgs().Contains("-sleeveCheck")){
   foreach(var p in new[]{new Vector2(89,640),new Vector2(357,34),new Vector2(43,36),new Vector2(43,36)}){
    ui.testTap=p;
    yield return new WaitForSeconds(.33f);
    if(p.x==357)ScreenCapture.CaptureScreenshot(Application.dataPath+"/../sleeves.png");
    yield return new WaitForSeconds(.15f);
   }
  }
  ui.testTap=new Vector2(160,562);
  yield return new WaitUntil(()=>ui.testTap.x<0);
  float opening=Time.unscaledTime;
  foreach(int ms in new[]{360,915,1090,1360,1560,1890,2340}){
   while(Time.unscaledTime-opening<ms/1000f)yield return null;
   ScreenCapture.CaptureScreenshot(Application.dataPath+"/../deal-"+ms+".png");
  }
  yield return new WaitForSeconds(.22f);
  ScreenCapture.CaptureScreenshot(Application.dataPath+"/../deal.png");
  yield return new WaitForSeconds(.3f);
  if(Environment.GetCommandLineArgs().Contains("-dealCheck")){
   ui.testTap=new Vector2(317,101);
   yield return new WaitForSeconds(.22f);
   ScreenCapture.CaptureScreenshot(Application.dataPath+"/../scroll-swap.png");
   yield return new WaitForSeconds(.32f);
   ui.testTap=new Vector2(75,575);
   yield return new WaitForSeconds(.32f);
   ScreenCapture.CaptureScreenshot(Application.dataPath+"/../redraw.png");
   yield return new WaitForSeconds(.25f);
  }
  ui.testTap=new Vector2(200,752);
  yield return new WaitForSeconds(.35f);
  ScreenCapture.CaptureScreenshot(Application.dataPath+"/../fourth.png");
  yield return new WaitForSeconds(1.05f);
  ScreenCapture.CaptureScreenshot(Application.dataPath+"/../board.png");
  if(Environment.GetCommandLineArgs().Contains("-dealCheck")){
   ui.checkPointer=new Vector2(80,560);
   yield return new WaitForSeconds(.62f);
   ui.checkPointer=new Vector2(200,610);
   yield return new WaitForSeconds(.25f);
   ScreenCapture.CaptureScreenshot(Application.dataPath+"/../hover-empty.png");
   yield return new WaitForSeconds(.23f);
   ui.checkPointer=new Vector2(-1,-1);
   yield return new WaitForSeconds(.36f);
  }
  if(Environment.GetCommandLineArgs().Contains("-galeCheck")){
   yield return new WaitForSeconds(.2f);
   ui.GaleSample();
   try{
    yield return new WaitForSeconds(2.78f);
    ScreenCapture.CaptureScreenshot(Application.dataPath+"/../gale.png");
    yield return new WaitForSeconds(.3f);
    ui.testTap=new Vector2(200,818);
    yield return new WaitForSeconds(.24f);
    ScreenCapture.CaptureScreenshot(Application.dataPath+"/../gale-return.png");
    yield return new WaitForSeconds(.36f);
    ScreenCapture.CaptureScreenshot(Application.dataPath+"/../returned.png");
    yield return new WaitForSeconds(.25f);
   }finally{ui.EndAwardSample();}
  }
  if(Environment.GetCommandLineArgs().Contains("-finaleCheck")){
   yield return new WaitForSeconds(.23f);
   foreach(int outcome in new[]{1,0,-1}){
    ui.FinaleSample(outcome);
    try{
     float start=Time.unscaledTime;
     string label=outcome>0?"victory":outcome<0?"defeat":"draw";
     foreach(int ms in new[]{540,1010,1630,2250,2470,2930}){
      while(Time.unscaledTime-start<ms/1000f)yield return null;
      ScreenCapture.CaptureScreenshot(Application.dataPath+"/../"+label+"-"+ms+".png");
     }
     yield return new WaitForSeconds(.29f);
    }finally{ui.EndAwardSample();}
   }
  }
  if(Environment.GetCommandLineArgs().Contains("-castCheck")){
   yield return new WaitForSeconds(.24f);
   ui.ChoiceSample();
   try{
    for(int school=0;school<3;school++){
     ui.CastSample(school,false);
     yield return new WaitForSeconds(.33f);
     if(school==0)ScreenCapture.CaptureScreenshot(Application.dataPath+"/../cast-neutral.png");
     yield return new WaitForSeconds(.2f);
     ui.checkPointer=new Vector2(200,818);
     yield return new WaitForSeconds(.54f);
     ScreenCapture.CaptureScreenshot(Application.dataPath+"/../cast-"+school+".png");
     ui.CastSample(school,true);
     yield return new WaitForSeconds(.63f);
     ScreenCapture.CaptureScreenshot(Application.dataPath+"/../held-"+school+".png");
     yield return new WaitForSeconds(.14f);
     ui.checkPointer=new Vector2(-1,-1);
    }
   }finally{ui.CastSample(-1,false);ui.EndAwardSample();}
  }
  if(Environment.GetCommandLineArgs().Contains("-leafCheck")){
   yield return new WaitForSeconds(.2f);
   ui.checkPointer=new Vector2(201,6);
   yield return new WaitForSeconds(.33f);
   ScreenCapture.CaptureScreenshot(Application.dataPath+"/../hand-count.png");
   yield return new WaitForSeconds(.23f);
   ui.LeafSample();
   try{
    ui.checkPointer=new Vector2(-1,-1);
    ui.testTap=new Vector2(80,560);
    yield return new WaitForSeconds(.8f);
    ScreenCapture.CaptureScreenshot(Application.dataPath+"/../leaves.png");
    yield return new WaitForSeconds(.24f);
    ui.checkPointer=new Vector2(355,245);
    yield return new WaitForSeconds(.25f);
    ScreenCapture.CaptureScreenshot(Application.dataPath+"/../curl.png");
    yield return new WaitForSeconds(.2f);
    ui.testTap=ui.checkPointer.Value;
    yield return new WaitUntil(()=>ui.testTap.x<0);
    float flip=Time.unscaledTime;
    foreach(int ms in new[]{144,226,285,570}){
     while(Time.unscaledTime-flip<ms/1000f)yield return null;
     ScreenCapture.CaptureScreenshot(Application.dataPath+"/../flip-"+ms+".png");
    }
    yield return new WaitForSeconds(.22f);
   }finally{ui.checkPointer=new Vector2(-1,-1);ui.EndAwardSample();}
  }
  if(Environment.GetCommandLineArgs().Contains("-choiceCheck")){
   yield return new WaitForSeconds(.3f);
   ui.ChoiceSample();
   try{
    foreach(var p in new (int x,int y,string file,float wait)[]{
     (65,728,"prepared",.32f),(80,560,"options",.55f),(-1,0,"hover",.26f),
     (110,394,"selected",.53f),(80,560,null,.52f),
     (200,610,"basic",.53f),(200,818,"binding",.28f),(-2,0,"unarmed",2.10f)
    }){
     ui.checkPointer=p.x<0?new Vector2(110,394):new Vector2(-1,-1);
     ui.testTap=new Vector2(p.x,p.y);
     yield return new WaitForSeconds(p.wait);
     if(p.file!=null)ScreenCapture.CaptureScreenshot(Application.dataPath+"/../"+p.file+".png");
     yield return new WaitForSeconds(.17f);
    }
   }finally{ui.EndAwardSample();}
  }
  if(Environment.GetCommandLineArgs().Contains("-dropCheck")){
   yield return new WaitForSeconds(.25f);
   int school=ui.BeginDropSample();
   int x=80+120*school;
   yield return new WaitForSeconds(.4f);
   ui.Drop(x,530+GameScreen.PlayerDrop);
   yield return new WaitForSeconds(.58f);
   ScreenCapture.CaptureScreenshot(Application.dataPath+"/../queued.png");
   yield return new WaitForSeconds(.3f);
   ui.testTap=new Vector2(x,582+GameScreen.PlayerDrop);
   yield return new WaitForSeconds(.16f);
   ScreenCapture.CaptureScreenshot(Application.dataPath+"/../returning.png");
   yield return new WaitForSeconds(.32f);
   ScreenCapture.CaptureScreenshot(Application.dataPath+"/../restored.png");
  }
  if(Environment.GetCommandLineArgs().Contains("-awardCheck")){
   yield return new WaitForSeconds(.3f);
   ui.AwardSample(Environment.GetCommandLineArgs().Contains("-bothAwards"));
   try{
    yield return new WaitForSeconds(1.04f);
    ScreenCapture.CaptureScreenshot(Application.dataPath+"/../versus.png");
    yield return new WaitForSeconds(1.45f);
    ScreenCapture.CaptureScreenshot(Application.dataPath+"/../recap.png");
    yield return new WaitForSeconds(.22f);
    ui.testTap=new Vector2(200,818);
    yield return new WaitUntil(()=>ui.testTap.x<0);
    float began=Time.unscaledTime;
    foreach(int ms in new[]{290,520,820,1100,1290,1450,1780,1920,2080,2350,2670}){
     while(Time.unscaledTime-began<ms/1000f)yield return null;
     ScreenCapture.CaptureScreenshot(Application.dataPath+"/../award-"+ms+".png");
    }
    yield return new WaitForSeconds(.2f);
   }finally{ui.EndAwardSample();}
  }
  if(Environment.GetCommandLineArgs().Contains("-journalCheck")){
   yield return new WaitForSeconds(.3f);
   ui.SeedJournal();
   try{
    foreach(var step in new (int x,int y,string file)[]{
     (354,42,"pause"),(200,565,"journal"),(300,760,"older"),
     (200,386,"entry"),(55,45,null),(55,45,null),(200,334,null)
    }){
     ui.testTap=new Vector2(step.x,step.y);
     yield return new WaitForSeconds(.48f);
     if(step.file!=null)ScreenCapture.CaptureScreenshot(Application.dataPath+"/../"+step.file+".png");
     yield return new WaitForSeconds(.12f);
    }
   }finally{ui.EndJournalSample();}
  }
  if(Environment.GetCommandLineArgs().Contains("-barCheck")){
   yield return new WaitForSeconds(.3f);
   ui.altBars=true;
   yield return new WaitForSeconds(.5f);
   ScreenCapture.CaptureScreenshot(Application.dataPath+"/../alternate.png");
   yield return new WaitForSeconds(.25f);
   ui.altBars=false;
  }
  if(Environment.GetCommandLineArgs().Contains("-paperCheck")){
   yield return new WaitForSeconds(.3f);
   ui.checkPointer=new Vector2(313,372+GameScreen.PlayerDrop);
   yield return new WaitForSeconds(.45f);
   ScreenCapture.CaptureScreenshot(Application.dataPath+"/../unroll.png");
   yield return new WaitForSeconds(.2f);
   ui.testTap=ui.checkPointer.Value;
   yield return new WaitForSeconds(.28f);
   ScreenCapture.CaptureScreenshot(Application.dataPath+"/../rolled.png");
   yield return new WaitForSeconds(.21f);
   ScreenCapture.CaptureScreenshot(Application.dataPath+"/../feeding.png");
   yield return new WaitForSeconds(.3f);
   ScreenCapture.CaptureScreenshot(Application.dataPath+"/../detailed.png");
   yield return new WaitForSeconds(.2f);
   int oldStep=ui.QuestSample(1);
   try{
    for(int step=1;step<=2;step++){
     ui.QuestSample(step);
     yield return new WaitForSeconds(.25f);
     ScreenCapture.CaptureScreenshot(Application.dataPath+"/../step-"+step+".png");
     yield return new WaitForSeconds(.18f);
    }
   }finally{ui.QuestSample(oldStep);}
   ui.checkPointer=new Vector2(-1,-1);
   ui.testTap=new Vector2(40,100);
   yield return new WaitForSeconds(.4f);
   for(int c=0;c<3;c++){
    Card original=ui.DragSample(c);
    yield return new WaitForSeconds(.58f);
    ScreenCapture.CaptureScreenshot(Application.dataPath+"/../drag-"+c+".png");
    yield return new WaitForSeconds(.18f);
    ui.DragSample(c,original);
   }
  }
  if(Environment.GetCommandLineArgs().Contains("-bookmarkCheck")){
   yield return new WaitForSeconds(.3f);
   ui.checkBookmarks=true;
   yield return new WaitForSeconds(.5f);
   ScreenCapture.CaptureScreenshot(Application.dataPath+"/../bookmarks.png");
   yield return new WaitForSeconds(.25f);
   ui.checkBookmarks=false;
  }
  if(Environment.GetCommandLineArgs().Contains("-greenCheck")){
   foreach(int y in new[]{61,530+GameScreen.PlayerDrop})
    yield return StudyOpening(200,y,"leaves-"+y,new[]{110,310,490});
  }
  if(Environment.GetCommandLineArgs().Contains("-elementCheck")){
   foreach(int x in new[]{80,320})
    yield return StudyOpening(x,530+GameScreen.PlayerDrop,x==80?"flame":"splash",new[]{160,245,320,490,650});
  }
  if(Environment.GetCommandLineArgs().Contains("-checkScale")){
   yield return new WaitForSeconds(.45f);
   Screen.SetResolution(456,989,FullScreenMode.Windowed);
   yield return new WaitForSeconds(.8f);
   ScreenCapture.CaptureScreenshot(Application.dataPath+"/../board-large.png");
  }
  ui.checkPointer=null;
  Application.runInBackground=run;
 }
 System.Collections.IEnumerator StudyOpening(int x,int y,string name,int[] samples){
  yield return new WaitForSeconds(.35f);
  ui.testTap=new Vector2(x,y);
  yield return new WaitUntil(()=>ui.testTap.x<0);
  float began=Time.unscaledTime;
  foreach(int ms in samples){
   while(Time.unscaledTime-began<ms/1000f)yield return null;
   ScreenCapture.CaptureScreenshot(Application.dataPath+"/../"+name+"-"+ms+".png");
  }
  yield return new WaitForSeconds(.45f);
  ui.testTap=new Vector2(40,100);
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
 partial class Board:GameScreen {
  public bool checkBookmarks;
  public Vector2? checkPointer;
  public Vector2 testTap=new Vector2(-1,-1);
  readonly WizardView heroView=new WizardView(true),pipView=new WizardView(false);
  protected override void Wizard(bool hero,float x,float y,float w,float h,float charge,float release,float hurt,int colour,out float tipX,out float tipY){
   (hero?heroView:pipView).Draw(new Rect(x,y,w,h),time,charge,release,hurt,colour,out tipX,out tipY,
                                FinaleAge,hero?MatchOutcome:-MatchOutcome,TitlePose);
  }
  protected override void TomeLeaf(float x,float y,float size,float angle,float tilt){
   if(Event.current.type!=EventType.Repaint)return;
   var transform=GUI.matrix;
   var tint=GUI.color;
   float height=size*.5625f*Mathf.Sqrt(1-.87f*tilt*tilt);
   float light=.5f+tilt*.5f;
   GUI.color=tint*new Color(.72f+.28f*light,.93f+.07f*light,.81f+.19f*light,1);
   Rotate(angle,x,y);
   GUI.DrawTexture(new Rect(x-size*.5f,y-height*.5f,size,height),images["TomeLeaf"]);
   GUI.matrix=transform;
   GUI.color=tint;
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
  // Include every printed detail in the key. A changed card invalidates its own
  // face without reprinting the whole deck or allocating during a hover.
  readonly Material pageMaterial=new Material(Resources.Load<Shader>("Design/SpellPage"));
  readonly Dictionary<(string,int,int,string,int,int,int,int),RenderTexture> pages=new();
  readonly Material infusionMaterial=new Material(Resources.Load<Shader>("Design/PageInfusion"));
  RenderTexture infusedPage;
  protected override void SpellPage(string art,int colour,int mask,float x,float y,float w,float h){
   DrawPage(art,colour,mask,null,-1,null,x,y,w,h);
  }
  protected override void PrintedPage(Card card,int effect,string[] rules,float x,float y,float w,float h){
   DrawPage(card.art,card.FirstColour,card.BookmarkMask,card,effect,rules,x,y,w,h);
  }
  TurningLeaf turningLeaf;
  protected override void TurningPage(Card front,int frontColour,Card back,int backColour,
                                     float spineX,float y,float width,float h,float progress,int direction){
   if(Event.current.type!=EventType.Repaint)return;
   RenderTexture Face(Card card,int colour){
    if(card==null)return PageTexture(null,0,0,null,-1,null);
    int effect=card.Skill(colour<0?card.FirstColour:colour);
    return PageTexture(card.art,card.FirstColour,card.BookmarkMask,card,effect,faceRules[effect]);
   }
   if(turningLeaf==null)turningLeaf=new TurningLeaf();
   turningLeaf.Draw(Face(front,frontColour),Face(back,backColour),spineX,y,width,h,progress,direction);
  }
  RenderTexture PageTexture(string art,int colour,int mask,Card card,int effect,string[] rules){
   var key=(art,colour,mask,card?.name,effect,card?.Value(0)??0,card?.Value(1)??0,card?.Value(2)??0);
   if(!pages.TryGetValue(key,out var page)){
    if(pages.Count>=48){
     var oldest=pages.First();
     pages.Remove(oldest.Key);
     UnityEngine.Object.Destroy(oldest.Value);
    }
    page=new RenderTexture(288,416,0,RenderTextureFormat.ARGB32){
     useMipMap=true,autoGenerateMips=false,filterMode=FilterMode.Trilinear,mipMapBias=-.45f,
     wrapMode=TextureWrapMode.Clamp
    };
    pages.Add(key,page);
   }
   if(!page.IsCreated()){
    var sheet=atlas["page"+colour];
    var uv=sheet.rect;
    pageMaterial.SetTexture("_Pages",sheet.texture);
    pageMaterial.SetVector("_Region",new Vector4(uv.x,uv.y,uv.width,uv.height));
    // Fill from the right in reverse order so every subset reads red-green-blue.
    Vector4 slots=new Vector4(-1,-1,-1,0);
    float right=.805f;
    for(int c=2;c>=0;c--)if((mask&(1<<c))!=0){slots[c]=right;right-=.143f;}
    pageMaterial.SetVector("_Slots",slots);
    pageMaterial.SetFloat("_PaperOnly",art==null?1:0);
    var stamps=new Vector4[3];
    var dyes=new Vector4[3];
    int count=0;
    if(card!=null)ForBadges(card,(u,v,width,height,tone,value)=>{
     stamps[count]=new Vector4(u,v,width,height);
     Color dye=Paint(tone);
     dyes[count++]=QualitySettings.activeColorSpace==ColorSpace.Linear?dye.linear:dye;
    });
    pageMaterial.SetVectorArray("_Stamps",stamps);
    pageMaterial.SetVectorArray("_Dyes",dyes);
    var previous=RenderTexture.active;
    GL.PushMatrix();
    try{
     Graphics.Blit(art==null?Texture2D.whiteTexture:images[art],page,pageMaterial);
     if(card!=null){
      RenderTexture.active=page;
      GL.LoadPixelMatrix(0,288,0,416);
      ParchmentInk.Print(headings,card.name,24,162,235,25,new Color32(85,30,13,255),true);
      ParchmentInk.Paragraph(body,rules,25,416*(1-RuleStart),236,21,416*RuleStep,
                              new Color32(39,19,12,255));
      ForBadges(card,(u,v,width,height,tone,value)=>{
       if(effect==-2){
        // An unmodified attack is an amount, not a signed spell bonus.
        var bolt=atlas["bolt0"];
        ParchmentInk.Attack(serif,value,bolt.texture,bolt.rect,
                            (u+width*.5f)*288,(1-v-height*.5f)*416,width*288,height*416);
        return;
       }
       string label=value<0?value.ToString():"+"+value;
       ParchmentInk.Print(serif,label,(u+width*.5f)*288,(1-v-height*.5f)*416,
                          width*228,height*228,new Color32(255,248,224,255));
      });
     }
    }finally{
     GL.PopMatrix();
     RenderTexture.active=previous;
    }
    page.GenerateMips();
   }
   return page;
  }
  void DrawPage(string art,int colour,int mask,Card card,int effect,string[] rules,float x,float y,float w,float h){
   if(Event.current.type!=EventType.Repaint)return;
   var page=PageTexture(art,colour,mask,card,effect,rules);
   if((infusion==0||infusion==2)&&infusionStrength>0){
    if(!infusedPage)infusedPage=new RenderTexture(288,520,0,RenderTextureFormat.ARGB32){
     filterMode=FilterMode.Trilinear,useMipMap=true,autoGenerateMips=true,mipMapBias=-.45f
    };
    infusionMaterial.SetFloat("_Element",infusion);
    infusionMaterial.SetFloat("_Strength",infusionStrength);
    infusionMaterial.SetFloat("_Moment",time);
    var active=RenderTexture.active;
    Graphics.Blit(page,infusedPage,infusionMaterial);
    RenderTexture.active=active;
    GUI.DrawTexture(new Rect(x,y,w,h*1.25f),infusedPage);
   }else GUI.DrawTexture(new Rect(x,y,w,h),page);
  }
  readonly Material coverMaterial=new Material(Resources.Load<Shader>("Design/Cover"));
  BoundTomeView tomeView;
  protected override void OpenVolume(int school,int count,float spine,float y,float w,float h,float tilt,float opening){
   if(Event.current.type!=EventType.Repaint)return;
   if(tomeView==null)tomeView=new BoundTomeView(images["equipment"],images["Numerals"]);
   tomeView.Opening(school,rivalBook,count,spine,y,w,h,tilt,opening);
  }
  protected override void TiltedTome(int colour,float cx,float cy,float w,float h,float tilt){
   EngravedTome(colour,cx,cy,w,h,tilt,-1);
  }
  protected override void EngravedTome(int colour,float cx,float cy,float w,float h,float tilt,int count){
   if(Event.current.type!=EventType.Repaint||w<1)return;
   if(tomeView==null)tomeView=new BoundTomeView(images["equipment"],images["Numerals"]);
   tomeView.Draw(colour,rivalBook,new Rect(cx-w*.5f,cy-h*.5f,w,h),tilt,count);
  }
  readonly Material tableMaterial=new Material(Resources.Load<Shader>("Design/Table"));
  readonly Dictionary<int,RenderTexture> surfaces=new Dictionary<int,RenderTexture>();
  void TablePiece(Rect bounds,int id,Vector4 shape){
   if(Event.current.type!=EventType.Repaint)return;
   if(!surfaces.TryGetValue(id,out var rt)){
    rt=new RenderTexture(256,224,0,RenderTextureFormat.ARGB32){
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
  QuestScrollView scrolls;
  protected override void SkipClashAudio()=>source.Stop();
  readonly RenderTexture[] coated=new RenderTexture[3];
  readonly Material varnish=new Material(Resources.Load<Shader>("Design/Varnish"));
  protected override void PageStack(PageFinish finish,float x,float y,float w,float h){
   if(finish==PageFinish.Plain){base.PageStack(finish,x,y,w,h);return;}
   if(Event.current.type!=EventType.Repaint)return;
   int slot=(int)finish;
   if(!coated[slot])coated[slot]=HudTexture(384,544);
   varnish.SetFloat("_Style",slot);
   varnish.SetFloat("_Moment",time);
   var prev=RenderTexture.active;
   Graphics.Blit(images["stack"],coated[slot],varnish);
   RenderTexture.active=prev;
   GUI.DrawTexture(new Rect(x,y,w,h),coated[slot]);
  }
  protected override void ScrollPaper(int slot,float cx,float cy,float width,float reveal,float facing,
                                     int quest,int step,bool abandoning,float extension,float strike=0){
   if(Event.current.type!=EventType.Repaint)return;
   if(scrolls==null)scrolls=new QuestScrollView(images["equipment"],headings,body);
   scrolls.Draw(slot,cx,cy,width,reveal,facing,quest,step,abandoning,extension,strike);
  }
  protected override void QuestCue(bool complete){
   if(!muted)duelAudio.Quest(complete);
  }
  protected override void AwardOpacity(float alpha){
   GUI.color=new Color(1,1,1,alpha);
  }
  Font serif,body,headings;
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
   if(PlayerPrefs.HasKey(Key)){
    string json=PlayerPrefs.GetString(Key);
    lib=JsonUtility.FromJson<Library>(json);
    lib.RestoreLegacyColours(json);
   }
   foreach(var tex in Resources.LoadAll<Texture2D>("cards"))images.Add(tex.name,tex);
   artwork=images.Keys.OrderBy(x=>x,StringComparer.Ordinal).ToArray();
   foreach(var tex in Resources.LoadAll<Texture2D>("Design"))images[tex.name]=tex;
   headings=Resources.Load<Font>("Design/AlegreyaSC-Bold");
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
   base.PileNumber(x,count!=0&&x==336?y-13:y,count,alpha);
   GUI.color=old;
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
  RenderTexture rivalSpread;
  Texture RivalSpread(Texture2D sheet){
   if(!rivalSpread)rivalSpread=new RenderTexture(sheet.width,sheet.height,0,RenderTextureFormat.ARGB32){
    useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear
   };
   if(!rivalSpread.IsCreated()&&Event.current.type==EventType.Repaint){
    coverMaterial.SetFloat("_Rival",2);
    var previous=RenderTexture.active;
    Graphics.Blit(sheet,rivalSpread,coverMaterial);
    RenderTexture.active=previous;
   }
   return rivalSpread;
  }
  readonly Material fireFront=new Material(Resources.Load<Shader>("Design/Kindle"));
  readonly Material splash=new Material(Resources.Load<Shader>("Design/Splash"));
  readonly RenderTexture[] magicFrames=new RenderTexture[3];
  protected override void OpeningMagic(int colour,float x,float y,float size,float progress,float spread,float angle){
   if(Event.current.type!=EventType.Repaint||size<.015f)return;
   bool fire=colour==0;
   int slot=fire?0:angle>0?2:1;
   if(!magicFrames[slot])magicFrames[slot]=HudTexture(fire?256:192,fire?256:160);
   var effect=fire?fireFront:splash;
   effect.SetFloat("_Moment",time+slot*.21f);
   if(fire)effect.SetFloat("_Spread",spread);
   else effect.SetFloat("_Progress",progress);
   var prev=RenderTexture.active;
   Graphics.Blit(Texture2D.whiteTexture,magicFrames[slot],effect);
   RenderTexture.active=prev;
   float width=(fire?110:86)*size,height=(fire?90:72)*size;
   var matrix=GUI.matrix;
   Rotate(angle,x,y);
   GUI.DrawTexture(new Rect(x-width*.5f,y-height*(fire?.90f:.84f),width,height),magicFrames[slot]);
   GUI.matrix=matrix;
  }
  public bool altBars;
  RenderTexture journal;
  readonly Material journalMaterial=new Material(Resources.Load<Shader>("Design/Journal"));
  readonly Material vitality=new Material(Resources.Load<Shader>("Design/Vitality"));
  readonly Material relic=new Material(Resources.Load<Shader>("Design/Relic"));
  readonly Material seals=new Material(Resources.Load<Shader>("Design/Seals"));
  readonly RenderTexture[] meters=new RenderTexture[2],insignia=new RenderTexture[3];
  readonly (int hp,int trail,bool alt)[] barStates=new (int,int,bool)[2];
  static RenderTexture HudTexture(int w,int h)=>new RenderTexture(w,h,0,RenderTextureFormat.ARGB32){
   useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp
  };
  protected override void LifeBar(bool own,float x,float y,int health,int trail){
   if(Event.current.type!=EventType.Repaint)return;
   int slot=own?0:1;
   if(!meters[slot])meters[slot]=HudTexture(680,208);
   var bar=meters[slot];
   var state=(health,trail,altBars);
   if(!bar.IsCreated()||barStates[slot]!=state){
    var mat=altBars?vitality:relic;
    mat.SetFloat("_Rival",slot);
    mat.SetFloat("_Life",Mathf.Clamp01(health/80f));
    mat.SetFloat("_Lag",Mathf.Clamp01(trail/80f));
    var prev=RenderTexture.active;
    Graphics.Blit(Texture2D.whiteTexture,bar,mat);
    RenderTexture.active=prev;
    barStates[slot]=state;
   }
   GUI.DrawTexture(new Rect(x,y,170,52),bar);
  }
  Texture Seal(int slot){
   if(!insignia[slot])insignia[slot]=HudTexture(144,144);
   var emblem=insignia[slot];
   if(!emblem.IsCreated()){
    seals.SetFloat("_Rival",slot==1?1:0);
    seals.SetFloat("_Sign",slot==2?1:0);
    var prev=RenderTexture.active;
    Graphics.Blit(Texture2D.whiteTexture,emblem,seals);
    RenderTexture.active=prev;
   }
   return emblem;
  }
  protected override void Picture(string asset,float x,float y,float w,float h){
   if(asset=="journal"){
    if(Event.current.type!=EventType.Repaint)return;
    if(!journal)journal=HudTexture(704,314);
    if(!journal.IsCreated()){
     var prev=RenderTexture.active;
     Graphics.Blit(Texture2D.whiteTexture,journal,journalMaterial);
     RenderTexture.active=prev;
    }
    GUI.DrawTexture(new Rect(x,y,w,h),journal);
    return;
   }
   if(asset=="heart0"||asset=="heart1"||asset=="shield0"||asset=="shield1"){
    if(Event.current.type==EventType.Repaint)
     GUI.DrawTexture(new Rect(x,y,w,h),Seal(asset=="heart0"?0:asset=="heart1"?1:2));
    return;
   }
   if(asset=="plainPage"){SpellPage(null,0,0,x,y,w,h);return;}
   Rect r=new Rect(x,y,w,h);
   if(atlas.TryGetValue(asset,out var piece)){
    var texture=rivalBook&&piece.texture==images["open"]?RivalSpread(piece.texture):piece.texture;
    GUI.DrawTextureWithTexCoords(r,texture,piece.rect);
   }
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
  readonly Material focusMaterial=new Material(Resources.Load<Shader>("Design/Focus"));
  RenderTexture background,soft,intermediate;
  float nextFocusSample;
  static RenderTexture FocusTarget(int w,int h)=>new RenderTexture(w,h,0,RenderTextureFormat.ARGB32){
   wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
  };
  protected override void BookFocus(float amount){
   if(Event.current.type!=EventType.Repaint||amount<.01f)return;
   bool resized=!background||background.width!=Screen.width||background.height!=Screen.height;
   if(resized){
    if(background)UnityEngine.Object.Destroy(background);
    background=FocusTarget(Screen.width,Screen.height);
   }
   if(!soft){soft=FocusTarget(400,867);intermediate=FocusTarget(400,867);}
   // Retain the last softened frame for a second repaint at 60 Hz.
   if(resized||Time.unscaledTime>=nextFocusSample||!soft.IsCreated()){
    nextFocusSample=Time.unscaledTime+.032f;
    var previous=RenderTexture.active;
    var matrix=GUI.matrix;
    // Only the board has been painted at this point. Keep all cover art,
    // lettering and particles in the foreground outside the focus pass.
    ScreenCapture.CaptureScreenshotIntoRenderTexture(background);
    float scale=matrix.m00;
    float u=matrix.m03/Screen.width,v=(matrix.m13-Inset*scale)/Screen.height;
    Vector2 area=new Vector2(400*scale/Screen.width,CanvasHeight*scale/Screen.height);
    // A backbuffer copy uses the graphics API's native UV origin.
    if(SystemInfo.graphicsUVStartsAtTop)
     Graphics.Blit(background,soft,new Vector2(area.x,-area.y),new Vector2(u,v+area.y));
    else Graphics.Blit(background,soft,area,new Vector2(u,1-v-area.y));
    Graphics.Blit(soft,intermediate,focusMaterial,0);
    Graphics.Blit(intermediate,soft,focusMaterial,1);
    RenderTexture.active=previous;
   }
   var old=GUI.color;
   GUI.color=new Color(1,1,1,amount);
   GUI.DrawTexture(new Rect(0,-Inset,400,CanvasHeight),soft);
   GUI.color=old;
  }
  PressedLettering lettering;
  public void DisposeMenu(){
   lettering?.Dispose();
   if(libraryPaper)UnityEngine.Object.Destroy(libraryPaper);
   if(menuSky)UnityEngine.Object.Destroy(menuSky);
   if(frontispiece)UnityEngine.Object.Destroy(frontispiece);
  }
  protected override bool PrintedControl(float x,float y,float w,float h,string label,bool gold,int size){
   if(Event.current.type==EventType.Repaint){
    if(lettering==null)lettering=new PressedLettering(headings,body);
    var part=atlas[gold?"gold":"dark"];
    lettering.Draw(part.texture,part.rect,new Rect(x,y,w,h),label,gold,size);
   }
   return true;
  }
  readonly Material frontispiece=new Material(Resources.Load<Shader>("Design/Frontispiece"));
  RenderTexture menuSky;
  float menuFrame=-1;
  bool lastDeal;
  void DrawFront(bool deal){
   if(Event.current.type!=EventType.Repaint)return;
   if(!menuSky)menuSky=new RenderTexture(768,1665,0,RenderTextureFormat.ARGB32);
   if(!menuSky.IsCreated()||deal!=lastDeal||Time.unscaledTime-menuFrame>=1/30f){
    menuFrame=Time.unscaledTime;
    lastDeal=deal;
    frontispiece.SetFloat("_Moment",menuFrame);
    frontispiece.SetFloat("_Deal",deal?1:0);
    var previous=RenderTexture.active;
    Graphics.Blit(images["playmat"],menuSky,frontispiece);
    RenderTexture.active=previous;
   }
   GUI.DrawTexture(new Rect(0,0,400,CanvasHeight),menuSky);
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
  readonly Material castMetal=new Material(Resources.Load<Shader>("Design/CastFace"));
  readonly Material castMagic=new Material(Resources.Load<Shader>("Design/CastMagic"));
  readonly Material questLight=new Material(Resources.Load<Shader>("Design/Ascension"));
  RenderTexture castPlate,castHalo,ascension;
  static void PaintEffect(Material material,Texture atlas,RenderTexture output,Rect bounds){
   var previous=RenderTexture.active;
   Graphics.Blit(atlas,output,material);
   RenderTexture.active=previous;
   GUI.DrawTexture(bounds,output);
  }
  protected override void Ascension(float age,bool complete){
   if(Event.current.type!=EventType.Repaint)return;
   if(!ascension)ascension=HudTexture(452,492);
   questLight.SetFloat("_Moment",age);
   questLight.SetFloat("_Complete",complete?1:0);
   PaintEffect(questLight,Texture2D.whiteTexture,ascension,new Rect(-3,286,226,246));
  }
  protected override void CastFace(int school,float cx,float cy,float w,float h,float strength,float age){
   if(Event.current.type!=EventType.Repaint)return;
   if(!castPlate)castPlate=HudTexture(650,158);
   var face=atlas["dark"];
   var r=face.rect;
   castMetal.SetVector("_Region",new Vector4(r.x,r.y,r.width,r.height));
   castMetal.SetFloat("_School",school);
   castMetal.SetFloat("_Strength",strength);
   castMetal.SetFloat("_Moment",age);
   PaintEffect(castMetal,face.texture,castPlate,new Rect(cx-w*.5f,cy-h*.5f,w,h));
  }
  protected override void CastMagic(int school,float cx,float cy,float width,float height,float strength,float age){
   if(school==1||Event.current.type!=EventType.Repaint)return;
   if(!castHalo)castHalo=HudTexture(820,240);
   float w=width*1.40f,h=height*2.18f;
   castMagic.SetFloat("_School",school);
   castMagic.SetFloat("_Strength",strength);
   castMagic.SetFloat("_Moment",age);
   castMagic.SetFloat("_Aspect",w/h);
   PaintEffect(castMagic,Texture2D.whiteTexture,castHalo,new Rect(cx-w*.5f,cy-h*.5f,w,h));
  }
  protected override void LibraryClip(bool active,float y,float height){
   if(active)GUI.BeginClip(new Rect(0,y,400,height),new Vector2(0,-y),Vector2.zero,false);
   else GUI.EndClip();
  }
  bool castPressed;
  Vector2 pressOrigin;
  public void Draw(Vector2 tap,Vector2 pointer){
   var e=Event.current;
   float py=pointer.y-Inset;
   if(e.type==EventType.ScrollWheel&&rename==null){
    LibraryWheel(e.delta.y/3f);
    e.Use();
    return;
   }
   if(e.type==EventType.MouseDown&&e.button==0){
    pointerDown=true;
    pressOrigin=pointer;
    castPressed=OnCast(pointer.x,py);
    if(rename==null)Grab(pointer.x,py);
   }
   if(e.type==EventType.MouseDrag&&pointerDown)DragTo(pointer.x,py);
   if(!checkPointer.HasValue&&(e.type==EventType.MouseLeaveWindow||!Application.isFocused||
      (e.type==EventType.KeyDown&&e.keyCode==KeyCode.Escape)||
      (e.type==EventType.MouseDown&&e.button==1))){
    pointerDown=false;CancelDrag();
   }
   if(e.rawType==EventType.MouseUp&&e.button==0){
    bool pressed=pointerDown;
    pointerDown=false;
    bool menuDrag=(Background=="title"||OpeningBoard)&&(pointer-pressOrigin).sqrMagnitude>144;
    if(!pressed||Drop(pointer.x,py)||menuDrag||castPressed!=OnCast(pointer.x,py)){e.Use();return;}
   }
   if(style==null)style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,padding=new RectOffset(),richText=false,wordWrap=false,clipping=TextClipping.Overflow};
   if(Event.current.type!=EventType.Repaint&&Event.current.type!=EventType.MouseUp&&rename==null)return;
   if(rename==null&&Event.current.type==EventType.MouseUp&&tap.x<0)return;
   if(rename!=null)tap=new Vector2(-1,-1);
   tap.y-=Inset;
   if(testTap.x>=0){tap=testTap;testTap=new Vector2(-1,-1);}
   mouseX=checkPointer?.x??pointer.x;mouseY=checkPointer?.y??(pointer.y-Inset);
   if(Background=="title"||Background=="deal")DrawFront(Background=="deal");
   else if(Background=="sky")DrawSky();else Picture(Background,0,0,400,CanvasHeight);
   // A logical GUI group would clip physical-pixel text on larger windows.
   GUI.matrix*=Matrix4x4.Translate(Vector3.up*Inset);
   if(checkBookmarks)BookmarkStudy();else Frame(tap.x,tap.y,Time.unscaledTime);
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
