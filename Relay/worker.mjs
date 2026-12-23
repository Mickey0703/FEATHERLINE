import { DurableObject } from "cloudflare:workers";

export default {
  async fetch(request, env) {
    const route = /^\/v1\/(host|join)\/([0-9]{6})$/.exec(new URL(request.url).pathname);
    if (!route || request.headers.get("Upgrade")?.toLowerCase() !== "websocket")
      return new Response("FeatherLine", { status: 404 });
    const ip = request.headers.get("CF-Connecting-IP") || "local";
    if (!(await env.ENTRIES.limit({key: ip})).success) return new Response(null,{status:429});
    return env.COURT.get(env.COURT.idFromName(route[2])).fetch(request);
  }
};

export class Court extends DurableObject {
  fetch(request) {
    const host = new URL(request.url).pathname.startsWith("/v1/host/");
    const peers = this.ctx.getWebSockets();
    if (host ? peers.length !== 0 : peers.length !== 1 || !this.ctx.getWebSockets("host").length)
      return new Response(null, {status:409});
    const pair = new WebSocketPair();
    const socket = pair[1];
    this.ctx.acceptWebSocket(socket,[host ? "host" : "guest"]);
    const ip=request.headers.get("CF-Connecting-IP") || "local";
    const now=Date.now();
    if (host) {
      socket.serializeAttachment({ip,until:now+600000,phase:"waiting"});
      socket.send("WAIT");
    } else {
      const first=peers[0], info=first.deserializeAttachment();
      if (info.until<now) {
        first.close(1000,"Expired"); socket.close(1000,"Expired");
      } else {
        const state={until:now+7200000,phase:"play"};
        socket.serializeAttachment(state); first.serializeAttachment(state);
        first.send(ip===info.ip ? "OFFER" : "RELAY");
        if(ip!==info.ip)socket.send("RELAY");
      }
    }
    return new Response(null,{status:101,webSocket:pair[0]});
  }
  webSocketMessage(ws,msg) {
    const peer=this.ctx.getWebSockets().find(s=>s!==ws);
    const state=ws.deserializeAttachment();
    const host=this.ctx.getTags(ws).includes("host");
    const now=Date.now();
    if(now>state.until || !peer || state.phase!=="play")return ws.close(1008,"Expired");
    if(typeof msg==="string"){
      if(host && /^FL6\/[0-9.]{7,15}\/45860\/[0-9a-f]{32}$/.test(msg))return peer.send(msg);
      if(msg==="RELAY" || (!host && msg==="DIRECT")){
        peer.send(msg);ws.send(msg);return;
      }
      return ws.close(1008,"Control");
    }
    if(msg.byteLength<1 || msg.byteLength>(host?60000:64))return ws.close(1009,"Size");
    if(!state.start || now-state.start>=1000){state.start=now;state.count=0;}
    if(++state.count>90)return ws.close(1008,"Rate");
    ws.serializeAttachment(state);
    peer.send(msg);
  }
  webSocketClose(ws) {
    for(const peer of this.ctx.getWebSockets())if(peer!==ws)peer.close(1000,"Left");
  }
  webSocketError(ws) { this.webSocketClose(ws); }
}
