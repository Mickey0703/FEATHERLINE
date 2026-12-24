using System;
using UnityEngine;

namespace FeatherLine {
 public sealed partial class CourtView {
    System.Collections.IEnumerator CheckLines(){
        yield return null;yield return null;
        try{
            resolutionMode=0;ApplyOptions(false);instantKeys=true;quiet=false;
            Begin(true);
            aimMode=1;
            Vector3 mark=new Vector3(2.80f,0,6.91f);
            var pixel=eye.WorldToScreenPoint(mark);
            DirectAt(pixel);
            if(directTarget.X!=Flight.HalfWidth || directTarget.Z!=Flight.End)throw new Exception("direct hold");
            eye.transform.position+=new Vector3(.06f,0,.06f);
            DirectAt(pixel);
            if(!Flight.Inside(directTarget))throw new Exception("camera moved stationary target");
            DirectAt(eye.WorldToScreenPoint(new Vector3(2.88f,0,6.99f)));
            if(directTarget.X<=Flight.HalfWidth || directTarget.Z<=Flight.End)throw new Exception("intentional out");
            ResetAim();
            if(!Flight.Inside(directTarget))throw new Exception("old outside target");
            aimMode=2;PointAt(.985f,.988f);
            if(exact.x!=(float)Flight.HalfWidth || exact.y!=(float)Flight.End)throw new Exception("precision hold");
            PointAt(.99f,.99f);
            if(exact.x<=Flight.HalfWidth || exact.y<=Flight.End)throw new Exception("precision out");
            Debug.Log("AIM_EDGE_PASS");
            void Land(bool home,double x,double z,string name){
                Rematch(47);duel.FriendMatch(1);
                duel.Rally=1;
                var shot=Flight.Guided(Flight.Origin,Shot.Clear,x,z);
                duel.StartFlight(home,shot);
                while(duel.State==RallyState.Play)duel.Step(0,0,false);
                Present(true);demoClock=10;PaintUI();
                if((reviewed!=null)!=(name!=null))throw new Exception("review trigger "+name);
                if(name==null)return;
                if(!lineMaterial.shader.isSupported)throw new Exception("unsupported review shader");
                if((clearance<0)!=(duel.Reason==Finish.Out))throw new Exception("call "+name);
                duel.Timer=.36;demoClock=10.36f;Capture(name+"Flight");
                duel.Timer=1;demoClock=11;Capture(name);
                var peer=new Singles();peer.Mirror(duel.Snapshot());
                if((peer.Home.Path.Last.P+reviewed.Last.P).Norm>.00001 || peer.Reason!=duel.Reason)
                    throw new Exception("peer "+name);
                duel.Continue();PaintUI();
                if(reviewed!=null)throw new Exception("review not cleared");
            }
            Land(true,2.59,6.7,"Corner");
            Land(false,2.67,4.3,"Wide");
            Land(true,-1.6,6.57,"Deep");
            Land(false,-2.37,4,null);
            Capture("NoReview");
            Debug.Log("LINE_CHECK_PASS");Application.Quit();
        }catch(Exception e){Debug.LogException(e);Application.Quit(5);}
    }
    System.Collections.IEnumerator CheckRallyUpdate(){
        yield return null;yield return null;
        try{
            void Check(bool ok,string test){if(!ok)throw new Exception(test);}
            difficulty=4;adaptive=true;professional=true;
            resolutionMode=0;ApplyOptions(false);instantKeys=true;quiet=true;
            for(int i=0;i<6;i++){
                tour=WorldTour.Start(activeCard.tag,JsonUtility.ToJson(activeCard),76,null);
                while(tour.Stop<i)tour.Simulate(tour.serial);
                while(!tour.PlayerMatch)tour.Simulate(tour.serial);
                tourRow=tourTab=0;Open(Page.Tour);SetVenue(i);
                if(i==0)Capture("StartTour");
                BeginTourFixture();
                Check(duel.Level==4 && duel.ErrorTier==4 && duel.Home.Professional,"tour difficulty and mode");
                Check(duel.AwayStyle==WorldTour.Style(tour.Far),"tour tactics");
                Check(dressedStop==i && touring && !watching,"stop "+i);
                foreach(var item in venueScreens){
                    if(item.panel<0)Check(!item.screen.enabled,"old board");
                    else Check(item.screen.sharedMaterial.mainTexture.name=="Stop"+i,"branding "+i);
                }
                Capture("Court"+i);
                if(i==0){
                    duel.Home.X=duel.Away.X=0;duel.Home.Z=-4.35;duel.Away.Z=-3.65;
                    duel.StartFlight(false,Flight.Aim(Shot.Clear,0,4.78,1));
                    aimMode=2;PointAt(.99f,.99f);
                    for(int j=0;j<55;j++)duel.Step(0,0,false);
                    Present(true);Capture("Outside");
                    Check(aim.x>Flight.HalfWidth && aim.y>Flight.End,"margin");
                }
                LeaveTour();
                Check(dressedStop==-1,"exit");
            }
            Begin(true);Capture("DefaultCourt");
            Begin(false);SetDrill(Drill.Sideline);
            Check(practice.Professional,"drill mode");
            Capture("Sideline");
            Debug.Log("RALLY_SCENES_PASS 6 venues + margin + default");Application.Quit();
        }catch(Exception e){Debug.LogException(e);Application.Quit(5);}
    }
 }
}
