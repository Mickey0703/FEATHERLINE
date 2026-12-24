using System;
using UnityEngine;

namespace FeatherLine {
 public sealed partial class CourtView {
    System.Collections.IEnumerator CheckRallyUpdate(){
        yield return null;yield return null;
        try{
            void Check(bool ok,string test){if(!ok)throw new Exception(test);}
            resolutionMode=0;ApplyOptions(false);instantKeys=true;quiet=true;
            for(int i=0;i<6;i++){
                tour=WorldTour.Start(activeCard.tag,JsonUtility.ToJson(activeCard),76,null);
                while(tour.Stop<i)tour.Simulate(tour.serial);
                while(!tour.PlayerMatch)tour.Simulate(tour.serial);
                tourRow=tourTab=0;Open(Page.Tour);SetVenue(i);
                if(i==0)Capture("StartTour");
                BeginTourFixture();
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
            Debug.Log("RALLY_SCENES_PASS 6 venues + margin + default");Application.Quit();
        }catch(Exception e){Debug.LogException(e);Application.Quit(5);}
    }
 }
}
