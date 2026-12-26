using System;
using System.Net;
using System.Net.Sockets;
using System.Net.NetworkInformation;
using System.Collections.Generic;
using UnityEngine;

namespace FeatherLine {
    public sealed partial class CourtView {
        MatchLink link;
        bool localRoom,typingCode;
        string digits="";
        bool ViaRelay=>link is RoomRelay relay && !relay.Direct && !relay.P2P;
        readonly List<IPAddress> addresses=new List<IPAddress>();
        int adapter;
        bool backgroundBefore,holdInput,peerSeen;
        float exitUntil,nextPacket;
        Shot? guestShot,pendingStroke;
        int strokeSequence,jumpSequence;
        double pendingJump;
        Vector2 pendingAim,lastDirection;
        bool lastSprint,lastHold;
        float nextProbe,nextEdge;
        MatchLink Transport=>link is RoomRelay r?r.Transport:link;
        string roomNote="";
        void ShowRoom(){
            backgroundBefore=Application.runInBackground;
            addresses.Clear();
            foreach(var card in NetworkInterface.GetAllNetworkInterfaces()){
                if(card.OperationalStatus!=OperationalStatus.Up)continue;
                foreach(var u in card.GetIPProperties().UnicastAddresses){
                    var ip=u.Address;
                    if(ip.AddressFamily==AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip) && !addresses.Contains(ip))addresses.Add(ip);
                }
            }
            addresses.Add(IPAddress.Loopback);
            adapter=0;roomNote="";typingCode=localRoom=false;Open(Page.Room);
        }
        void LeaveRoom(string reason){
            ClearScene();pendingFilm=0;viewing=highlightOnly=false;
            CloseLink();
            ClearFriend();
            link=null;typingCode=false;guestShot=null;exitUntil=0;paused=false;
            Application.runInBackground=backgroundBefore;
            roomNote=reason;
            DressForPlay();
            if(duel.Friends)Rematch(Environment.TickCount);
            Open(reason==""?Page.Home:Page.Room);
            Lobby();
        }
        void CloseLink(){
            if(link is RoomRelay room)room.ReleasePeer();
            if(link!=null)link.Dispose();
        }
        void OnDestroy(){CloseLink();if(lineMaterial!=null)Destroy(lineMaterial);}
        Rect RoomRow(int i){return new Rect(canvasW/2-310,canvasH/2-96+i*62,620,55);}
        void RoomPanel(){
            float x=canvasW/2-352,y=canvasH/2-258;
            Fill(0,0,canvasW,canvasH,new Color(0,.015f,.04f,.59f));
            Fill(x,y,704,516,Solid);Glow(x,y,104,Wire,.56f);
            Words(x+42,y+24,450,"好友对战",35,Color.white);
            Type(x+464,y+34,198,36,link!=null && !link.Host?"跟随房主":professional?"建房模式  /  专业":"建房模式  /  标准",18,ui,Cyan,TextAnchor.MiddleRight);
            var relay=link as RoomRelay;
            string heading=typingCode?"输入好友发来的六位房间码":localRoom?"请让两台电脑连接到同一局域网。": "创建房间后，把六位房间码发给好友。";
            if(link!=null)heading=link.Host?(relay!=null && !relay.Registered?"正在创建房间":"已创建房间，等待好友加入"):"正在连接房主";
            if(relay!=null && relay.Negotiating)heading="正在连接   /   P2P";
            Words(x+42,y+96,620,heading,19,Frost);
            string[] options=link==null?(typingCode?new[]{digits.PadRight(6,'_'),"加入房间","返回"}:
                localRoom?new[]{"创建直连房间","从剪贴板加入","切换本机地址     "+addresses[adapter],"返回"}:
                new[]{"创建房间","输入房间码","局域网直连","联机姓名与球衣","返回"}):
                link.Host?new[]{relay==null?"复制邀请":"复制房间码","取消房间"}:new[]{"取消连接"};
            for(int i=0;i<options.Length;i++){
                var r=RoomRow(i);
                bool active=selected==i;
                Edge(r.x,r.y,r.width,r.height,active);
                Type(r.x+24,r.y,568,r.height,options[i],22,ui,active?Ice:Color.white);
            }
            if(link!=null && link.Host){
                if(relay==null){
                    Words(x+42,y+329,616,"请把邀请发给好友。好友复制后，选择“从剪贴板加入”。",18,Frost);
                    Type(x+42,y+380,620,36,addresses[adapter]+"   /   TCP 45860",20,codeFont,Cyan);
                }else if(relay.Registered){
                    Type(x+42,y+317,620,90,relay.Invite.Substring(0,3)+"  "+relay.Invite.Substring(3),68,brand,Ice,TextAnchor.MiddleCenter);
                    Words(x+42,y+413,620,"房间码仅发给好友，十分钟内有效",17,Frost,TextAnchor.MiddleCenter);
                }
            }
            KeyWords(x+42,y+468,620,roomNote,17,Cyan);
        }
        void RoomSelect(){
            try{
                if(link==null){
                    if(typingCode){
                        if(selected==2){typingCode=false;selected=1;roomNote="";return;}
                        if(digits.Length!=6){roomNote="请输入六位数字";return;}
                        link=new RoomRelay(digits,addresses[adapter]);typingCode=false;
                    }else if(!localRoom){
                        if(selected==4){LeaveRoom("");return;}
                        if(selected==3){Open(Page.Settings);SwitchTab(4);selected=2;return;}
                        if(selected==2){localRoom=true;selected=0;roomNote="";return;}
                        if(selected==1){typingCode=true;digits="";selected=0;roomNote="可按 Ctrl + V 粘贴，按 Enter 加入";return;}
                        link=new RoomRelay(null,addresses[adapter]);
                    }else if(selected==2){adapter=(adapter+1)%addresses.Count;roomNote="";return;}
                    else if(selected==3){localRoom=false;selected=0;roomNote="";return;}
                    else if(selected==0){
                        link=new CourtLink(addresses[adapter],CourtLink.Port);
                        roomNote="点击复制邀请，只发给可信好友";
                    }else{
                        link=new CourtLink(GUIUtility.systemCopyBuffer);
                        roomNote="";
                    }
                    selected=0;Application.runInBackground=true;
                }else if(link.Host && selected==0){
                    if(link is RoomRelay waiting && !waiting.Registered)return;
                    GUIUtility.systemCopyBuffer=link.Invite;
                    roomNote="邀请已复制";
                }else LeaveRoom("连接已取消");
            }catch(FormatException){roomNote="请先复制完整的好友邀请";}
            catch(SocketException){roomNote="无法创建房间，请切换本机地址或检查端口";}
        }
        void RoomUpdate(){
            try{
                if(link is RoomRelay route){
                    route.TickPeer();
                    if(route.Resync){
                        duel.RefreshFlight();SendCard();nextPacket=0;nextProbe=0;
                        route.Synced();
                    }
                }
                if(link!=null && link.Closed){
                    if(link is RoomRelay lost)Debug.LogWarning("Room transport "+lost.Failure);
                    LeaveRoom(page==Page.Room?"连接失败，请检查网络和房间码，或使用局域网直连":"连接已断开，请重新邀请");return;
                }
                if(page==Page.Room){
                    Lobby();
                    if(link!=null && link.Ready){
                        if(probeRoom)Debug.Log("ROOM_PATH "+(link is RoomRelay rv && rv.P2P?"P2P":ViaRelay?"relay":"LAN"));
                        Begin(true);duel.FriendMatch(1);nextPacket=nextProbe=nextEdge=0;peerSeen=false;
                        pendingStroke=null;jumpSequence=0;lastDirection=Vector2.zero;lastSprint=lastHold=false;
                        SendCard();
                        if(link.Host)link.Send(duel.Snapshot());
                        return;
                    }
                    if(Input.GetKeyDown(KeyCode.Escape)){
                        if(link==null && (typingCode || localRoom)){typingCode=localRoom=false;selected=0;roomNote="";return;}
                        LeaveRoom("");return;
                    }
                    if(typingCode){
                        bool paste=(Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl)) && Input.GetKeyDown(KeyCode.V);
                        if(paste)digits="";
                        string input=paste?GUIUtility.systemCopyBuffer:Input.inputString;
                        foreach(char c in input){
                            if(c>='0' && c<='9' && digits.Length<6)digits+=c;
                            if(c=='\b' && digits.Length>0)digits=digits.Substring(0,digits.Length-1);
                        }
                    }
                    int n=link==null?(typingCode?3:localRoom?4:5):link.Host?2:1;
                    if(Input.GetKeyDown(KeyCode.DownArrow))selected=(selected+1)%n;
                    if(Input.GetKeyDown(KeyCode.UpArrow))selected=(selected+n-1)%n;
                    Vector3 p=Input.mousePosition;
                    bool click=Input.GetMouseButtonDown(0);
                    if(click || (p-lastMouse).sqrMagnitude>1){
                        lastMouse=p;
                        for(int i=0;i<n;i++)if(RoomRow(i).Contains(new Vector2(p.x/unit,(Screen.height-p.y)/unit))){
                            selected=i;if(click){RoomSelect();return;}
                        }
                    }
                    if(Input.GetKeyDown(KeyCode.Return))RoomSelect();
                    return;
                }
                if(!viewing && Input.GetKeyDown(KeyCode.Escape)){
                    if(NowUI<exitUntil){LeaveRoom("");return;}
                    exitUntil=NowUI+2;
                }
                PlayFriends();
            }catch(Exception ex){
                Debug.LogWarning("Friend room: "+ex.GetType().Name);
                LeaveRoom("连接异常，已返回房间");
            }
        }
        void PlayFriends(){
            bool host=link.Host;
            var before=duel.State;
            var previous=practice.Path;
            byte[] packet;bool received=false;
            double oldX=practice.X,oldZ=practice.Z;
            while((packet=link.Receive())!=null){
                if(packet.Length==9 && packet[0]==4){ReceiveCard(packet);continue;}
                received=true;
                if(host){
                    if(probeRoom && duel.Points==0 && duel.Rally==1 && !duel.Away.Armed.HasValue)
                        Debug.Log("FIRST_INPUT "+duel.Timer.ToString("F3"));
                    duel.AcceptControls(packet);
                }
                else duel.Mirror(packet);
            }
            if(!kitConfirmed && kitAttempts<8 && NowUI>=retryKitAt)SendCard();
            if(!peerSeen){
                if(!received)return;
                peerSeen=true;
                if(probeRoom)Debug.Log("FRIEND_READY ms="+Mathf.RoundToInt(1000*(NowUI-opened)));
            }
            if(duel.FastPeer && NowUI>=nextProbe){
                if(probeRoom)Debug.Log("PEER_RTT "+Transport.Rtt);
                Transport.Probe();nextProbe=NowUI+.5f;
            }
            if(!host && practice.Path!=previous && duel.State==RallyState.Play){
                if(duel.Service)speaker.PlayOneShot(launch,.72f);
                else CourtSound(duel.LastA?practice:duel.Away,duel.LastA?1:.72f);
            }
            if(duel.Show!=Segment.Live){
                if(!host && NowUI>=nextPacket){
                    link.Send(duel.Controls(0,0,false,false,false,null,0,0));nextPacket=NowUI+.08f;
                }
                DirectShow(host);
                if(host && (NowUI>=nextPacket || duel.Show==Segment.Live)){
                    link.Send(duel.Snapshot());nextPacket=NowUI+1f/30;
                }
                return;
            }
            if(paintedSegment!=Segment.Live){ClearScene();Present(true);}
            if(duel.State!=RallyState.Final && viewing){viewing=highlightOnly=false;Present(true);}
            CycleStats();
            if(duel.State==RallyState.Final && !duel.ReadyHome && !probeRoom && FilmInput()){
                if(NowUI>=nextPacket){
                    link.Send(host?duel.Snapshot():duel.Controls(0,0,false,false,false,null,0,0));
                    nextPacket=NowUI+.08f;
                }
                return;
            }
            if(duel.State!=RallyState.Final && Input.GetKeyDown(KeyCode.Tab)){broadcast=!broadcast;SetCamera(true);}
            if(Input.GetKeyDown(KeyCode.H))assists=!assists;
            bool enter=Input.GetKeyDown(KeyCode.Return);
            if(probeRoom){
                if(host && duel.Round==1 && duel.Points==1 && duel.State==RallyState.Serve){
                    // Inject a late-rally winner to exercise the real replay transport.
                    duel.Film.Begin();duel.Rally=8;duel.Away.Stroke=Shot.Smash;
                    duel.Away.Contact=new V3(.5,2.66,-3.1);
                    duel.StartFlight(false,Flight.Guided(duel.Away.Contact,Shot.Smash,2.25,4.25));
                }
                if(duel.Round==1 && duel.State==RallyState.Serve && duel.Score.AServes && NowUI>=nextPacket)Hit(Shot.Clear);
                if(duel.BreakSeconds>0 || duel.State==RallyState.Final)enter=true;
            }
            bool jump=!probeRoom && Input.GetKeyDown(KeyCode.Space) && duel.State==RallyState.Play;
            if(enter && (duel.BreakSeconds>0 || duel.State==RallyState.Final))duel.ReadyHome=true;
            if(enter && duel.State==RallyState.Serve && duel.Score.AServes)Hit(Shot.Clear);
            if(!probeRoom && (duel.State==RallyState.Play || duel.State==RallyState.Serve))ReadStroke();
            float h=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
            float v=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
            bool sprint=Input.GetKey(KeyCode.LeftShift);
            double dt=duel.BreakSeconds>0?Time.unscaledDeltaTime:Math.Min(.05,Time.deltaTime)*.85;
            if(probeRoom){
                h=v=0;sprint=false;
                if(!host && duel.Round==1 && duel.Points==0 && practice.Phase==Stage.Incoming){
                    // Brake before reaching the marker so delayed observations do not cause oscillation.
                    h=Mathf.Clamp((float)(practice.Landing.X-practice.X)*.8f,-1,1);
                    v=Mathf.Clamp((float)(practice.Landing.Z-practice.Z)*.8f,-1,1);
                    sprint=false;aim=new Vector2(1.25f,2.15f);if(NowUI>=nextPacket)guestShot=Shot.Drop;
                }
            }
            float cadence=ViaRelay?(duel.State==RallyState.Play?1f/30:.12f):1f/60;
            // Send key edges promptly. Tiny analog changes use the normal cadence.
            var direction=new Vector2(Mathf.Round(h),Mathf.Round(v));
            bool changed=duel.State==RallyState.Play && NowUI>=nextEdge &&
                (direction!=lastDirection || sprint!=lastSprint || holdInput!=lastHold);
            if(changed){
                lastDirection=direction;lastSprint=sprint;lastHold=holdInput;
                nextEdge=NowUI+1f/60;
            }
            if(host){
                if(probeRoom && duel.Points>0)dt=.18;
                if(jump)practice.Leap();
                if(duel.ReadyHome && duel.ReadyAway){
                    if(duel.State==RallyState.Final){
                        int round=duel.Round+1;
                        Rematch(Environment.TickCount);duel.FriendMatch(round);duel.Away.LeftHanded=remoteCard?.hand==1;Entrance();
                    }else duel.SkipBreak();
                }
                if(before==RallyState.Serve && duel.State==RallyState.Play)speaker.PlayOneShot(launch,.72f);
                UpdateRally(dt,h,v,sprint);
                if(previous!=practice.Path || before!=duel.State || changed || jump || NowUI>=nextPacket){
                    duel.SyncChances=gotKit;
                    var snapshot=duel.Snapshot();
                    link.Send(snapshot);nextPacket=NowUI+cadence;
                    if(probeRoom && previous!=practice.Path && practice.Path!=null && duel.Points==0)
                        Debug.Log("FLIGHT_BYTES "+snapshot.Length+" samples="+practice.Path.Path.Count);
                }
            }else{
                if(before!=RallyState.Play || duel.State!=RallyState.Play || previous!=practice.Path){
                    pendingStroke=null;jumpSequence=0;
                }
                if(guestShot.HasValue || jump || changed || (enter && !probeRoom) || NowUI>=nextPacket){
                    link.Send(duel.Controls(h,v,sprint,jump,holdInput,guestShot,aim.x,aim.y));
                    if(duel.FastPeer && guestShot.HasValue && practice.Phase==Stage.Incoming){
                        pendingStroke=guestShot;pendingAim=aim;strokeSequence=duel.InputSequence;
                    }
                    if(duel.FastPeer && jump && practice.Jump>.72){
                        pendingJump=0;jumpSequence=duel.InputSequence;
                    }
                    guestShot=null;nextPacket=NowUI+cadence;
                }
                // Preview the local windup until the host acknowledges this input.
                // Contact, flight, stamina and score are always reconciled to the host.
                if(duel.Acknowledged>=strokeSequence)pendingStroke=null;
                if(pendingStroke.HasValue)practice.Request(pendingStroke.Value,pendingAim.x,pendingAim.y);
                if(duel.Acknowledged>=jumpSequence)jumpSequence=0;
                if(duel.State==RallyState.Play){
                    if(jumpSequence!=0){
                        practice.Jump=pendingJump;pendingJump+=dt;
                    }
                    if(before==RallyState.Play && Math.Abs(oldX-practice.X)+Math.Abs(oldZ-practice.Z)<.8){
                        practice.X+=(oldX-practice.X)*.67;practice.Z+=(oldZ-practice.Z)*.67;
                    }
                    lag+=dt;
                    while(lag>=Practice.Tick){practice.Move(h,v,sprint);lag-=Practice.Tick;}
                }
                else if(!received && duel.State!=RallyState.Serve){
                    // Interpolate visual clocks only. State changes always come from the host.
                    duel.Timer+=dt;
                    if(duel.BreakSeconds>0)duel.Timer=Math.Min(duel.Timer,Singles.BreakIntro+duel.BreakSeconds-.001);
                }
                Present(before!=duel.State && duel.State==RallyState.Serve);
            }
        }
    }
}
