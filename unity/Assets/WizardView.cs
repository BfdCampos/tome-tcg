using System.Collections.Generic;
using UnityEngine;

public static class WizardMaterials {
 static readonly Dictionary<string,Material> cache=new Dictionary<string,Material>();
 public static Material Get(string hex)=>Fetch(hex,false);
 public static Material Glow(string hex)=>Fetch(hex,true);
 static Material Fetch(string hex,bool glow){
  string id=(glow?"*":"")+hex;
  if(!cache.TryGetValue(id,out var material)){
   material=new Material(Resources.Load<Shader>("Design/Cloth"));
   ColorUtility.TryParseHtmlString("#"+hex,out var c);
   material.color=c;material.SetFloat("_Glow",glow?1:0);cache[id]=material;
  }
  return material;
 }
}

// The seat controls framing and aim. Equipment comes from the loadout.
public sealed class WizardView {
 readonly Camera camera;
 readonly WizardModel model;
 public WizardLoadout Loadout { get; }
 public IWizardWeapon Weapon { get; }
 RenderTexture texture,inked;
 readonly Material ink=new Material(Resources.Load<Shader>("Design/Ink"));
 public WizardView(bool hero):this(hero,hero?WizardLoadout.Hero:WizardLoadout.Pip){}
 public WizardView(bool hero,WizardLoadout loadout){
  Loadout=loadout??throw new System.ArgumentNullException(nameof(loadout));
  int layer=hero?28:29;
  var root=new GameObject(hero?"Meadow mage":"Pip").transform;
  root.gameObject.layer=layer;
  root.localRotation=Quaternion.Euler(0,hero?216:27,0);
  model=new WizardModel(root,hero,loadout.Hat,loadout.Outfit);
  Weapon=loadout.Weapon(model.hand,hero);
  camera=new GameObject("Portrait").AddComponent<Camera>();
  camera.enabled=false;
  camera.clearFlags=CameraClearFlags.SolidColor;
  camera.backgroundColor=Color.clear;
  camera.cullingMask=1<<layer;
  camera.orthographic=true;
  camera.orthographicSize=2.45f;
  camera.transform.position=new Vector3(hero?.18f:-.20f,2.65f,-7);
  camera.transform.rotation=Quaternion.Euler(11,0,0);
 }
 void SizePortrait(float extent){
  // The square includes transparent space for the weapon, hat and jump.
  // Use the physical footprint of that square, not the UI's logical units.
  float scale=GUI.matrix.MultiplyVector(Vector3.right).magnitude;
  int max=SystemInfo.maxTextureSize;
  int pixels=Mathf.Clamp(Mathf.CeilToInt(extent*scale/32)*32,128,max);
  if(inked&&inked.width==pixels)return;
  camera.targetTexture=null;
  if(texture)Object.Destroy(texture);
  if(inked)Object.Destroy(inked);
  // Average 2x2 raster samples in the ink pass on small displays. On a
  // large phone the native buffer already resolves details at this scale.
  int raster=pixels<=896&&pixels*2<=max?pixels*2:pixels;
  texture=new RenderTexture(raster,raster,24,RenderTextureFormat.ARGB32){
   name="Wizard portrait",antiAliasing=raster==pixels?4:2,
   filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp
  };
  inked=new RenderTexture(pixels,pixels,0,RenderTextureFormat.ARGB32){
   name="Wizard ink",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp
  };
  camera.targetTexture=texture;
 }
 public void Draw(Rect bounds,float clock,float charge,float release,float hurt,int colour,out float tx,out float ty,
                  float finale=-1,int result=0,bool title=false){
  model.Pose(clock,charge,release,hurt);
  if(title)model.Greet(clock);
  else if(finale>=0)model.React(finale,result);
  float size=bounds.height*1.28f*(2.45f/1.68f);
  SizePortrait(size);
  Rect r=new Rect(bounds.center.x-size/2,bounds.center.y-size/2,size,size);
  Vector3 focus=camera.ViewportToWorldPoint(new Vector3((200f-r.x)/size,(r.yMax-298f)/size,7));
  if(!title&&finale<0)model.Aim(camera.transform,focus,charge,release);
  Weapon.Pose(clock,charge,release,colour);
  var v=camera.WorldToViewportPoint(Weapon.CastOrigin.position);
  tx=r.x+size*v.x;ty=r.yMax-size*v.y;
  if(Event.current.type==EventType.Repaint){
   camera.Render();
   var target=RenderTexture.active;
   Graphics.Blit(texture,inked,ink);
   RenderTexture.active=target;
   GUI.DrawTexture(r,inked);
  }
 }
}
