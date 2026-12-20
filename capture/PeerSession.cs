using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using SIPSorcery.Net;

sealed class PeerSession : IDisposable {
 public readonly string Room="ts-"+Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
 public string Invite=>"https://ramongulartevargas.github.io/tiger-stream/#"+Room;
 public readonly UdpClient Video=new(new IPEndPoint(IPAddress.Loopback,0)), Audio=new(new IPEndPoint(IPAddress.Loopback,0));
 public int VideoPort=>((IPEndPoint)Video.Client.LocalEndPoint!).Port;
 public int AudioPort=>((IPEndPoint)Audio.Client.LocalEndPoint!).Port;
 readonly CancellationTokenSource quit=new();
 readonly ClientWebSocket ws=new();
 readonly SemaphoreSlim sendLock=new(1);
 readonly ConcurrentDictionary<string,Viewer> viewers=new();
 readonly System.Diagnostics.Stopwatch clock=System.Diagnostics.Stopwatch.StartNew();
 public bool WithAudio{get;set;}
 public long Bytes;
 public int Count=>viewers.Values.Count(v=>v.Pc.connectionState==RTCPeerConnectionState.connected);
 public event Action<string>? Status;
 record Viewer(RTCPeerConnection Pc,int VideoPt,int AudioPt);
 public async Task Start(){
  var token=Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
  await ws.ConnectAsync(new Uri($"wss://0.peerjs.com/peerjs?key=peerjs&id={Room}&token={token}&version=1.5.5"),quit.Token).WaitAsync(TimeSpan.FromSeconds(12));
  using var d=JsonDocument.Parse(await Receive().WaitAsync(TimeSpan.FromSeconds(12)));
  if(d.RootElement.GetProperty("type").GetString()!="OPEN")throw new Exception("Sinalização recusou a sessão.");
  _=Task.Run(ReadLoop);_=Task.Run(Heartbeat);_=Task.Run(()=>Forward(Video,false));_=Task.Run(()=>Forward(Audio,true));
 }
 async Task<byte[]> Receive(){
  using var m=new MemoryStream();byte[] buf=new byte[8192];
  while(true){var r=await ws.ReceiveAsync(new ArraySegment<byte>(buf),quit.Token);if(r.MessageType==WebSocketMessageType.Close)throw new IOException("Sinalização fechada.");m.Write(buf,0,r.Count);if(m.Length>262144)throw new IOException("Mensagem muito grande.");if(r.EndOfMessage)return m.ToArray();}
 }
 async Task Send(object o){
  var b=JsonSerializer.SerializeToUtf8Bytes(o);await sendLock.WaitAsync(quit.Token);
  try{if(ws.State==WebSocketState.Open)await ws.SendAsync(new ArraySegment<byte>(b),WebSocketMessageType.Text,true,quit.Token);}finally{sendLock.Release();}
 }
 async Task Heartbeat(){try{while(!quit.IsCancellationRequested){await Task.Delay(5000,quit.Token);await Send(new{type="HEARTBEAT"});}}catch{}}
 async Task ReadLoop(){
  try{while(!quit.IsCancellationRequested){
   using var doc=JsonDocument.Parse(await Receive());var m=doc.RootElement;var type=m.GetProperty("type").GetString();
   if(!m.TryGetProperty("src",out var srcEl))continue;var src=srcEl.GetString()??"";
   if(!Regex.IsMatch(src,"^ts-[a-f0-9]{32}$"))continue;
   if(type=="LEAVE"){Remove(src);continue;}
   if(type!="OFFER"||!m.TryGetProperty("payload",out var p)||viewers.Count>=8)continue;
   var cid=p.GetProperty("connectionId").GetString()??"";
   if(!Regex.IsMatch(cid,"^[a-f0-9]{32}$"))continue;
   var sdp=p.GetProperty("sdp").GetProperty("sdp").GetString()??"";
   _=Task.Run(async()=>{try{await Answer(src,cid,sdp);}catch(Exception e){Remove(src);Status?.Invoke("Falha ao conectar espectador: "+e.Message);}});
  }}catch(Exception e){if(!quit.IsCancellationRequested)Status?.Invoke("Sinalização interrompida; novas conexões indisponíveis. "+e.Message);}
 }
 static int Payload(string sdp,string codec){
  var m=Regex.Match(sdp,@"(?im)^a=rtpmap:(\d+) "+codec+"/");
  return m.Success?int.Parse(m.Groups[1].Value):-1;
 }
 async Task Answer(string id,string cid,string sdp){
  Remove(id);
  var pc=new RTCPeerConnection(new RTCConfiguration{iceServers=new List<RTCIceServer>{new(){urls="stun:stun.l.google.com:19302"}}});
  var vpt=Payload(sdp,"H264");var apt=Payload(sdp,"opus");
  // Select packetization-mode=1 H264, which matches FFmpeg RTP.
  foreach(Match m in Regex.Matches(sdp,@"(?im)^a=fmtp:(\d+) [^\r\n]*packetization-mode=1[^\r\n]*")){
   var pt=int.Parse(m.Groups[1].Value);
   if(Regex.IsMatch(sdp,@"(?im)^a=rtpmap:"+pt+@" H264/")){vpt=pt;break;}
  }
  if(vpt<0){pc.close();throw new Exception("Navegador sem H264.");}
  pc.addTrack(new MediaStreamTrack(SDPMediaTypesEnum.video,false,new List<SDPAudioVideoMediaFormat>{new(SDPMediaTypesEnum.video,vpt,"H264/90000","packetization-mode=1;level-asymmetry-allowed=1;profile-level-id=42e01f")},MediaStreamStatusEnum.SendOnly));
  if(WithAudio&&apt>=0)pc.addTrack(new MediaStreamTrack(SDPMediaTypesEnum.audio,false,new List<SDPAudioVideoMediaFormat>{new(SDPMediaTypesEnum.audio,apt,"opus/48000/2","stereo=1;sprop-stereo=1")},MediaStreamStatusEnum.SendOnly));
  var viewer=new Viewer(pc,vpt,WithAudio?apt:-1);
  if(!viewers.TryAdd(id,viewer)){pc.close();return;}
  pc.onconnectionstatechange+=state=>{if(state==RTCPeerConnectionState.failed||state==RTCPeerConnectionState.closed)Remove(id);};
  if(pc.setRemoteDescription(new RTCSessionDescriptionInit{type=RTCSdpType.offer,sdp=sdp})!=SetDescriptionResultEnum.OK)throw new Exception("SDP recusado.");
  var answer=pc.createAnswer(null);await pc.setLocalDescription(answer);
  for(int i=0;i<60&&pc.iceGatheringState!=RTCIceGatheringState.complete;i++)await Task.Delay(100,quit.Token);
  // Send full SDP and candidates from the local description.
  await Send(new{type="ANSWER",dst=id,payload=new{type="media",connectionId=cid,sdp=new{type="answer",sdp=pc.localDescription.sdp.ToString()}}});
  _=Task.Run(async()=>{try{await Task.Delay(25000,quit.Token);if(pc.connectionState!=RTCPeerConnectionState.connected)Remove(id);}catch{}});
 }
 async Task Forward(UdpClient socket,bool audio){
  uint lastSsrc=0,origin=0,offset=0;bool initialized=false;
  try{while(!quit.IsCancellationRequested){
   var r=await socket.ReceiveAsync(quit.Token);var b=r.Buffer;
   if(b.Length<12||(b[0]>>6)!=2)continue;int h=12+4*(b[0]&15);
   if(h>b.Length)continue;
   if((b[0]&16)!=0){if(h+4>b.Length)continue;h+=4+4*((b[h+2]<<8)|b[h+3]);}
   int end=b.Length-((b[0]&32)!=0?b[^1]:0);if(end<=h)continue;
   uint stamp=System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(4,4)),ssrc=System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(8,4));
   if(!initialized||ssrc!=lastSsrc){initialized=true;lastSsrc=ssrc;origin=stamp;offset=unchecked((uint)(clock.Elapsed.TotalSeconds*(audio?48000:90000)));}
   uint timestamp=unchecked(offset+stamp-origin);var payload=b[h..end];int marker=b[1]>>7;
   foreach(var v in viewers.Values){if(v.Pc.connectionState!=RTCPeerConnectionState.connected)continue;int pt=audio?v.AudioPt:v.VideoPt;if(pt<0)continue;
    try{v.Pc.SendRtpRaw(audio?SDPMediaTypesEnum.audio:SDPMediaTypesEnum.video,payload,timestamp,marker,pt);Interlocked.Add(ref Bytes,payload.Length+12);}catch{}
   }
  }}catch(ObjectDisposedException){}catch(OperationCanceledException){}catch(Exception e){if(!quit.IsCancellationRequested)Status?.Invoke("Erro RTP: "+e.Message);}
 }
 void Remove(string id){if(viewers.TryRemove(id,out var v))try{v.Pc.close();}catch{}}
 public void Dispose(){quit.Cancel();ws.Abort();ws.Dispose();Video.Dispose();Audio.Dispose();foreach(var id in viewers.Keys)Remove(id);}
}
