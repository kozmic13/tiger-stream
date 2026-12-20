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
   string? launch=null,nonce=null,botPeer=null,botKey=null;
   if(args.Length>0){
    var match=System.Text.RegularExpressions.Regex.Match(args[0],@"\Atigerstream://open/?(?:\?(?:launch=(ts-[a-f0-9]{32})&nonce=([a-f0-9]{32})(?:&bot=(ts-[a-f0-9]{32})&key=([a-f0-9]{32}))?|bot=(ts-[a-f0-9]{32})&key=([a-f0-9]{32})))?\z");
    if(args.Length!=1||!match.Success)throw new Exception("Link inválido.");
    if(match.Groups[1].Success){launch=match.Groups[1].Value;nonce=match.Groups[2].Value;}
    if(match.Groups[3].Success){botPeer=match.Groups[3].Value;botKey=match.Groups[4].Value;}
    if(match.Groups[5].Success){botPeer=match.Groups[5].Value;botKey=match.Groups[6].Value;}
   }
   using var mutex=new Mutex(true,@"Local\TigerStream.Capture",out bool first);
   if(!first){if(launch!=null)_=ConfirmLaunch(launch,nonce!).GetAwaiter().GetResult();MessageBox.Show("Tiger Stream já está aberto. Use a janela ou o ícone na bandeja.","Tiger Stream");return;}
   using var key=Registry.CurrentUser.CreateSubKey(@"Software\Classes\tigerstream");
   key.SetValue("","URL:Tiger Stream");key.SetValue("URL Protocol","");
   using var command=key.CreateSubKey(@"shell\open\command");
   command.SetValue("",$"\"{Environment.ProcessPath}\" \"%1\"");
   using var panel=new PanelForm(botPeer,botKey);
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
static class Theme{
 public static readonly Color Background=Color.FromArgb(19,23,21), Surface=Color.FromArgb(28,34,31), Field=Color.FromArgb(37,44,40), Border=Color.FromArgb(61,73,65), Text=Color.FromArgb(238,244,239), Muted=Color.FromArgb(161,176,165), Green=Color.FromArgb(125,219,81), DarkGreen=Color.FromArgb(28,45,25);
 [DllImport("uxtheme.dll",CharSet=CharSet.Unicode)]static extern int SetWindowTheme(IntPtr hwnd,string app,string? id);
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
 public static void DarkWindow(IntPtr handle){try{int yes=1;if(DwmSetWindowAttribute(handle,20,ref yes,4)!=0)DwmSetWindowAttribute(handle,19,ref yes,4);}catch{}}
 public static void DarkControl(IntPtr handle){try{SetWindowTheme(handle,"DarkMode_Explorer",null);}catch{}}
 public static Label Caption(string text)=>new(){Text=text,AutoSize=true,ForeColor=Muted,Font=new Font("Segoe UI",9),Margin=new Padding(0,0,0,6)};
 public static void Button(Button b,bool primary=false,bool danger=false){
  b.FlatStyle=FlatStyle.Flat;b.AutoSize=true;b.MinimumSize=new Size(0,35);b.Padding=new Padding(9,2,9,2);b.Margin=new Padding(0,0,8,0);
  b.UseVisualStyleBackColor=false;b.Cursor=Cursors.Hand;
  void Paint(){b.BackColor=!b.Enabled?Surface:primary?Green:danger?Color.FromArgb(68,40,39):Field;b.ForeColor=!b.Enabled?Color.FromArgb(119,135,123):primary?Color.FromArgb(17,30,15):danger?Color.FromArgb(255,190,186):Text;b.FlatAppearance.BorderSize=1;b.FlatAppearance.BorderColor=b.Enabled?(primary?Green:Border):Border;b.FlatAppearance.MouseOverBackColor=primary?Color.FromArgb(151,235,112):Color.FromArgb(49,61,53);b.FlatAppearance.MouseDownBackColor=primary?Color.FromArgb(98,180,60):Surface;}
  b.EnabledChanged+=(_,_)=>Paint();Paint();
 }
}
sealed class DarkCombo:ComboBox{
 public DarkCombo(){
  DropDownStyle=ComboBoxStyle.DropDownList;DrawMode=DrawMode.OwnerDrawFixed;FlatStyle=FlatStyle.Flat;BackColor=Theme.Field;ForeColor=Theme.Text;
  Font=new Font("Segoe UI",10);ItemHeight=27;IntegralHeight=false;MaxDropDownItems=9;Margin=new Padding(0,0,0,0);Dock=DockStyle.Top;
  HandleCreated+=(_,_)=>Theme.DarkControl(Handle);
 }
 protected override void OnDrawItem(DrawItemEventArgs e){
  var bg=!Enabled?Theme.Surface:(e.State&DrawItemState.Selected)!=0&&(e.State&DrawItemState.ComboBoxEdit)==0?Theme.DarkGreen:Theme.Field;
  using(var brush=new SolidBrush(bg))e.Graphics.FillRectangle(brush,e.Bounds);
  if(e.Index>=0&&e.Index<Items.Count){
   var r=e.Bounds;r.X+=9;r.Width=Math.Max(1,r.Width-15);
   TextRenderer.DrawText(e.Graphics,GetItemText(Items[e.Index]),Font,r,Enabled?Theme.Text:Theme.Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
  }
  if((e.State&DrawItemState.Focus)!=0&&(e.State&DrawItemState.ComboBoxEdit)==0)e.DrawFocusRectangle();
 }
}
sealed class PanelForm:Form{
 delegate bool EnumProc(IntPtr h,IntPtr l);
 [DllImport("user32.dll")]static extern bool EnumWindows(EnumProc cb,IntPtr l);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")]static extern bool IsWindow(IntPtr h);
 [DllImport("user32.dll")]static extern int GetWindowText(IntPtr h,StringBuilder b,int n);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint p);
 readonly ComboBox sources=new DarkCombo(),resolution=new DarkCombo(),fps=new DarkCombo(),soundRate=new DarkCombo(),codec=new DarkCombo();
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
 readonly string? botPeer,botKey;
 public PanelForm(string? announcementPeer=null,string? announcementKey=null){
  botPeer=announcementPeer;botKey=announcementKey;
  var cached=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TigerStream","encoder-8.1.2","ffmpeg.exe");if(File.Exists(cached))ffmpeg=cached;
  Text="Tiger Stream";ClientSize=new Size(640,654);MinimumSize=new Size(625,625);StartPosition=FormStartPosition.CenterScreen;BackColor=Theme.Background;ForeColor=Theme.Text;Font=new Font("Segoe UI",10);AutoScaleMode=AutoScaleMode.Dpi;MaximizeBox=false;
  HandleCreated+=(_,_)=>Theme.DarkWindow(Handle);if(IsHandleCreated)Theme.DarkWindow(Handle);
  var host=new Panel{Dock=DockStyle.Fill,AutoScroll=true,Padding=new Padding(22,18,22,18),BackColor=Theme.Background};Controls.Add(host);
  var root=new TableLayoutPanel{Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=1,RowCount=0,Margin=Padding.Empty,BackColor=Theme.Background};root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));host.Controls.Add(root);
  void Add(Control c,int bottom=12){int row=root.RowCount++;root.RowStyles.Add(new RowStyle(SizeType.AutoSize));c.Margin=new Padding(0,0,0,bottom);c.Dock=DockStyle.Top;root.Controls.Add(c,0,row);}
  FlowLayoutPanel Buttons(params Button[] bs){var p=new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=true,Margin=Padding.Empty,Padding=Padding.Empty,Dock=DockStyle.Top,BackColor=Color.Transparent};foreach(var b in bs)p.Controls.Add(b);return p;}
  TableLayoutPanel Card(string name){var p=new TableLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=1,RowCount=0,Padding=new Padding(15,11,15,12),BackColor=Theme.Surface,Dock=DockStyle.Top};p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));var label=new Label{Text=name,AutoSize=true,ForeColor=Theme.Green,Font=new Font("Segoe UI Semibold",10),Margin=new Padding(0,0,0,8)};p.Controls.Add(label,0,p.RowCount++);return p;}
  void Put(TableLayoutPanel p,Control c,int bottom=8){c.Margin=new Padding(0,0,0,bottom);c.Dock=DockStyle.Top;p.Controls.Add(c,0,p.RowCount++);}
  TableLayoutPanel Field(string name,Control c){var p=new TableLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=1,RowCount=2,Dock=DockStyle.Top,Margin=new Padding(0,0,10,0),BackColor=Color.Transparent};p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));p.Controls.Add(Theme.Caption(name),0,0);p.Controls.Add(c,0,1);return p;}
  var title=new Label{Text="Tiger Stream",ForeColor=Theme.Text,Font=new Font("Segoe UI Semibold",24),AutoSize=true};Add(title,2);
  Add(new Label{Text="TRANSMISSÃO DIRETA  •  WEBRTC P2P",ForeColor=Theme.Muted,Font=new Font("Segoe UI",9),AutoSize=true},16);
  foreach(var button in new[]{refresh,chrome,apply,copy,watch})Theme.Button(button);Theme.Button(start,true);Theme.Button(stop,false,true);
  var sourceCard=Card("01  /  CONTEÚDO");
  Put(sourceCard,Field("Janela ou jogo",sources),9);Put(sourceCard,Buttons(refresh,chrome),0);Add(sourceCard);
  resolution.Items.AddRange(new object[]{240,360,480,720,1080});resolution.SelectedItem=720;
  fps.Items.AddRange(new object[]{24,30,60});fps.SelectedItem=60;
  soundRate.Items.AddRange(new object[]{64,96,128,192,256});soundRate.SelectedItem=192;
  codec.Items.AddRange(new object[]{"CPU (compatibilidade)","NVIDIA NVENC","Intel Quick Sync","AMD AMF"});codec.SelectedIndex=0;
  var quality=Card("02  /  QUALIDADE");
  var cols=new TableLayoutPanel{ColumnCount=2,RowCount=2,Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Margin=Padding.Empty,BackColor=Color.Transparent};cols.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));cols.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
  cols.Controls.Add(Field("Resolução (p)",resolution),0,0);cols.Controls.Add(Field("Quadros por segundo",fps),1,0);
  cols.Controls.Add(Field("Áudio (kbps)",soundRate),0,1);cols.Controls.Add(Field("Codificador",codec),1,1);
  foreach(Control c in cols.Controls)c.Margin=new Padding(0,0,10,10);
  Put(quality,cols,0);
  audio.ForeColor=Theme.Text;audio.BackColor=Color.Transparent;audio.FlatStyle=FlatStyle.Flat;audio.FlatAppearance.CheckedBackColor=Theme.Green;audio.Padding=new Padding(0,2,0,2);Put(quality,audio,0);Add(quality);
  var monitor=Card("03  /  STATUS");
  stats.Text="0 espectadores  •  0,00 Mbps  •  0 MB";stats.ForeColor=Theme.Text;stats.Font=new Font("Segoe UI Semibold",10);Put(monitor,stats,5);
  status.ForeColor=Theme.Muted;status.Font=new Font("Segoe UI",9);status.AutoSize=false;status.Height=42;status.Width=560;status.AutoEllipsis=true;Put(monitor,status,0);Add(monitor);
  start.Text="Iniciar transmissão";stop.Text="Encerrar";copy.Text="Copiar convite";watch.Text="Assistir";
  Add(Buttons(start,apply,stop),8);Add(Buttons(copy,watch),0);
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
  try{File.WriteAllText(logFile,"");session=new PeerSession{WithAudio=useAudio,AnnouncementPeer=botPeer,AnnouncementKey=botKey};session.Status+=m=>{if(!closing&&!IsDisposed)BeginInvoke((Action)(()=>status.Text=m));};await session.Start();if(useAudio)await StartAudio();StartVideo();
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
