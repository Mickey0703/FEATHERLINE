using System;
using UnityEngine;
namespace FeatherLine {
 public sealed partial class CourtView {
    void CheckNetSwing(){
        int samples=0;float closest=10,miss=0;
        foreach(var actor in new[]{human,opponent}){
            var bat=actor.root.Find("Racket");
            var points=new System.Collections.Generic.List<Vector3>();
            foreach(var part in bat.GetComponentsInChildren<MeshFilter>()){
                var local=bat.worldToLocalMatrix*part.transform.localToWorldMatrix;
                foreach(var vertex in part.sharedMesh.vertices)points.Add(local.MultiplyPoint3x4(vertex));
            }
            if(points.Count==0)throw new Exception("empty racket");
            var vertices=points.ToArray();
            float side=actor==human?1:-1;
            foreach(int hand in new[]{0,1}){
                actor.Dress(new PlayerCard{hand=hand,kit=actor==human?0:1});
                foreach(float depth in new[]{.38f,.83f,1.16f})
                foreach(float height in new[]{.78f,1.48f,2.29f})
                foreach(int dir in new[]{-1,1}){
                    var p=new Practice{X=depth>1?2.52:0,Z=-depth,LeftHanded=hand==1};
                    p.Contact=new V3(p.X+dir*.42,height,depth<.5?-.031:-.27);
                    p.Backhand=p.AcrossBody(p.Contact.X);
                    p.Stroke=height>2?Shot.Smash:Shot.Drop;
                    p.Style=height>2?Variant.Power:height>1?Variant.Spin:Variant.Cross;
                    for(int frame=-40;frame<=42;frame++){
                        float t=frame/60f;
                        actor.Pose(p,false,-t,new Vector3(-dir*.64f,height>2?-.4f:.35f,1));
                        var matrix=bat.localToWorldMatrix;
                        float maxZ=float.MinValue;
                        foreach(var v in vertices){
                            float z=(matrix.m20*v.x+matrix.m21*v.y+matrix.m22*v.z+matrix.m23)*side;
                            if(z>maxZ)maxZ=z;
                        }
                        closest=Mathf.Min(closest,-maxZ);samples++;
                        if(maxZ>-.007f)throw new Exception("net collision "+frame+" depth "+depth+" z "+maxZ);
                        if(frame==0)miss=Mathf.Max(miss,Vector3.Distance(actor.SweetSpot,actor.root.TransformPoint(World(p.Contact)-new Vector3((float)p.X,0,(float)p.Z))));
                    }
                }
            }
        }
        if(miss>.003f)throw new Exception("net contact miss "+miss);
        Debug.Log("NET_SWING_PASS samples="+samples+" closest_m="+closest+" miss_m="+miss);
        DressForPlay();
    }
    System.Collections.IEnumerator CheckMovement(){
        yield return null;yield return null;
        try{
            Begin(true);quiet=false;
            var data=Resources.Load<TextAsset>("Footwork").bytes;
            route=new float[data.Length/4];Buffer.BlockCopy(data,0,route,0,data.Length);
            if(!opponent.root.Find("Head/Face") || !opponent.root.Find("Chest/Shirt"))throw new Exception("opponent model");
            var original=Look;
            float worst=0;
            for(int hand=0;hand<2;hand++){
                human.Dress(new PlayerCard{tag="WU",hand=hand});
                CheckContact();
                for(int k=0;k<exchange.Length-1;k+=2){
                    Direct(0,exchange[k].t);
                    worst=Mathf.Max(worst,Vector3.Distance(human.SweetSpot,exchange[k].p));
                }
            }
            human.Dress(original);
            if(worst>.01f)throw new Exception("sweet spot "+worst);
            CheckNetSwing();
            var runner=new Practice{X=-1.9,Z=-4,Phase=Stage.Ready};
            float drift=0;int contacts=0;
            for(int i=0;i<95;i++){
                runner.Move(0,1,false);human.Pose(runner);
                var prev=soles[0];human.Feet(soles,0);
                float cycle=Mathf.Repeat((float)runner.Stride/(2*Mathf.PI),1);
                if(i>26 && cycle>.05f && cycle<.24f){
                    drift=Mathf.Max(drift,Vector3.Distance(prev,soles[0]));contacts++;
                }
            }
            if(contacts<6 || drift>.007f)throw new Exception("foot slide "+drift+" samples "+contacts);
            feature=true;
            foreach(int k in new[]{3,4,6,12}){
                float t=exchange[k].t;
                Shoot(t);
                var target=World(new V3(exchange[k].p.x,1.2,exchange[k].p.z));
                eye.transform.position=target+new Vector3(3.55f,.34f,k==3 || k==4?-2.9f:2.85f);
                eye.transform.LookAt(target);eye.fieldOfView=48;
                Capture("Strike"+k);
            }
            foreach(float sample in new[]{4.0f,4.18f,4.6f,5.6f,9.1f,9.52f,9.78f,10.2f,10.6f}){
                Shoot(sample);Capture("Beat"+Mathf.RoundToInt(sample*100));
            }
            feature=false;
            Debug.Log("MOVEMENT_PASS maxContact="+worst+" maxFootSlip="+drift+" samples="+contacts);
            Application.Quit();
        }catch(Exception ex){Debug.LogException(ex);Application.Quit(5);}
    }
 }
}
