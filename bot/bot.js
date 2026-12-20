import {Client,GatewayIntentBits,REST,Routes,ActionRowBuilder,ButtonBuilder,ButtonStyle,EmbedBuilder,MessageFlags,PermissionFlagsBits} from "discord.js";
import {randomBytes} from "node:crypto";
import {writeFileSync} from "node:fs";
const token=process.env.DISCORD_TOKEN,guild=process.env.DISCORD_GUILD_ID;
const site="https://kozmic13.github.io/tiger-stream/";
if(!token||!/^\d{17,20}$/.test(guild||""))throw Error("Execute CONFIGURAR.bat e informe o token e ID do servidor.");
const client=new Client({intents:[GatewayIntentBits.Guilds]});
const random=()=>randomBytes(16).toString("hex");
const peer="ts-"+random(), secret=random(), sessions=new Map();
let socket,ready=false,beat,reconnect,queue=Promise.resolve();
const serial=fn=>{queue=queue.then(fn).catch(e=>console.error("Anúncio:",e.message));};
const roomValid=s=>typeof s==="string"&&/^ts-[a-f0-9]{32}$/.test(s);
const noMentions={parse:[]};
if(process.env.TIGER_STREAM_STATUS){const report=()=>{try{writeFileSync(process.env.TIGER_STREAM_STATUS,JSON.stringify({state:client.isReady()&&ready?"online":"connecting",updated:Date.now()}));}catch{}};setInterval(report,3000).unref();report();}
function card(s,live){
 const embed=new EmbedBuilder().setColor(live?0x65c936:0x59635b).setTitle(live?"🔴 Transmissão ao vivo":"Transmissão encerrada").setDescription("<@"+s.user+">"+(live?" está transmitindo no Tiger Stream.":" encerrou a transmissão.")).setFooter({text:"Tiger Stream · WebRTC P2P"}).setTimestamp(s.started||Date.now());
 const components=live?[new ActionRowBuilder().addComponents(new ButtonBuilder().setStyle(ButtonStyle.Link).setLabel("Assistir transmissão").setURL(site+"#"+s.room))]:[];
 return {embeds:[embed],components,allowedMentions:noMentions};
}
async function finish(key,s){
 sessions.delete(key);
 if(s.message)await s.message.edit(card(s,false)).catch(e=>console.error("Não consegui encerrar anúncio:",e.message));
}
async function event(m){
 if(m.type!=="OFFER"||m.payload?.type!=="data"||!roomValid(m.src))return;
 const data=m.payload.metadata;if(!data||data.tigerEvent!==true||typeof data.key!=="string")return;
 const s=sessions.get(data.key);if(!s||m.payload.connectionId!==data.key)return;
 if(s.room&&s.room!==m.src)return;
 if(data.state==="end"){if(s.room===m.src)await finish(data.key,s);return;}
 if(data.state!=="live")return;
 if(!s.room&&Date.now()>s.expires){sessions.delete(data.key);return;}
 s.room=m.src;s.last=Date.now();s.started||=Date.now();
 if(!s.message){
  const ch=await client.channels.fetch(s.channel);
  if(!ch?.isTextBased()||!ch.isSendable()){sessions.delete(data.key);return;}
  s.message=await ch.send(card(s,true));
 }
}
function connect(){
 clearTimeout(reconnect);ready=false;
 const current=new WebSocket("wss://0.peerjs.com/peerjs?key=peerjs&id="+peer+"&token="+secret+"&version=1.5.5");socket=current;
 current.addEventListener("message",e=>{try{const m=JSON.parse(e.data);if(m.type==="OPEN"){ready=true;return;}if(m.type==="ERROR"||m.type==="ID-TAKEN"){current.close();return;}serial(()=>event(m));}catch{}});
 current.addEventListener("error",()=>{});
 current.addEventListener("close",()=>{if(socket!==current)return;ready=false;clearInterval(beat);reconnect=setTimeout(connect,5000);});
 clearInterval(beat);beat=setInterval(()=>{if(current.readyState===WebSocket.OPEN)current.send(JSON.stringify({type:"HEARTBEAT"}));},5000);
}
setInterval(()=>serial(async()=>{for(const [key,s] of sessions){if(s.room?Date.now()-s.last>45000:Date.now()>s.expires)await finish(key,s);}}),5000);
client.once("clientReady",async c=>{try{
 await new REST({version:"10"}).setToken(token).put(Routes.applicationGuildCommands(c.user.id,guild),{body:[{name:"stream",description:"Iniciar uma transmissão e anunciar neste canal"},{name:"streamhelp",description:"Como usar o Tiger Stream"}]});
 connect();console.log("Tiger Stream online. Comandos registrados.");
}catch(e){console.error("Falha ao registrar comandos:",e.message);process.exit(1);}});
client.on("interactionCreate",async i=>{
 if(!i.isChatInputCommand()||!["stream","streamhelp"].includes(i.commandName))return;
 try{
 let url=site,desc="Abra o aplicativo, selecione a janela e inicie. Copie o convite e envie aos amigos.";
 if(i.commandName==="stream"){
  if(!ready){await i.reply({content:"Sinalização do bot indisponível. Abra "+site+" e compartilhe o convite manualmente.",flags:MessageFlags.Ephemeral,allowedMentions:noMentions});return;}
  if(!i.channel?.isSendable()||!i.appPermissions?.has([PermissionFlagsBits.ViewChannel,PermissionFlagsBits.SendMessages,PermissionFlagsBits.EmbedLinks])){await i.reply({content:"Não tenho permissão para publicar o anúncio neste canal. Use outro canal ou compartilhe o convite manualmente.",flags:MessageFlags.Ephemeral});return;}
  if(sessions.size>=200){await i.reply({content:"Muitas sessões abertas. Tente mais tarde.",flags:MessageFlags.Ephemeral});return;}
  const active=[...sessions.values()].find(s=>s.user===i.user.id&&s.room);
  if(active){await i.reply({content:"Já existe uma transmissão ativa vinculada a você. Encerre-a antes de iniciar outra.",flags:MessageFlags.Ephemeral});return;}
  for(const [key,s] of sessions)if(s.user===i.user.id&&!s.room)sessions.delete(key);
  const key=random();sessions.set(key,{user:i.user.id,channel:i.channelId,expires:Date.now()+15*60*1000});
  url=site+"#discord="+peer+"."+key;
  desc="Abra o Tiger Stream e inicie a transmissão. O anúncio será publicado automaticamente neste canal quando o vídeo começar. Este link de início é pessoal e vale por 15 minutos. Não compartilhe.";
 }
 const embed=new EmbedBuilder().setColor(0x65c936).setTitle("Tiger Stream").setDescription(desc).setFooter({text:"720p padrão · Até 1080p · P2P experimental"});
 const row=new ActionRowBuilder().addComponents(new ButtonBuilder().setStyle(ButtonStyle.Link).setLabel("Abrir Tiger Stream").setURL(url));
 await i.reply({embeds:[embed],components:[row],flags:MessageFlags.Ephemeral,allowedMentions:noMentions});
 }catch(e){console.error("Comando:",e.message);if(!i.replied)await i.reply({content:"Não foi possível abrir o Tiger Stream.",flags:MessageFlags.Ephemeral}).catch(()=>{});}
});
client.login(token).catch(e=>{console.error("Não foi possível entrar no Discord:",e.message);process.exit(1);});
