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
            backhand=!serve && (time<0?m.AcrossBody(pos.x+contact.x):m.Backhand);
            brush=m.Style==Variant.Spin;
            block=m.Style==Variant.Block;
            drive=shot==Shot.Smash?1:shot==Shot.Clear?.73f:.32f;
            Vector3 plan=new Vector3(outgoing.x,0,outgoing.z).normalized;
            if(plan.sqrMagnitude<.5f)plan=Vector3.forward;
            yaw=Mathf.Atan2(plan.x,plan.z)*Mathf.Rad2Deg;
            float slope=outgoing.y/Mathf.Max(.1f,new Vector2(outgoing.x,outgoing.z).magnitude);
            normal=(plan+Vector3.up*Mathf.Clamp(slope,-.33f,Mathf.Lerp(.82f,.23f,high))).normalized;
            float begin=serve?.37f:Mathf.Lerp(.52f,.83f,high);
            float gather=Ease((time+begin)/(begin-(serve?.13f:.24f)));
            float recover=Ease((time-.21f)/.34f);
            weight=gather*(1-recover);
            coil=gather*(1-Ease((time+.23f)/.26f));
            extend=Ease((time+.17f)/.17f)*(1-Ease(time/.23f));
            float unwind=Ease((time+.25f)/.39f);
            turn=weight*(yaw*Mathf.Lerp(.48f,.85f,unwind)+Mathf.Lerp(serve?18:36+38*high,-16-31*high*drive,unwind));
            if(backhand)turn-=weight*(44*coil+18*extend);
            if(!staged && time<=0 && !m.Armed.HasValue && m.Phase==Stage.Incoming){
                weight*=.62f;turn*=.62f;
            }
        }
        public void Swing(Vector3 shoulder,ref Vector3 hand,Transform racket){
            Vector3 rest=new Vector3(.36f,.89f,.35f).normalized;
            if(serve){
                float hold=time==2?1:1-Ease((time-.21f)/.34f);
                hand=Vector3.Lerp(hand,new Vector3(.39f,1.21f,.27f),hold);
                rest=Vector3.Slerp(rest,new Vector3(-.64f,-.58f,.5f).normalized,hold);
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
                Vector3 hinge=Vector3.Cross(shaft,normal).normalized;
                Quaternion face=Quaternion.LookRotation(normal,shaft);
                float whip=Mathf.Atan(time/(.106f-.046f*high*drive))*Mathf.Rad2Deg;
                float angle=whip*(serve?.57f:Mathf.Lerp(.63f,1.23f,high)*(.76f+drive*.28f));
                if(block)angle*=.38f;
                float through=Ease(time/.24f);
                var rotation=Quaternion.AngleAxis(-through*high*drive*48,vertical)*Quaternion.AngleAxis(angle,hinge);
                // Interpolate the ready-to-face adjustment separately from the swing.
                // This avoids a shortest-path quaternion flip halfway through recovery.
                racket.localRotation=Quaternion.Slerp(Quaternion.identity,rotation,weight)*Quaternion.Slerp(ready,face,weight);
                Vector3 grip=contact-shaft*.52f;
                Vector3 wind=shoulder+across*sign*(.23f+.12f*high)+Vector3.up*Mathf.Lerp(-.34f,.34f,high)
                            +normal*(.14f-.29f*high);
                Vector3 finish=shoulder+normal*(.38f+.12f*low)-across*(high*.38f*drive)+Vector3.up*(.08f-.35f*high);
                if(brush)finish+=across*(sign*.24f);
                if(block)finish=Vector3.Lerp(grip,finish,.28f);
                if(serve)wind=hand;
                // The wrist leads the head and continues through impact instead of stopping there.
                float pass=Mathf.Clamp(time,-.18f,.24f);
                Vector3 target=grip+normal*(pass*(1.48f+drive*.87f));
                // A little shoulder travel keeps the elbow from overextending before impact.
                float margin=Ease(Mathf.Abs(pass)/.105f);
                target=Vector3.Lerp(target,shoulder+Vector3.ClampMagnitude(target-shoulder,.635f),margin);
                target=Vector3.Lerp(target,time<0?wind:finish,Ease(Mathf.Abs(pass)/(time<0?.18f:.24f)));
                hand=Vector3.Lerp(hand,target,weight);
            }
            racket.localPosition=hand;
        }
    }
 }
}
