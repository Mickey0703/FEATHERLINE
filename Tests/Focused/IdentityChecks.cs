using System;
using FeatherLine;
class IdentityChecks {
    static int checks;
    static void Check(bool ok,string name){if(!ok){Console.WriteLine("FAIL "+name);Environment.Exit(1);}checks++;}
    static void Main(){
        string tag;int fields;
        foreach(string name in new[]{"A","ZZZZZZZZZZ","FEATHERABC","WU","ABCDEF","ABCDEFGHIJ"})
        for(int hand=0;hand<2;hand++)for(int build=0;build<3;build++)for(int kit=0;kit<4;kit++)
        for(int bat=0;bat<3;bat++)for(int line=0;line<3;line++)for(int tension=0;tension<5;tension++)for(int style=0;style<3;style++){
            var msg=KitPacket.Encode(name,hand,build,kit,bat,line,tension,style,true);
            Check(KitPacket.Decode(msg,out tag,out fields) && tag==name &&
                  fields==hand+2*build+8*kit+32*bat+128*line+512*tension+4096*style,"kit");
        }
        Check(KitPacket.Decode(new byte[]{4,1,87,85,0,0,8,32,2},out tag,out fields) && tag=="WU","legacy");
        Check(!KitPacket.Decode(new byte[9],out tag,out fields),"invalid");
        var g=new Singles();var m=g.Score;
        g.FriendMatch(1);g.SyncChances=true;
        for(int i=0;i<11;i++){m.Point(true);m.Point(false);}
        for(int i=0;i<3;i++)m.Point(true);
        Check(m.Banner=="3 GAME POINT","three");
        m.Point(false);Check(m.Banner=="2 GAME POINT","two");
        m.Point(false);Check(m.Banner=="GAME POINT","third");
        var guest=new Singles();guest.FriendMatch(1);
        guest.Mirror(g.Snapshot());guest.Mirror(g.Snapshot());
        Check(guest.Score.Banner==m.Banner,"mirror");
        m.Point(false);Check(m.Banner=="","tie");
        m.Point(false);Check(m.Banner=="GAME POINT","other");
        m.Point(true);m.Point(true);Check(m.Banner=="GAME POINT","regain");
        m.Point(true);Check(m.Banner=="","end");m.NextGame();
        for(int i=0;i<12;i++){m.Point(true);m.Point(false);}
        m.Point(true);m.Point(true);Check(m.Banner=="2 MATCH POINT","two match");
        m.Point(false);Check(m.Banner=="MATCH POINT","second match");
        m.Point(false);m.Point(false);Check(m.Banner=="GAME POINT","reset game");
        m.Point(false);m.NextGame();
        for(int i=0;i<13;i++){m.Point(true);m.Point(false);}
        m.Point(true);Check(m.Banner=="MATCH POINT","match carry");
        m.Point(false);m.Point(false);Check(m.Banner=="MATCH POINT","opponent");
        m.Point(true);
        for(int i=15;i<20;i++){m.Point(true);m.Point(false);}
        Check(m.Banner=="DECIDING POINT","20-all");
        m.Point(false);Check(m.Banner=="","final");
        Console.WriteLine("CAP A="+m.Conversion(true,false)+" B="+m.Conversion(false,false));
        // A led at 14:13, 16:15 through 20:19, and both contested 20:20.
        Check(m.Conversion(true,false)=="0 / 7" && m.Conversion(false,false)=="1 / 2","both at cap");
        var hs=new Singles();hs.FriendMatch(1);hs.SyncChances=true;
        var match=hs.Score;
        for(int game=0;game<2;game++){
            for(int i=0;i<11;i++){match.Point(true);match.Point(false);}
            for(int i=0;i<3;i++)match.Point(true);
            Check(match.ChancesA==0,"unplayed");
            if(game==1){match.Point(false);match.Point(false);}
            match.Point(true);
            hs.Games.Add(new Singles.GameScore(match.A,match.B));
            Check(match.Conversion(true,false)==(game==0?"1 / 1":"1 / 3"),"game totals");
            if(game==0)match.NextGame();
        }
        Check(match.Conversion(true,true)=="2 / 4","match totals");
        guest.Mirror(hs.Snapshot());guest.Mirror(hs.Snapshot());
        Check(guest.Score.Conversion(false,true)=="2 / 4" && guest.Score.Conversion(false,false)=="1 / 3","mirrored totals");
        Console.WriteLine("IDENTITY_POINTS_PASS "+checks);
    }
}
