import { createHash, randomBytes } from 'node:crypto';
import { spawn } from 'node:child_process';
import { readFileSync, existsSync, writeFileSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { createInterface } from 'node:readline';

const input=createInterface({input:process.stdin});
const config=await new Promise(resolve=>input.once('line',s=>resolve(JSON.parse(s))));
input.on('close',()=>shutdown());
const {group,slot,music,stream,guild,token,python,status}=config;
if(!/^[a-f0-9]{64}$/.test(group)||!Number.isInteger(slot)||slot<0||slot>7)throw Error('Configuração da fila inválida.');
const id=n=>'th-'+createHash('sha256').update(group+':'+n).digest('hex').slice(0,40);
const peers=Array.from({length:8},(_,i)=>id(i)), self=peers[slot], lock=id('active');
const ticket=Date.now(), incarnation=randomBytes(16).toString('hex');
const members=new Map();let presence,lease,children=[],closed=false,hasLock=false,lockSince=0,lastProof=0,proof='',busy=false,backoff=0,stamp=0;
const url=p=>'wss://0.peerjs.com/peerjs?key=peerjs&id='+p+'&token='+randomBytes(16).toString('hex')+'&version=1.5.5';
const send=(ws,dst,metadata)=>{if(ws?.readyState===1)ws.send(JSON.stringify({type:'OFFER',dst,payload:{type:'data',connectionId:incarnation,metadata}}));};
function save(state){
 const ordered=[...members.values(),{slot,ticket,seen:Date.now()}].sort((a,b)=>a.slot===0?-1:b.slot===0?1:a.ticket-b.ticket||a.slot-b.slot);
 try{writeFileSync(status,JSON.stringify({state,slot,queue:ordered.map(x=>x.slot),music:children[0]?.exitCode===null?'Conectando / ativo':'Parado',stream:children[1]?.exitCode===null?'Conectando / ativo':'Parado',updated:Date.now()}));}catch{}
}
function stop(){
 for(const p of children){try{if(p.exitCode===null)spawn('taskkill.exe',['/PID',String(p.pid),'/T','/F'],{windowsHide:true,stdio:'ignore'});}catch{}}
 children=[];
}
function release(){
 stop();hasLock=false;lastProof=0;proof='';lockSince=0;
 const l=lease;lease=null;try{l?.close();}catch{}backoff=Date.now()+4000;
}
function shutdown(){if(closed)return;closed=true;release();try{presence?.close();}catch{}save('Encerrado');setTimeout(()=>process.exit(0),1200);}
function openPresence(){
 if(closed)return;
 const ws=new WebSocket(url(self));presence=ws;
 ws.addEventListener('message',e=>{try{
  const m=JSON.parse(e.data),v=m.payload?.metadata;
  if(m.type==='ERROR'||m.type==='ID-TAKEN'){ws.close();return;}
  if(m.type!=='OFFER'||!v||v.group!==group)return;
  if(m.src===lock&&v.kind==='proof'&&v.challenge===proof){lastProof=Date.now();return;}
  const ix=peers.indexOf(m.src);
  if(ix<0||ix===slot||v.kind!=='hello'||v.slot!==ix||!Number.isFinite(v.ticket)||v.ticket>Date.now()+60000)return;
  members.set(ix,{slot:ix,ticket:v.ticket,seen:Date.now()});
 }catch{}});
 ws.addEventListener('error',()=>{});
 ws.addEventListener('close',()=>{if(presence!==ws)return;release();members.clear();if(!closed)setTimeout(openPresence,5000);});
}
function acquire(){
 if(lease||closed||Date.now()<backoff)return;
 const ws=new WebSocket(url(lock));lease=ws;
 ws.addEventListener('message',e=>{try{
  const m=JSON.parse(e.data),v=m.payload?.metadata;
  if(m.type==='OPEN'){hasLock=true;lockSince=Date.now();return;}
  if(m.type==='ERROR'||m.type==='ID-TAKEN'){release();return;}
  if(m.type==='OFFER'&&m.src===self&&v?.kind==='verify'&&v.group===group)send(ws,self,{kind:'proof',group,challenge:v.challenge});
 }catch{}});
 ws.addEventListener('error',()=>{});
 ws.addEventListener('close',()=>{if(lease===ws)release();});
}
function start(){
 if(children.length||busy||!hasLock)return;
 busy=true;
 try{
  const common={windowsHide:true,stdio:'ignore'};
  const env={...process.env,TIGOR_PYTHON:python,TIGOR_NODE_RUNTIME:process.execPath,PYTHONUTF8:'1',TIGOR_STATUS_PATH:join(music,'.desktop','status.json')};
  const a=spawn(process.execPath,[join(music,'main.mjs')],{...common,cwd:music,env});
  const b=spawn(process.execPath,[stream],{...common,cwd:dirname(stream),env:{...process.env,DISCORD_TOKEN:token,DISCORD_GUILD_ID:guild}});
  children=[a,b];for(const p of children){p.on('error',()=>release());p.on('exit',()=>{if(children.includes(p))release();});}
 }catch{release();}finally{busy=false;}
}
openPresence();
setInterval(()=>{
 if(closed)return;const now=Date.now();
 for(const [k,v] of members)if(now-v.seen>18000)members.delete(k);
 if(presence?.readyState!==1){save('Reconectando');return;}
 presence.send(JSON.stringify({type:'HEARTBEAT'}));
 for(let i=0;i<peers.length;i++)if(i!==slot)send(presence,peers[i],{kind:'hello',group,slot,ticket});
 const order=[...members.values(),{slot,ticket}].sort((a,b)=>a.slot===0?-1:b.slot===0?1:a.ticket-b.ticket||a.slot-b.slot);
 if(order[0]?.slot!==slot){if(lease)release();save('Aguardando na fila');return;}
 if(!lease&&now-stamp>12000)acquire();
 if(hasLock){
  if(lease?.readyState!==1){release();return;}
  lease.send(JSON.stringify({type:'HEARTBEAT'}));
  if(lastProof&&now-lastProof>12000||!lastProof&&now-lockSince>12000){release();return;}
  if(lastProof&&now-lockSince>12000)start();
  proof=randomBytes(16).toString('hex');send(presence,lock,{kind:'verify',group,challenge:proof});
 }
 save(children.length?'Hospedando os dois bots':hasLock?'Validando posse':'Aguardando na fila');
},4000);
stamp=Date.now();
process.on('SIGINT',shutdown);process.on('SIGTERM',shutdown);
