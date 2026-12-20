using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;
using NAudio.Wave;
using NAudio.CoreAudioApi;
static class Program{
 [STAThread]static void Main(string[] args){
  ApplicationConfiguration.Initialize();
  try{
   string? launch=null,nonce=null;
   if(args.Length>0){
    var match=System.Text.RegularExpressions.Regex.Match(args[0],@"\Atigerstream://open/?(?:\?launch=(ts-[a-f0-9]{32})&nonce=([a-f0-9]{32}))?\z");
    if(args.Length!=1||!match.Success)throw new Exception("Link inválido.");
    if(match.Groups[1].Success){launch=match.Groups[1].Value;nonce=match.Groups[2].Value;}
   }
   using var mutex=new Mutex(true,@"Local\TigerStream.Capture",out bool first);
   if(!first){if(launch!=null)_=ConfirmLaunch(launch,nonce!).GetAwaiter().GetResult();MessageBox.Show("Tiger Stream já está aberto. Use a janela ou o ícone na bandeja.","Tiger Stream");return;}
   using var key=Registry.CurrentUser.CreateSubKey(@"Software\Classes\tigerstream");
   key.SetValue("","URL:Tiger Stream");key.SetValue("URL Protocol","");
   using var command=key.CreateSubKey(@"shell\open\command");
   command.SetValue("",$"\"{Environment.ProcessPath}\" \"%1\"");
   using var panel=new PanelForm();
   if(launch!=null)panel.Shown+=async(_,_)=>{await ConfirmLaunch(launch,nonce!);};
   Application.Run(panel);
  }catch(Exception e){MessageBox.Show(e.Message,"Tiger Stream");}
 }
 static async Task<bool> ConfirmLaunch(string id,string nonce){
  try{
   using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(8));
   var ct=timeout.Token;using var socket=new System.Net.WebSockets.ClientWebSocket();
   var peer="ts-"+Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
   var token=Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
   await socket.ConnectAsync(new Uri($"wss://0.peerjs.com/peerjs?key=peerjs&id={peer}&token={token}&version=1.5.5"),ct);
   using var stream=new MemoryStream();var buffer=new byte[4096];
   while(true){var received=await socket.ReceiveAsync(new ArraySegment<byte>(buffer),ct);if(received.MessageType==System.Net.WebSockets.WebSocketMessageType.Close)return false;stream.Write(buffer,0,received.Count);if(stream.Length>65536)return false;if(received.EndOfMessage)break;}
   using var document=System.Text.Json.JsonDocument.Parse(stream.ToArray());
   if(document.RootElement.GetProperty("type").GetString()!="OPEN")return false;
   var data=System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new{type="OFFER",dst=id,payload=new{type="data",connectionId=nonce,metadata=new{tigerLaunch=nonce}}});
   await socket.SendAsync(new ArraySegment<byte>(data),System.Net.WebSockets.WebSocketMessageType.Text,true,ct);
   await Task.Delay(750,ct);return true;
  }catch{return false;}
 }

}
record Source(IntPtr Handle,int Pid,string Title,string Name){public override string ToString()=>Title+" ["+Name+"]";}
sealed class PanelForm:Form{
 delegate bool EnumProc(IntPtr h,IntPtr l);
 [DllImport("user32.dll")]static extern bool EnumWindows(EnumProc cb,IntPtr l);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")]static extern bool IsWindow(IntPtr h);
 [DllImport("user32.dll")]static extern int GetWindowText(IntPtr h,StringBuilder b,int n);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint p);
 readonly ComboBox sources=new(),resolution=new(),fps=new(),soundRate=new(),codec=new();
 readonly CheckBox audio=new(){Text="Som apenas do aplicativo escolhido",AutoSize=true};
 readonly Button start=new(){Text="Iniciar transmissão"},stop=new(){Text="Encerrar",Enabled=false},apply=new(){Text="Aplicar qualidade",Enabled=false},copy=new(){Text="Copiar convite",Enabled=false},watch=new(){Text="Assistir",Enabled=false},refresh=new(){Text="Atualizar janelas"},chrome=new(){Text="Chrome separado"};
 readonly Label stats=new(){AutoSize=true},status=new(){AutoSize=false,Height=65,Width=570};
 readonly NotifyIcon tray=new(){Icon=SystemIcons.Application,Text="Tiger Stream"};
 readonly System.Windows.Forms.Timer timer=new(){Interval=1000};
 PeerSession? session; Process? video,audioEncoder; WasapiRecorder? recorder;CancellationTokenSource? audioQuit;
 Source? source;int isolatedPid;bool closing,busy;long previous;long previousTick;
 string ffmpeg=Path.Combine(AppContext.BaseDirectory,"ffmpeg.exe");
 bool preparing;
 readonly string logFile=Path.Combine(Path.GetTempPath(),"TigerStream-encoder.log");
 public PanelForm(){
  var cached=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TigerStream","encoder-8.1.2","ffmpeg.exe");if(File.Exists(cached))ffmpeg=cached;
  Text="Tiger Stream";Size=new Size(650,585);MinimumSize=new Size(640,560);StartPosition=FormStartPosition.CenterScreen;BackColor=Color.FromArgb(17,22,19);ForeColor=Color.Gainsboro;Font=new Font("Segoe UI",10);
  var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(20),AutoScroll=true};Controls.Add(panel);
  void Label(string t)=>panel.Controls.Add(new Label{Text=t,AutoSize=true});
  void Row(params Button[] bs){var row=new FlowLayoutPanel{AutoSize=true};foreach(var b in bs){b.AutoSize=true;b.FlatStyle=FlatStyle.Flat;b.BackColor=Color.FromArgb(35,56,39);b.ForeColor=Color.White;row.Controls.Add(b);}panel.Controls.Add(row);}
  foreach(var cb in new[]{sources,resolution,fps,soundRate,codec}){cb.DropDownStyle=ComboBoxStyle.DropDownList;cb.Width=565;}
  Label("Janela ou jogo");panel.Controls.Add(sources);Row(refresh,chrome);
  Label("Resolução");resolution.Items.AddRange(new object[]{240,360,480,720,1080});resolution.SelectedItem=720;panel.Controls.Add(resolution);
  Label("FPS");fps.Items.AddRange(new object[]{24,30,60});fps.SelectedItem=60;panel.Controls.Add(fps);
  Label("Qualidade do áudio (kbps)");soundRate.Items.AddRange(new object[]{64,96,128,192,256});soundRate.SelectedItem=192;panel.Controls.Add(soundRate);panel.Controls.Add(audio);
  Label("Codificador");codec.Items.AddRange(new object[]{"CPU (compatibilidade)","NVIDIA NVENC","Intel Quick Sync","AMD AMF"});codec.SelectedIndex=0;panel.Controls.Add(codec);
  panel.Controls.Add(stats);panel.Controls.Add(status);Row(start,apply,stop);Row(copy,watch);
  start.Click+=async(_,_)=>await Begin();stop.Click+=(_,_)=>Close();apply.Click+=async(_,_)=>await Apply();copy.Click+=(_,_)=>{if(session!=null)Clipboard.SetText(session.Invite);};watch.Click+=(_,_)=>{if(session!=null)Process.Start(new ProcessStartInfo(session.Invite){UseShellExecute=true});};
  refresh.Click+=(_,_)=>Populate();chrome.Click+=(_,_)=>OpenChrome();sources.SelectedIndexChanged+=(_,_)=>AudioPolicy();
  tray.ContextMenuStrip=new ContextMenuStrip();tray.ContextMenuStrip.Items.Add("Abrir controle",null,(_,_)=>Restore());tray.ContextMenuStrip.Items.Add("Encerrar transmissão",null,(_,_)=>Close());tray.DoubleClick+=(_,_)=>Restore();
  Resize+=(_,_)=>{if(session!=null&&WindowState==FormWindowState.Minimized)Hide();};
  timer.Tick+=(_,_)=>{if(session==null)return;var b=Interlocked.Read(ref session.Bytes);var now=Environment.TickCount64;double mbps=previousTick==0?0:(b-previous)*8d/Math.Max(1,now-previousTick)/1000;previous=b;previousTick=now;stats.Text=$"{session.Count} espectador(es) | {mbps:F2} Mbps | {mbps/8:F2} MB/s | {b/1000000d:F1} MB enviados (RTP)";if(source!=null&&(!IsWindow(source.Handle)||GetPid(source.Handle)!=source.Pid)){Close();return;}if(!busy&&video?.HasExited==true){status.Text="Codificador de vídeo encerrou. Consulte "+logFile;Stop();}};
  FormClosing+=(_,_)=>{closing=true;Stop();tray.Dispose();};Populate();status.Text="Escolha uma janela. O envio só começa após confirmação.";
 }
 static int GetPid(IntPtr h){GetWindowThreadProcessId(h,out uint p);return (int)p;}
 void Restore(){Show();WindowState=FormWindowState.Normal;Activate();}
 void Populate(){sources.Items.Clear();EnumWindows((h,l)=>{if(!IsWindowVisible(h))return true;var t=new StringBuilder(512);if(GetWindowText(h,t,t.Capacity)==0)return true;int id=GetPid(h);if(id==Environment.ProcessId)return true;try{using var p=Process.GetProcessById(id);sources.Items.Add(new Source(h,id,t.ToString(),p.ProcessName));}catch{}return true;},IntPtr.Zero);if(sources.Items.Count>0)sources.SelectedIndex=0;}
 void AudioPolicy(){if(sources.SelectedItem is not Source s)return;bool browser=new[]{"chrome","msedge","opera","firefox","brave","vivaldi","chromium","arc","zen"}.Contains(s.Name,StringComparer.OrdinalIgnoreCase);
 audio.Enabled=Environment.OSVersion.Version.Build>=20348&&(!browser||s.Pid==isolatedPid)&&!s.Name.StartsWith("discord",StringComparison.OrdinalIgnoreCase);
 audio.Checked=audio.Enabled;
 status.Text=audio.Enabled?"Áudio restrito ao processo e seus filhos.":"Áudio desativado: use Chrome separado com uma única aba ou Windows compatível.";
 }
 void OpenChrome(){try{var path=new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)}.Select(x=>Path.Combine(x,@"Google\Chrome\Application\chrome.exe")).FirstOrDefault(File.Exists)??throw new Exception("Chrome não encontrado.");
 var p=new ProcessStartInfo(path){UseShellExecute=false};p.ArgumentList.Add("--user-data-dir="+Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TigerStream","ChromeSeparado"));p.ArgumentList.Add("--new-window");p.ArgumentList.Add("--no-first-run");p.ArgumentList.Add("https://youtube.com");using var proc=Process.Start(p);isolatedPid=proc?.Id??0;status.Text="Mantenha apenas uma aba no Chrome separado. Atualize a lista.";}catch(Exception e){status.Text=e.Message;}}
 Process Encoder(params string[] args){
  var p=new ProcessStartInfo(ffmpeg){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardInput=true};
  foreach(var a in args)p.ArgumentList.Add(a);var proc=new Process{StartInfo=p};proc.ErrorDataReceived+=(_,e)=>{if(e.Data!=null)try{File.AppendAllText(logFile,e.Data+Environment.NewLine);}catch{}};if(!proc.Start())throw new Exception("Falha no codificador.");proc.BeginErrorReadLine();return proc;
 }
 void StartVideo(){
  int h=(int)resolution.SelectedItem!,f=(int)fps.SelectedItem!,w=h*16/9/2*2;
  int rate=(h switch{1080=>7500,720=>4200,480=>2100,360=>1050,_=>525})*f/60;
  string enc=new[]{"libx264","h264_nvenc","h264_qsv","h264_amf"}[codec.SelectedIndex];
  var args=new List<string>{"-hide_banner","-loglevel","warning","-filter_complex",$"gfxcapture=hwnd={source!.Handle.ToInt64()}:width={w}:height={h}:resize_mode=scale_aspect:max_framerate={f},hwdownload,format=bgra,fps={f},format=yuv420p[v]","-map","[v]","-an","-c:v",enc,"-profile:v","baseline","-bf","0","-g",Math.Max(12,f/2).ToString(),"-b:v",rate+"k","-maxrate",rate+"k","-bufsize",Math.Max(100,rate/3)+"k"};
  if(enc=="libx264")args.AddRange(new[]{"-preset","ultrafast","-tune","zerolatency","-x264-params","repeat-headers=1:scenecut=0"});
  if(enc=="h264_nvenc")args.AddRange(new[]{"-preset","p2","-tune","ull","-zerolatency","1"});
  if(enc=="h264_qsv")args.AddRange(new[]{"-preset","veryfast","-async_depth","1"});
  if(enc=="h264_amf")args.AddRange(new[]{"-usage","ultralowlatency"});
  args.AddRange(new[]{"-f","rtp","-payload_type","96","-flush_packets","1",$"rtp://127.0.0.1:{session!.VideoPort}?pkt_size=1100"});video=Encoder(args.ToArray());
 }
 async Task StartAudio(){
  var fmt=new WaveFormat(48000,16,2);
  recorder=await new WasapiRecorderBuilder().WithProcessLoopback((uint)source!.Pid,ProcessLoopbackMode.IncludeTargetProcessTree).WithFormat(fmt).WithBufferLength(40).BuildAsync().WaitAsync(TimeSpan.FromSeconds(8));
  if(recorder.WaveFormat.SampleRate!=48000||recorder.WaveFormat.BitsPerSample!=16||recorder.WaveFormat.Channels!=2)throw new Exception("Áudio isolado: formato incompatível.");
  var buf=new BufferedWaveProvider(fmt,TimeSpan.FromMilliseconds(100)){DiscardOnBufferOverflow=true,ReadFully=true};
  recorder.DataAvailable+=(data,_)=>{if(!data.IsEmpty)buf.AddSamples(data);};
  var a=Encoder("-hide_banner","-loglevel","warning","-f","s16le","-ar","48000","-ac","2","-i","pipe:0","-vn","-c:a","libopus","-application","lowdelay","-frame_duration","20","-b:a",soundRate.SelectedItem+"k","-f","rtp","-payload_type","111","-flush_packets","1",$"rtp://127.0.0.1:{session!.AudioPort}?pkt_size=1100");audioEncoder=a;
  audioQuit=new CancellationTokenSource();var ct=audioQuit.Token;recorder.StartRecording();
  _=Task.Run(async()=>{try{byte[] b=new byte[3840];using var t=new PeriodicTimer(TimeSpan.FromMilliseconds(20));while(await t.WaitForNextTickAsync(ct)){buf.Read(b.AsSpan());await a.StandardInput.BaseStream.WriteAsync(b,ct);}}catch{}});
 }
 async Task PrepareEncoder(){
  if(MessageBox.Show("Na primeira utilização, Tiger Stream precisa baixar o motor de vídeo FFmpeg de sua distribuição oficial. Nenhum instalador ou CMD será aberto. Continuar?","Preparação única",MessageBoxButtons.YesNo)!=DialogResult.Yes)throw new OperationCanceledException("Download cancelado.");
  var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TigerStream","encoder-8.1.2");
  Directory.CreateDirectory(path);var target=Path.Combine(path,"ffmpeg.exe");ffmpeg=target;
  if(File.Exists(target))return;
  var temp=Path.Combine(path,Guid.NewGuid()+".zip");
  try{
   using var client=new HttpClient{Timeout=TimeSpan.FromMinutes(15)};
   using var response=await client.GetAsync("https://github.com/GyanD/codexffmpeg/releases/download/8.1.2/ffmpeg-8.1.2-full_build.zip",HttpCompletionOption.ResponseHeadersRead);
   response.EnsureSuccessStatusCode();long size=response.Content.Headers.ContentLength??0,done=0;var block=new byte[131072];
   using(var input=await response.Content.ReadAsStreamAsync())using(var output=File.Create(temp)){
    int n;while((n=await input.ReadAsync(block))>0){await output.WriteAsync(block.AsMemory(0,n));done+=n;status.Text=$"Preparando motor de vídeo: {done/1000000d:F0} MB"+(size>0?$" / {size/1000000d:F0} MB":"");}
   }
   status.Text="Verificando integridade...";
   using(var file=File.OpenRead(temp)){var hash=Convert.ToHexString(await System.Security.Cryptography.SHA256.HashDataAsync(file));if(hash!="B8CDEFAB5F50590A076C27C2B56B0294A0E6154FADED28BA1BA05EBC4F801F57")throw new IOException("Checksum incorreto; arquivo rejeitado.");}
   await Task.Run(()=>{using var zip=System.IO.Compression.ZipFile.OpenRead(temp);var entry=zip.Entries.Single(e=>e.FullName.EndsWith("/bin/ffmpeg.exe",StringComparison.OrdinalIgnoreCase));using var input=entry.Open();using(var output=File.Create(target+".tmp"))input.CopyTo(output);File.Move(target+".tmp",target,true);});
   status.Text="Motor de vídeo preparado.";
  }finally{if(File.Exists(temp))File.Delete(temp);if(File.Exists(target+".tmp"))File.Delete(target+".tmp");}
 }
 async Task Begin(){
  if(busy||session!=null||sources.SelectedItem is not Source s)return;
  if(!File.Exists(ffmpeg)){if(preparing)return;preparing=true;start.Enabled=false;try{await PrepareEncoder();}catch(Exception ex){status.Text="Falha ao preparar vídeo: "+ex.Message;return;}finally{preparing=false;start.Enabled=true;}}
  if(!IsWindow(s.Handle)||GetPid(s.Handle)!=s.Pid)return;
  bool useAudio=audio.Enabled&&audio.Checked;
  if(MessageBox.Show($"Compartilhar a janela {s.Title}?\nÁudio do processo: {useAudio}\nQualquer pessoa com o convite pode assistir.","Confirmar",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
  busy=true;start.Enabled=false;source=s;
  try{File.WriteAllText(logFile,"");session=new PeerSession{WithAudio=useAudio};session.Status+=m=>{if(!closing&&!IsDisposed)BeginInvoke((Action)(()=>status.Text=m));};await session.Start();if(useAudio)await StartAudio();StartVideo();
   previous=previousTick=0;timer.Start();stop.Enabled=apply.Enabled=copy.Enabled=watch.Enabled=true;sources.Enabled=refresh.Enabled=chrome.Enabled=audio.Enabled=false;tray.Visible=true;status.Text="Ao vivo. Copie o convite e envie aos amigos. Minimize para a bandeja.";
  }catch(Exception e){Stop();status.Text=e.Message;}finally{busy=false;}
 }
 async Task Apply(){
  if(busy||session==null)return;busy=true;apply.Enabled=false;
  try{Kill(ref video);if(session.WithAudio){StopAudio();await StartAudio();}StartVideo();status.Text="Qualidade alterada; conexões mantidas. Pode haver breve interrupção.";}
  catch(Exception e){Stop();status.Text=e.Message;}finally{busy=false;apply.Enabled=session!=null;}
 }
 static void Kill(ref Process? p){var old=p;p=null;if(old==null)return;try{if(!old.HasExited){old.Kill(true);old.WaitForExit(1500);}}catch{}old.Dispose();}
 void StopAudio(){audioQuit?.Cancel();try{recorder?.StopRecording();recorder?.Dispose();}catch{}recorder=null;Kill(ref audioEncoder);}
 void Stop(){timer.Stop();Kill(ref video);StopAudio();session?.Dispose();session=null;tray.Visible=false;stop.Enabled=apply.Enabled=copy.Enabled=watch.Enabled=false;start.Enabled=sources.Enabled=refresh.Enabled=chrome.Enabled=true;AudioPolicy();}
}
