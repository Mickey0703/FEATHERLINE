using UnityEngine;

namespace FeatherLine {
 public sealed partial class CourtView {
    // All directions are relative to the striker, including the player at the far end.
    struct StrokeMotion {
        public float time,weight,coil,yaw,high,low,drive,turn,extend;
        public Vector3 contact,normal;
        public bool serve,backhand,brush,block;
        public StrokeMotion(Practice m,Vector3 pos,float until,Vector3 outgoing,bool serving){
            this=default;
            bool staged=until!=10;
            time=staged?-until:(float)m.Swing;
            contact=World(m.Contact)-pos;
            serve=serving;
            Shot shot=m.Stroke;
            if(!staged){
                if(m.Phase==Stage.Incoming && m.Path!=null && time>.56f){
                    // Predict the first playable sample without changing the input buffer or the aim.
                    time=-1;
                    for(int i=0;i<=48;i++){
                        float lead=i/60f;
                        var p=World(m.Path.At(m.Time+lead).P);
                        Vector3 delta=p-pos-new Vector3((float)m.VX,0,(float)m.VZ)*Mathf.Min(.13f,lead);
                        if(p.z>=-.03f || delta.z<-.55f || delta.y<=.42f || delta.y>2.58f ||
                           (delta-new Vector3(0,1.48f,.29f)).sqrMagnitude>=1.55f)continue;
                        contact=p-pos;time=-lead;break;
                    }
                    shot=m.Visible??m.Armed??Shot.Clear;
                    outgoing=new Vector3((float)m.AimX-pos.x-contact.x,0,Mathf.Max(2,(float)m.AimZ-pos.z-contact.z));
                    if(!m.Armed.HasValue)outgoing=Vector3.forward;
                    outgoing.y=outgoing.magnitude*(contact.y<1.55f?.45f:shot==Shot.Smash?-.24f:.12f);
                }else if(m.Path!=null && time<=.56f)outgoing=World(m.Path.Path[0].V);
                else return;
            }
            high=Ease((contact.y-1.42f)/.61f);
            low=1-Ease((contact.y-1.08f)/.55f);
            backhand=!serve && (!staged && time<0?m.AcrossBody(pos.x+contact.x):m.Backhand);
            brush=m.Style==Variant.Spin;
            block=m.Style==Variant.Block;
            drive=shot==Shot.Smash?1:shot==Shot.Clear?.73f:.32f;
            Vector3 plan=new Vector3(outgoing.x,0,outgoing.z).normalized;
            if(plan.sqrMagnitude<.5f)plan=Vector3.forward;
            yaw=Mathf.Atan2(plan.x,plan.z)*Mathf.Rad2Deg;
            float slope=outgoing.y/Mathf.Max(.1f,new Vector2(outgoing.x,outgoing.z).magnitude);
            normal=(plan+Vector3.up*Mathf.Clamp(slope,-.33f,Mathf.Lerp(.82f,.23f,high))).normalized;
            float compact=block?1:brush?.85f:shot==Shot.Smash?1-high:0;
            float begin=serve?.37f:Mathf.Lerp(.52f,.83f,high);
            begin=Mathf.Lerp(begin,.32f,compact);
            float gather=Ease((time+begin)/(begin-(serve?.13f:Mathf.Lerp(.24f,.115f,compact))));
            float recover=Ease((time-Mathf.Lerp(.21f,.12f,compact))/Mathf.Lerp(.34f,.245f,compact));
            weight=gather*(1-recover);
            coil=gather*(1-Ease((time+.23f)/.26f));
            extend=Ease((time+.17f)/.17f)*(1-Ease(time/.23f));
            float unwind=Ease((time+.25f)/.39f);
            turn=weight*(yaw*Mathf.Lerp(.48f,.85f,unwind)+Mathf.Lerp(serve?18:36+38*high,-16-31*high*drive,unwind));
            if(backhand)turn-=weight*(44*coil+18*extend);
            turn*=1-.49f*compact;
            if(!staged && time<=0 && !m.Armed.HasValue && m.Phase==Stage.Incoming){
                weight*=.62f;turn*=.62f;
            }
        }
        // All coordinates here are in the striker's frame, including the far end.
        // Project the ellipse and the two ends of the grip onto the court's Z axis.
        // Include the rim thickness, ferrule and butt cap, not just the sweet spot.
        static float FrontEdge(Quaternion rotation){
            float up=(rotation*Vector3.up).z;
            float x=.10f*(rotation*Vector3.right).z,y=.128f*up;
            float rim=.52f*up+Mathf.Sqrt(x*x+y*y)+.012f;
            float grip=Mathf.Max(-.084f*up,.148f*up)+.021f;
            return Mathf.Max(.049f,Mathf.Max(rim,grip));
        }
        public void Swing(Vector3 shoulder,ref Vector3 hand,Transform racket,float depth,float postMargin){
            Vector3 rest=new Vector3(.36f,.89f,.35f).normalized;
            if(serve){
                float hold=time==2?1:1-Ease((time-.21f)/.34f);
                hand=Vector3.Lerp(hand,new Vector3(.39f,1.21f,.27f),hold);
                rest=Vector3.Slerp(rest,new Vector3(-.64f,-.58f,.5f).normalized,hold);
            }
            float close=Ease((1.25f-depth)/.87f);
            if(close>0){
                rest=Vector3.Slerp(rest,new Vector3(.34f,.94f,.048f).normalized,close);
                hand+=new Vector3(.072f,-.035f,-.24f)*close;
            }
            Quaternion ready=Quaternion.FromToRotation(Vector3.up,rest);
            racket.localRotation=ready;
            if(weight>0){
                Vector3 across=Vector3.Cross(Vector3.up,normal).normalized;
                Vector3 vertical=Vector3.Cross(normal,across);
                // The hoop is 52 cm from the grip. Construct an orthogonal face at contact,
                // then rotate the whole racket about the wrist in the intended shot plane.
                float sign=serve||backhand?-1:1;
                var shaft=Vector3.Slerp((across*sign-vertical*(.12f+low*.67f)).normalized,
                                        (vertical+across*(.14f*sign)).normalized,high).normalized;
                // Bring the shaft towards the reach axis for stretched shots.
                // The racket centre stays at contact and the wrist stays behind it.
                var reach=contact-shoulder;
                float stretch=Ease(((reach-shaft*.52f).magnitude-.55f)/.38f)*(1-Ease(Mathf.Abs(time)/.17f));
                // Rotate the whole face with the shaft. Projecting the face onto the
                // reach axis becomes singular when the approaching arm points downcourt.
                Quaternion face=Quaternion.LookRotation(normal,shaft);
                Quaternion adjust=Quaternion.identity;
                if(reach.sqrMagnitude>.001f)
                    adjust=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(shaft,reach.normalized),.94f*stretch);
                // Flatten the string bed on tight pickups, with the wrist slightly
                // behind the shuttle. Pivot about the sweet spot until contact.
                float tight=Ease((.53f-(depth-contact.z))/.43f);
                var parallel=Quaternion.AngleAxis(-sign*Mathf.Lerp(105,13,high),Vector3.forward)
                    *Quaternion.Euler(3.5f,0,0);
                face=Quaternion.Slerp(face,parallel,tight);
                adjust=Quaternion.Slerp(adjust,Quaternion.identity,tight);
                shaft=face*Vector3.up;
                Vector3 hinge=adjust*(face*Vector3.right);
                shaft=adjust*shaft;
                float whip=Mathf.Atan(time/(.106f-.046f*high*drive))*Mathf.Rad2Deg;
                float angle=whip*(serve?.57f:Mathf.Lerp(.63f,1.23f,high)*(.76f+drive*.28f));
                angle*=1-.78f*tight;
                if(block)angle*=.38f;
                if(brush)angle*=.57f;
                float through=Ease(time/.24f);
                float roll=(Ease((time+.11f)/.22f)-.5f)*sign*(brush?58:block?8:high*63+16);
                roll*=1-.8f*tight;
                var rotation=Quaternion.AngleAxis(-sign*through*high*drive*48*(1-tight),vertical)
                    *Quaternion.AngleAxis(angle,hinge)*Quaternion.AngleAxis(roll,shaft);
                // Interpolate the ready-to-face adjustment separately from the swing.
                // This avoids a shortest-path quaternion flip halfway through recovery.
                racket.localRotation=Quaternion.Slerp(Quaternion.identity,rotation,weight)*adjust*Quaternion.Slerp(ready,face,weight);
                Vector3 grip=contact-shaft*.52f;
                Vector3 wind=shoulder+across*sign*(.23f+.12f*high)+Vector3.up*Mathf.Lerp(-.34f,.34f,high)
                            +normal*(.14f-.29f*high);
                Vector3 finish=shoulder+normal*(.38f+.12f*low)-across*(high*.38f*drive)+Vector3.up*(.08f-.35f*high);
                finish+=across*(1-sign)*high*.36f*drive;
                if(brush){wind=Vector3.Lerp(grip,wind,.32f);finish+=across*(sign*.24f);}
                if(block)wind=Vector3.Lerp(grip,wind,.24f);
                if(block)finish=Vector3.Lerp(grip,finish,.28f);
                if(serve)wind=hand;
                float shorten=Mathf.Max(close,tight);
                finish=Vector3.Lerp(finish,shoulder+new Vector3(.17f*sign,-.13f,.09f),shorten);
                // The wrist leads the head and continues through impact instead of stopping there.
                float pass=Mathf.Clamp(time,-.18f,.24f);
                var path=Vector3.Lerp(normal,new Vector3(-.5f*sign,.36f,.06f),shorten*Ease(time/.10f));
                Vector3 target=grip+path*(pass*(block?.68f:brush?.86f:1.48f+drive*.87f));
                // A little shoulder travel keeps the elbow from overextending before impact.
                float margin=Ease(Mathf.Abs(pass)/.105f);
                target=Vector3.Lerp(target,shoulder+Vector3.ClampMagnitude(target-shoulder,.635f),margin);
                target=Vector3.Lerp(target,time<0?wind:finish,Ease(Mathf.Abs(pass)/(time<0?.18f:.24f)));
                hand=Vector3.Lerp(hand,target,weight);
            }
            // Smoothly absorb the last centimetres in the elbow before the
            // arm solve. The racket and grip always move together, even at rest.
            float stop=depth-FrontEdge(racket.localRotation)-.009f-postMargin;
            float reserve=.024f*Ease(Mathf.Abs(time)/.075f);
            if(reserve>.0001f && hand.z>stop-reserve && hand.z<stop+reserve){
                float excess=hand.z-stop+reserve;
                hand.z-=excess*excess/(4*reserve);
            }else hand.z=Mathf.Min(hand.z,stop);
            racket.localPosition=hand;
        }
    }
 }
}
