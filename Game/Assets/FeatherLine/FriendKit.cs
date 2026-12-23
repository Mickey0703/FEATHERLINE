using UnityEngine;

namespace FeatherLine {
    public sealed partial class CourtView {
        PlayerCard remoteCard;
        Figure cpuFigure,friendFigure;
        float cardTime;
        string FriendTag=>touring?tour.names[farId]:campusPlay?CampusSeason.Names[fixtureRival]:remoteCard?.tag??"LIN";

        // Nine bytes so earlier clients can ignore the unknown control message.
        // Only cosmetic indices are exchanged. Never send stats or local saves.
        void SendCard(){
            var p=activeCard;
            var msg=new byte[]{4,1,0,0,0,0,(byte)(p.hand+2*p.build+8*p.kit),
                (byte)(p.bat+4*p.line+16*p.tension),(byte)p.style};
            for(int i=0;i<p.tag.Length;i++)msg[i+2]=(byte)p.tag[i];
            link.Send(msg);
        }
        void ReceiveCard(byte[] msg){
            if(msg[1]!=1 || msg[6]>=32 || msg[7]>=80 || remoteCard!=null)return;
            var p=new PlayerCard{
                tag=System.Text.Encoding.ASCII.GetString(msg,2,4).TrimEnd((char)0),
                hand=msg[6]&1,build=(msg[6]>>1)&3,kit=msg[6]>>3,
                bat=msg[7]&3,line=(msg[7]>>2)&3,tension=msg[7]>>4,style=msg[8]
            };
            if(!p.Valid())return;
            if(friendFigure==null){
                friendFigure=new Figure(this,false){Remote=true};
                friendFigure.root.localRotation=Quaternion.Euler(0,180,0);
            }
            cpuFigure=opponent;
            cpuFigure.root.gameObject.SetActive(false);
            opponent=friendFigure;
            opponent.Dress(p);
            opponent.root.gameObject.SetActive(true);
            remoteCard=p;cardTime=NowUI;
        }
        void ClearFriend(){
            remoteCard=null;
            if(cpuFigure==null)return;
            friendFigure.root.gameObject.SetActive(false);
            opponent=cpuFigure;cpuFigure=null;
        }
        void ShowFriendKit(float w){
            var p=remoteCard;
            float x=w-408;
            Fill(x,146,382,80,Panel);Fill(x,146,3,80,Cyan);
            Type(x+16,151,350,33,p.tag+"    /    "+options[2][p.hand]+"    "+options[5][p.style]+"    "+options[4][p.kit],17,ui,Mint);
            Type(x+16,184,350,33,options[6][p.bat]+"    "+options[7][p.line]+"    "+(20+2*p.tension)+" lb      [ B ]",17,ui,Color.white);
        }
    }
}
