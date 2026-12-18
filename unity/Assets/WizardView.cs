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

// Each look owns its costume, hat and weapon together. No gameplay depends on the rig.
public sealed class WizardView {
 readonly Camera camera;
 readonly WizardModel model;
 readonly WizardStaff staff;
 readonly RenderTexture texture,inked;
 readonly Material ink=new Material(Resources.Load<Shader>("Design/Ink"));
 public WizardView(bool hero){
  int layer=hero?28:29;
  var root=new GameObject(hero?"Meadow mage":"Pip").transform;
  root.gameObject.layer=layer;
  root.localRotation=Quaternion.Euler(0,hero?216:27,0);
  model=new WizardModel(root,hero);
  staff=new WizardStaff(model.hand,hero);
  camera=new GameObject("Portrait").AddComponent<Camera>();
  camera.enabled=false;
  camera.clearFlags=CameraClearFlags.SolidColor;
  camera.backgroundColor=Color.clear;
  camera.cullingMask=1<<layer;
  camera.orthographic=true;
  camera.orthographicSize=2.45f;
  camera.transform.position=new Vector3(hero?.18f:-.20f,2.65f,-7);
  camera.transform.rotation=Quaternion.Euler(11,0,0);
  texture=new RenderTexture(512,512,24,RenderTextureFormat.ARGB32){antiAliasing=2};
  inked=new RenderTexture(512,512,0,RenderTextureFormat.ARGB32);
  camera.targetTexture=texture;
 }
 public void Draw(Rect bounds,float clock,float charge,float release,float hurt,int colour,out float tx,out float ty){
  model.Pose(clock,charge,release,hurt);
  float size=bounds.height*1.28f*(2.45f/1.68f);
  Rect r=new Rect(bounds.center.x-size/2,bounds.center.y-size/2,size,size);
  Vector3 focus=camera.ViewportToWorldPoint(new Vector3((200f-r.x)/size,(r.yMax-298f)/size,7));
  model.Aim(camera.transform,focus,charge,release);
  staff.Pose(clock,charge,release,colour);
  var v=camera.WorldToViewportPoint(staff.tip.position);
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
