"use strict";
const $=id=>document.getElementById(id);
const room=location.hash.slice(1);
const valid=x=>/^ts-[a-f0-9]{32}$/.test(x);
const random=()=>Array.from(crypto.getRandomValues(new Uint8Array(16)),x=>x.toString(16).padStart(2,"0")).join("");
const releaseURL="https://api.github.com/repos/kozmic13/tiger-stream/releases/latest";
async function release(){
 try{const r=await fetch(releaseURL);if(!r.ok)throw Error();const j=await r.json();const a=j.assets.find(a=>a.name==="TigerStream_Setup.exe")||j.assets.find(a=>a.name==="TigerStream_Portatil.zip");if(!a)throw Error();$("download").href=a.browser_download_url;$("release").textContent=(a.name.endsWith(".exe")?"Instalador Windows: ":"Versão portátil anterior (ZIP): ")+(a.size/1000000).toFixed(1)+" MB";}
 catch{$("release").textContent="O executável ainda não está disponível em Releases. Não há download pronto nesta versão.";}
}
$("join").onclick=()=>{try{let u=new URL($("invite").value.trim());if(u.origin!==location.origin||u.pathname!==location.pathname||!valid(u.hash.slice(1)))throw Error();location.hash=u.hash;location.reload();}catch{$("error").textContent="Convite inválido. Use um link Tiger Stream desta página.";}};
function launcher(){
 const id="ts-"+random(), token=random(), challenge=random();
 let socket, ready=false, pending=false, deadline;
 const start=$("start"), download=$("download"), status=$("launchstatus");
 const fallback=message=>{pending=false;clearTimeout(deadline);download.hidden=false;$("fallback").hidden=false;$("release").hidden=false;status.textContent=message;release();};
 try{
  socket=new WebSocket("wss://0.peerjs.com/peerjs?key=peerjs&id="+id+"&token="+token+"&version=1.5.5");
  socket.onmessage=e=>{try{const m=JSON.parse(e.data);if(m.type==="OPEN"){ready=true;return;}
   if(pending&&m.type==="OFFER"&&m.payload?.type==="data"&&m.payload?.metadata?.tigerLaunch===challenge){
    pending=false;clearTimeout(deadline);download.hidden=true;$("fallback").hidden=true;$("release").hidden=true;status.textContent="Tiger Stream aberto. Selecione a janela no aplicativo.";
   }
  }catch{}};
  socket.onclose=()=>{ready=false;if(pending)fallback("Não foi possível confirmar a abertura. Se o aplicativo abriu, continue nele.");};
  socket.onerror=()=>{ready=false;};
 }catch{}
 const beat=setInterval(()=>{if(socket?.readyState===1)socket.send(JSON.stringify({type:"HEARTBEAT"}));},5000);
 start.onclick=()=>{
  clearTimeout(deadline);pending=true;download.hidden=true;$("fallback").hidden=true;$("release").hidden=true;
  const params=new URLSearchParams();
  if(ready){params.set("launch",id);params.set("nonce",challenge);}
  const discord=/^discord=(ts-[a-f0-9]{32})\.([a-f0-9]{32})$/.exec(room);
  if(discord){params.set("bot",discord[1]);params.set("key",discord[2]);}
  start.href="tigerstream://open"+(params.size?"?"+params.toString():"");
  status.textContent="Abrindo Tiger Stream… Confirme a solicitação do navegador, se aparecer.";
  deadline=setTimeout(()=>fallback("Não recebemos confirmação de abertura. O aplicativo pode estar ausente, movido ou a confirmação pode ter sido bloqueada."),15000);
 };
 window.addEventListener("pagehide",()=>{clearInterval(beat);clearTimeout(deadline);socket?.close();});
}
if(!valid(room)){launcher();}else{
 $("home").hidden=true;$("viewer").hidden=false;
 let ws,pc,timer,closed=false;const viewer="ts-"+random();const token=random();const cid=random();let last=0,lastAt=0;
 const state=s=>{$("state").textContent=s;};
 const send=(type,payload)=>{if(ws?.readyState===1)ws.send(JSON.stringify({type,dst:room,payload:{type:"media",connectionId:cid,...payload}}));};
 const close=()=>{closed=true;clearInterval(timer);pc?.close();ws?.close();};
 async function offer(){
 pc=new RTCPeerConnection({iceServers:[{urls:"stun:stun.l.google.com:19302"}]});
 pc.addTransceiver("video",{direction:"recvonly"});pc.addTransceiver("audio",{direction:"recvonly"});
 const stream=new MediaStream();$("video").srcObject=stream;
 pc.ontrack=e=>{stream.addTrack(e.track);$("video").play().catch(()=>{$("sound").hidden=false;});};
 pc.onconnectionstatechange=()=>{const s=pc.connectionState;$("live").textContent=s==="connected"?"● AO VIVO":s;state(s==="connected"?"Conexão direta estabelecida.":s==="failed"?"Conexão direta falhou. Sua rede pode exigir TURN.":s==="closed"?"Transmissão encerrada.":"Conectando…");};
 await pc.setLocalDescription(await pc.createOffer());if(pc.iceGatheringState!=="complete")await new Promise(resolve=>{let t=setTimeout(resolve,4000);pc.addEventListener("icegatheringstatechange",()=>{if(pc.iceGatheringState==="complete"){clearTimeout(t);resolve();}});});
 send("OFFER",{sdp:{type:pc.localDescription.type,sdp:pc.localDescription.sdp}});
 }
 ws=new WebSocket("wss://0.peerjs.com/peerjs?key=peerjs&id="+viewer+"&token="+token+"&version=1.5.5");
 ws.onmessage=async e=>{try{const m=JSON.parse(e.data);if(m.type==="OPEN"){await offer();}else if(m.src===room&&m.payload?.connectionId===cid&&m.type==="ANSWER"){await pc.setRemoteDescription(m.payload.sdp);}else if(m.src===room&&m.type==="LEAVE"){state("Transmissão encerrada.");close();}else if(["EXPIRE","ERROR","ID-TAKEN"].includes(m.type)){state("Transmissão indisponível ou serviço de sinalização ocupado.");}}catch(err){state("Falha na negociação: "+err.message);}};
 ws.onerror=()=>state("Falha na sinalização. Verifique sua conexão.");ws.onclose=()=>{if(!closed&&pc?.connectionState!=="connected")state("Sinalização desconectada.");};
 timer=setInterval(async()=>{if(ws.readyState===1)ws.send(JSON.stringify({type:"HEARTBEAT"}));if(pc?.connectionState!=="connected")return;try{let n=0,w=0,h=0,f=0;for(const s of (await pc.getStats()).values())if(s.type==="inbound-rtp"){n+=s.bytesReceived||0;if(s.kind==="video"){w=s.frameWidth||0;h=s.frameHeight||0;f=s.framesPerSecond||0;}}const t=performance.now();const rate=lastAt?((n-last)*8/(t-lastAt)/1000).toFixed(2):"—";last=n;lastAt=t;$("stats").textContent=w+"×"+h+" · "+f+" FPS · "+rate+" Mbps · "+(n/1000000).toFixed(1)+" MB recebidos";}catch{}},2000);
 $("sound").onclick=()=>{$("video").muted=false;$("video").play().then(()=>{$("sound").hidden=true;}).catch(()=>{});};
 $("fullscreen").onclick=()=>{const v=$("video");if(v.requestFullscreen)v.requestFullscreen().catch(e=>state(e.message));else if(v.webkitEnterFullscreen)v.webkitEnterFullscreen();};
 $("pip").onclick=()=>{const v=$("video");if(v.requestPictureInPicture)v.requestPictureInPicture().catch(e=>state(e.message));else if(v.webkitSetPresentationMode)v.webkitSetPresentationMode("picture-in-picture");else state("Janela flutuante indisponível neste navegador.");};
 $("retry").onclick=()=>location.reload();window.addEventListener("pagehide",close);
 setTimeout(()=>{if(!closed&&pc?.connectionState!=="connected")state("Não foi possível conectar até agora. Confirme se o transmissor está ao vivo e tente Reconectar.");},18000);
}
