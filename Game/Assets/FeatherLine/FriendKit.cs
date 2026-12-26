using UnityEngine;

namespace FeatherLine {
    public sealed partial class CourtView {
        PlayerCard remoteCard;
        Figure cpuFigure,friendFigure;
        float cardTime;
        string FriendTag=>touring?tour.names[farId]:campusPlay?CampusSeason.Names[fixtureRival]:remoteCard?.tag??(link!=null?"...":"LIN");

        bool gotKit,kitConfirmed;
        float retryKitAt;
        int kitAttempts;
        void SendCard(){
            var p=Look;
            link.Send(KitPacket.Encode(p.tag,p.hand,p.build,p.kit,p.bat,p.line,p.tension,p.style,gotKit));
            if(kitAttempts++==0){
                // Earlier releases read only the four-letter card.
                var old=new byte[]{4,1,0,0,0,0,(byte)(p.hand+2*p.build+8*p.kit),
                    (byte)(p.bat+4*p.line+16*p.tension),(byte)p.style};
                for(int i=0;i<Mathf.Min(4,p.tag.Length);i++)old[i+2]=(byte)p.tag[i];
                link.Send(old);
            }
            retryKitAt=NowUI+.8f;
        }
        void ReceiveCard(byte[] msg){
            if(!KitPacket.Decode(msg,out string tag,out int bits))return;
            bool legacy=msg[1]==1;
            if(legacy && remoteCard!=null)return;
            if(!legacy && gotKit){
                if((msg[1]&1)!=0)kitConfirmed=true;
                else if(NowUI>=retryKitAt)SendCard();
                return;
            }
            var p=new PlayerCard{
                tag=tag,hand=bits&1,build=(bits>>1)&3,kit=(bits>>3)&3,
                bat=(bits>>5)&3,line=(bits>>7)&3,tension=(bits>>9)&7,style=bits>>12
            };
            if(!p.Valid())return;
            if(friendFigure==null){
                friendFigure=new Figure(this,false){Remote=true};
                friendFigure.root.localRotation=Quaternion.Euler(0,180,0);
            }
            if(cpuFigure==null)cpuFigure=opponent;
            cpuFigure.root.gameObject.SetActive(false);
            opponent=friendFigure;
            opponent.Dress(p);
            opponent.root.gameObject.SetActive(true);
            duel.Away.LeftHanded=p.hand==1;
            remoteCard=p;cardTime=NowUI;
            if(!legacy){
                gotKit=true;kitConfirmed=(msg[1]&1)!=0;SendCard();
            }
        }
        void ClearFriend(){
            remoteCard=null;gotKit=kitConfirmed=false;kitAttempts=0;
            if(cpuFigure==null)return;
            friendFigure.root.gameObject.SetActive(false);
            opponent=cpuFigure;cpuFigure=null;
        }
        void ShowFriendKit(float w){
            var p=remoteCard;
            float x=w-488;
            Fill(x,146,462,80,Panel);Fill(x,146,3,80,Cyan);
            Type(x+16,151,430,33,p.tag+"    /    "+options[2][p.hand]+"    "+options[5][p.style]+"    "+options[4][p.kit],17,ui,Mint);
            Type(x+360,184,88,33,duel.Home.Professional?"专业模式":"标准模式",17,ui,Ice,TextAnchor.MiddleRight);
            Keys(x+16,184,350,33,options[6][p.bat]+"    "+options[7][p.line]+"    "+(20+2*p.tension)+" lb      [ B ]",17,ui,Color.white);
        }
    }
}
