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
record Source(IntPtr Handle,int Pid,string Title,string Name,string? Monitor=null){public bool IsMonitor=>Monitor!=null;public override string ToString()=>Title;}
static class Theme{
 public static readonly Color Background=Color.FromArgb(13,16,18), Surface=Color.FromArgb(21,26,28), Field=Color.FromArgb(30,36,38), Border=Color.FromArgb(55,64,66), Text=Color.FromArgb(238,242,243), Muted=Color.FromArgb(160,173,176), Green=Color.FromArgb(135,230,65), DarkGreen=Color.FromArgb(28,53,24);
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
sealed class PanelForm:Form{
 delegate bool EnumProc(IntPtr h,IntPtr l);
 [DllImport("user32.dll")]static extern bool EnumWindows(EnumProc cb,IntPtr l);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")]static extern bool IsWindow(IntPtr h);
 [DllImport("user32.dll")]static extern int GetWindowText(IntPtr h,StringBuilder b,int n);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint p);
 [DllImport("user32.dll")]static extern IntPtr MonitorFromPoint(Point p,uint flags);
 readonly DarkSelect sources=new(),browsers=new(),resolution=new(),fps=new(),soundRate=new(),codec=new();
 readonly StreamButton start=new(){Text="▶  Iniciar transmissão",Primary=true},stop=new(){Text="Encerrar",Enabled=false,Danger=true},apply=new(){Text="Aplicar qualidade",Enabled=false},copy=new(){Text="Copiar convite",Enabled=false},watch=new(){Text="Assistir",Enabled=false},refresh=new(){Text="↻  Atualizar lista"},chrome=new(){Text="Chrome separado"};
 readonly StreamButton browserMode=new(){Text="Navegador"},gameMode=new(){Text="Jogo"},screenMode=new(){Text="Tela inteira"},audioOn=new(){Text="Áudio do navegador"},audioOff=new(){Text="Sem áudio"};
 readonly Label countLabel=new(),uploadLabel=new(),bytesLabel=new(),status=new(),browserLabel=new(),sourceLabel=new();
 readonly List<Source> available=new();
 static readonly Dictionary<string,string> browserNames=new(StringComparer.OrdinalIgnoreCase){{"chrome","Google Chrome"},{"msedge","Microsoft Edge"},{"firefox","Mozilla Firefox"},{"opera","Opera"},{"brave","Brave"},{"vivaldi","Vivaldi"},{"chromium","Chromium"},{"arc","Arc"},{"zen","Zen"},{"waterfox","Waterfox"},{"floorp","Floorp"},{"librewolf","LibreWolf"}};
 int captureMode;bool soundWanted=true,updatingSources;
 double uiScale=1;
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
  Text="Tiger Stream";StartPosition=FormStartPosition.CenterScreen;BackColor=Theme.Background;ForeColor=Theme.Text;AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;ShowIcon=false;AutoScroll=false;
  var wa=(Screen.PrimaryScreen??Screen.FromPoint(Cursor.Position)).WorkingArea;
  uiScale=Math.Min(1.35,Math.Min((wa.Width-24)/1080d,(wa.Height-54)/638d));
  uiScale=Math.Max(.48,uiScale);ClientSize=new Size(S(1080),S(638));
  Font=new Font("Segoe UI",S(13),GraphicsUnit.Pixel);
  HandleCreated+=(_,_)=>Theme.DarkWindow(Handle);if(IsHandleCreated)Theme.DarkWindow(Handle);
  void At(Control parent,Control c,int x,int y,int w,int h,int font=13,bool bold=false){
   c.SetBounds(S(x),S(y),S(w),S(h));c.Font=new Font("Segoe UI",Math.Max(8,S(font)),bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
   if(c is Label l){l.AutoSize=false;l.BackColor=Color.Transparent;l.TextAlign=ContentAlignment.MiddleLeft;l.AutoEllipsis=true;}
   parent.Controls.Add(c);
  }
  Label Txt(Control p,string text,int x,int y,int w,int h,int font=13,bool bold=false,Color? color=null){
   var l=new Label{Text=text,ForeColor=color??Theme.Text};At(p,l,x,y,w,h,font,bold);return l;
  }
  void Line(Control p,int x,int y,int w,int h,Color? color=null)=>At(p,new Panel{BackColor=color??Theme.Border},x,y,w,h);
  StreamCard Card(int y,int h,string title){
   var p=new StreamCard();At(this,p,185,y,875,h);Txt(p,title,16,7,840,26,15,true,Theme.Green);Line(p,16,38,843,1);return p;
  }
  void Btn(Control p,StreamButton button,int x,int y,int w,int h,int font=13){At(p,button,x,y,w,h,font,true);}
  void Field(Control p,string label,DarkSelect c,int x,int w){Txt(p,label,x,47,w,20,12,true,Theme.Muted);At(p,c,x,71,w,32);}
  var side=new Panel{BackColor=Color.FromArgb(10,13,14)};At(this,side,0,0,169,638);
  Txt(side,"Tiger Stream",16,18,145,29,21,true);Txt(side,"Transmissão P2P",16,49,145,20,12,false,Theme.Muted);
  var nav=new StreamButton{Text="Transmissão",Selected=true};Btn(side,nav,10,86,149,42);
  var settings=new StreamButton{Text="Configurações"};Btn(side,settings,10,138,149,42);
  var about=new StreamButton{Text="Sobre"};Btn(side,about,10,190,149,42);
  Txt(side,"v0.6.0  •  experimental",15,595,146,25,11,false,Theme.Muted);
  Txt(this,"Transmissão",185,10,875,40,28,true);
  Txt(this,"Compartilhe seu jogo, navegador ou tela com seus amigos.",185,49,875,23,13,false,Theme.Muted);
  Line(this,185,76,875,2,Theme.Green);
  var content=Card(90,205,"01   Conteúdo da transmissão");
  Txt(content,"Tipo de captura",16,46,300,20,13,true);
  Btn(content,browserMode,16,73,99,89);Btn(content,gameMode,124,73,99,89);Btn(content,screenMode,232,73,99,89);
  Line(content,342,49,1,140);Line(content,651,49,1,140);
  browserLabel.Text="Navegador em execução";browserLabel.ForeColor=Theme.Muted;At(content,browserLabel,354,47,284,20,12,true);
  At(content,browsers,354,70,283,30);
  sourceLabel.Text="Janela do navegador";sourceLabel.ForeColor=Theme.Muted;At(content,sourceLabel,354,103,284,20,12,true);
  At(content,sources,354,126,283,30);
  Btn(content,refresh,354,164,137,29,11);Btn(content,chrome,498,164,139,29,11);
  Txt(content,"Áudio",664,46,193,20,13,true);
  Btn(content,audioOn,664,73,195,34,12);Btn(content,audioOff,664,114,195,34,12);
  Txt(content,"Sem microfone",665,163,193,22,11,false,Theme.Muted);
  var quality=Card(306,116,"02   Qualidade da transmissão");
  resolution.Format=o=>o+"p";fps.Format=o=>o+" FPS";soundRate.Format=o=>o+" kbps";
  resolution.Items.AddRange(new object[]{240,360,480,720,1080});resolution.SelectedItem=720;
  fps.Items.AddRange(new object[]{24,30,60});fps.SelectedItem=60;
  soundRate.Items.AddRange(new object[]{64,96,128,192,256});soundRate.SelectedItem=192;
  codec.Items.AddRange(new object[]{"CPU (compatibilidade)","NVIDIA NVENC","Intel Quick Sync","AMD AMF"});codec.SelectedIndex=0;
  Field(quality,"Resolução",resolution,16,197);Field(quality,"Quadros por segundo",fps,225,197);Field(quality,"Qualidade do áudio",soundRate,434,197);Field(quality,"Codificador",codec,643,216);
  var monitor=Card(433,122,"03   Status da transmissão");
  void Metric(Label value,string label,int x,int w){
   var p=new StreamCard();At(monitor,p,x,46,w,65);
   value.ForeColor=Theme.Text;value.Text="0";At(p,value,10,6,w-20,26,19,true);
   Txt(p,label,10,33,w-20,22,11,false,Theme.Muted);
  }
  Metric(countLabel,"Espectadores",16,151);Metric(uploadLabel,"Upload",176,151);Metric(bytesLabel,"Enviados",336,151);
  var state=new StreamCard();At(monitor,state,496,46,363,65);status.ForeColor=Theme.Green;At(state,status,10,6,343,53,12,true);status.AutoEllipsis=true;
  var footer=new StreamCard();At(this,footer,185,566,875,57);
  Btn(footer,start,10,8,224,41,15);Btn(footer,apply,243,8,150,41,12);Btn(footer,copy,402,8,159,41,13);Btn(footer,watch,570,8,139,41,13);Btn(footer,stop,718,8,147,41,13);
  settings.Click+=(_,_)=>{if(session!=null){status.Text="Altere a qualidade acima e clique em Aplicar qualidade.";return;}if(MessageBox.Show("Restaurar qualidade padrão? 720p, 60 FPS, áudio 192 kbps e codificador CPU.","Configurações",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes){resolution.SelectedItem=720;fps.SelectedItem=60;soundRate.SelectedItem=192;codec.SelectedIndex=0;soundWanted=true;AudioPolicy();}};
  about.Click+=(_,_)=>MessageBox.Show("Tiger Stream 0.6.0 — experimental\nTransmissão direta WebRTC P2P.\nO vídeo não passa pelo bot. Cada espectador usa upload do transmissor.\nWindows 11 x64.","Sobre Tiger Stream",MessageBoxButtons.OK,MessageBoxIcon.Information);
  nav.Click+=(_,_)=>{if(session==null)browserMode.Focus();else apply.Focus();};
  start.Click+=async(_,_)=>await Begin();stop.Click+=(_,_)=>Close();apply.Click+=async(_,_)=>await Apply();
  copy.Click+=(_,_)=>{if(session!=null)try{Clipboard.SetText(session.Invite);status.Text="Convite copiado!";}catch(Exception e){status.Text=e.Message;}};
  watch.Click+=(_,_)=>{if(session!=null)Process.Start(new ProcessStartInfo(session.Invite){UseShellExecute=true});};
  browserMode.Click+=(_,_)=>SelectMode(0);gameMode.Click+=(_,_)=>SelectMode(1);screenMode.Click+=(_,_)=>SelectMode(2);
  audioOn.Click+=(_,_)=>{soundWanted=true;AudioPolicy();};audioOff.Click+=(_,_)=>{soundWanted=false;AudioPolicy();};
  refresh.Click+=(_,_)=>Populate();chrome.Click+=(_,_)=>OpenChrome();sources.SelectedIndexChanged+=(_,_)=>{if(!updatingSources)AudioPolicy();};
  browsers.SelectedIndexChanged+=(_,_)=>{if(!updatingSources)FilterSources();};
  tray.ContextMenuStrip=new ContextMenuStrip();tray.ContextMenuStrip.Items.Add("Abrir controle",null,(_,_)=>Restore());tray.ContextMenuStrip.Items.Add("Encerrar transmissão",null,(_,_)=>Close());tray.DoubleClick+=(_,_)=>Restore();
  Resize+=(_,_)=>{if(session!=null&&WindowState==FormWindowState.Minimized)Hide();};
  timer.Tick+=(_,_)=>{if(session==null)return;var b=Interlocked.Read(ref session.Bytes);var now=Environment.TickCount64;double mbps=previousTick==0?0:(b-previous)*8d/Math.Max(1,now-previousTick)/1000;previous=b;previousTick=now;countLabel.Text=session.Count.ToString();uploadLabel.Text=$"{mbps:F2} Mbps";bytesLabel.Text=$"{b/1000000d:F1} MB";
   if(source!=null&&!SourceValid(source)){Close();return;}
   if(!busy&&video?.HasExited==true){Stop();status.Text="Codificador encerrou. Consulte "+logFile;}
  };
  FormClosing+=(_,_)=>{closing=true;Stop();tray.Dispose();};SelectMode(0);
 }
 static int GetPid(IntPtr h){GetWindowThreadProcessId(h,out uint p);return (int)p;}
 void Restore(){Show();WindowState=FormWindowState.Normal;Activate();}
 int S(int n)=>Math.Max(1,(int)Math.Round(n*uiScale));
 static IntPtr ScreenHandle(Screen s)=>MonitorFromPoint(new Point(s.Bounds.Left+s.Bounds.Width/2,s.Bounds.Top+s.Bounds.Height/2),0);
 static bool SourceValid(Source s)=>s.IsMonitor?Screen.AllScreens.Any(m=>m.DeviceName==s.Monitor&&ScreenHandle(m)==s.Handle):IsWindow(s.Handle)&&GetPid(s.Handle)==s.Pid;
 void SelectMode(int mode){
  if(session!=null||busy||preparing)return;captureMode=mode;
  browserMode.Selected=mode==0;gameMode.Selected=mode==1;screenMode.Selected=mode==2;
  browsers.Visible=browserLabel.Visible=chrome.Visible=mode==0;
  sourceLabel.Text=mode==0?"Janela do navegador":mode==1?"Jogo em execução":"Monitor";
  sourceLabel.Top=S(mode==0?103:47);sources.Top=S(mode==0?126:70);
  audioOn.Text=mode==0?"Áudio do navegador":mode==1?"Áudio do jogo":"Áudio do sistema";
  Populate();
 }
 static bool IsGame(Process p){
  string name=p.ProcessName.ToLowerInvariant();
  if(browserNames.ContainsKey(name)||new[]{"explorer","discord","discordptb","discordcanary","steam","steamwebhelper","epicgameslauncher","eadesktop","battle.net","galaxyclient","ubisoftconnect","upc","riotclientservices","riotclientux","gamebar","applicationframehost","searchhost","systemsettings","taskmgr","notepad","cmd","powershell","windowsterminal","obs64","code","devenv","spotify","teams","ms-teams","slack","telegram","whatsapp","vlc","tigerstream","ffmpeg"}.Contains(name))return false;
  try{
   string path=p.MainModule?.FileName??"";if(path.Length==0)return false;
   var v=FileVersionInfo.GetVersionInfo(path);string dir=Path.GetDirectoryName(path)??"";
   if(path.Contains(@"\steamapps\common\",StringComparison.OrdinalIgnoreCase)||path.Contains(@"\Epic Games\",StringComparison.OrdinalIgnoreCase)||path.Contains(@"\GOG Games\",StringComparison.OrdinalIgnoreCase)||path.Contains(@"\EA Games\",StringComparison.OrdinalIgnoreCase)||path.Contains(@"\XboxGames\",StringComparison.OrdinalIgnoreCase)||path.Contains(@"\Ubisoft Game Launcher\games\",StringComparison.OrdinalIgnoreCase)||path.Contains(@"\Riot Games\",StringComparison.OrdinalIgnoreCase)||path.Contains(@"\Battle.net\",StringComparison.OrdinalIgnoreCase)&&!name.Contains("agent"))return true;
   if(File.Exists(Path.Combine(dir,"UnityPlayer.dll"))||Directory.Exists(Path.Combine(dir,name+"_Data"))||path.Contains(@"\Binaries\Win64\",StringComparison.OrdinalIgnoreCase)||name.EndsWith("-win64-shipping"))return true;
   if(new[]{"javaw","java","robloxplayerbeta","minecraft.windows","cs2","valorant-win64-shipping","fortniteclient-win64-shipping","gta5","gta5_enhanced","rdr2","dota2","hl2","eldenring","fc26","fc27","rocketleague","hades","hollow_knight","overwatch","wow","wowclassic","diablo iv","starcraft","league of legends","terraria","stardew valley","retroarch","dolphin","pcsx2","rpcs3","duckstation","project64","snes9x","cemu","ppssppwindows64","ryujinx","xenia"}.Contains(name))return true;
   foreach(ProcessModule m in p.Modules){if(new[]{"unityplayer.dll","gameassembly.dll","steam_api64.dll","steam_api.dll","fmodstudio.dll","cryengine.dll","godot.windows.template_release.x86_64.dll"}.Contains(m.ModuleName,StringComparer.OrdinalIgnoreCase))return true;}
  }catch{}return false;
 }
 void Populate(){
  if(session!=null||busy||preparing)return;
  var old=sources.SelectedItem as Source;var oldBrowser=browsers.SelectedItem as string;updatingSources=true;available.Clear();
  if(captureMode==2){int n=0;foreach(var m in Screen.AllScreens.OrderByDescending(m=>m.Primary).ThenBy(m=>m.DeviceName)){var handle=ScreenHandle(m);if(handle==IntPtr.Zero)continue;available.Add(new Source(handle,0,$"Tela {++n}"+(m.Primary?" • Principal":"")+$"  ({m.Bounds.Width} × {m.Bounds.Height})","Monitor",m.DeviceName));}}
  else EnumWindows((h,l)=>{if(!IsWindowVisible(h))return true;var t=new StringBuilder(512);if(GetWindowText(h,t,t.Capacity)==0)return true;int id=GetPid(h);if(id==Environment.ProcessId)return true;try{using var p=Process.GetProcessById(id);bool browser=browserNames.ContainsKey(p.ProcessName);if(captureMode==0?browser:IsGame(p))available.Add(new Source(h,id,t.ToString(),p.ProcessName));}catch{}return true;},IntPtr.Zero);
  browsers.Reset();if(captureMode==0){browsers.Items.AddRange(available.Select(x=>browserNames[x.Name]).Distinct().OrderBy(x=>x).Cast<object>());browsers.Placeholder="Nenhum navegador aberto";browsers.SelectedItem=oldBrowser;if(browsers.SelectedIndex<0&&browsers.Items.Count>0)browsers.SelectedIndex=0;}
  updatingSources=false;FilterSources(old);
 }
 void FilterSources(Source? old=null){
  updatingSources=true;sources.Reset();sources.Placeholder=captureMode==0?"Abra um navegador":captureMode==1?"Nenhum jogo reconhecido":"Nenhuma tela encontrada";
  var list=captureMode==0?available.Where(x=>browserNames[x.Name]==(browsers.SelectedItem as string)).OrderBy(x=>x.Title):available.AsEnumerable();
  sources.Items.AddRange(list.Cast<object>());if(old!=null)sources.SelectedItem=sources.Items.OfType<Source>().FirstOrDefault(x=>x.Handle==old.Handle&&x.Pid==old.Pid);
  if(sources.SelectedIndex<0&&sources.Items.Count>0)sources.SelectedIndex=0;updatingSources=false;AudioPolicy();
 }
 void AudioPolicy(){
  if(session!=null||busy||preparing)return;
  var s=sources.SelectedItem as Source;bool can=s!=null&&(s.IsMonitor||Environment.OSVersion.Version.Build>=20348);
  audioOn.Enabled=can;audioOff.Enabled=s!=null;audioOn.Selected=can&&soundWanted;audioOff.Selected=!can||!soundWanted;
  start.Enabled=s!=null;
  status.Text=s==null?(captureMode==1?"Abra um jogo reconhecido ou use Tela inteira.":"Selecione uma fonte de captura."):!soundWanted||!can?"Pronto para transmitir • sem áudio":captureMode==0?"Pronto • áudio do navegador (todas as abas do processo)":captureMode==1?"Pronto • áudio isolado do jogo":"Pronto • áudio da saída padrão do sistema";
  countLabel.Text="0";uploadLabel.Text="0,00 Mbps";bytesLabel.Text="0 MB";
 }
 void LockSource(bool locked){
  browserMode.Enabled=gameMode.Enabled=screenMode.Enabled=sources.Enabled=browsers.Enabled=refresh.Enabled=chrome.Enabled=!locked;
  audioOn.Enabled=audioOff.Enabled=!locked;
 }
 void OpenChrome(){try{var path=new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)}.Select(x=>Path.Combine(x,@"Google\Chrome\Application\chrome.exe")).FirstOrDefault(File.Exists)??throw new Exception("Chrome não encontrado.");
 var p=new ProcessStartInfo(path){UseShellExecute=false};p.ArgumentList.Add("--user-data-dir="+Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TigerStream","ChromeSeparado"));p.ArgumentList.Add("--new-window");p.ArgumentList.Add("--no-first-run");p.ArgumentList.Add("https://youtube.com");using var proc=Process.Start(p);isolatedPid=proc?.Id??0;status.Text="Chrome separado aberto. Atualize a lista.";}catch(Exception e){status.Text=e.Message;}}
 Process Encoder(params string[] args){
  var p=new ProcessStartInfo(ffmpeg){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardInput=true};
  foreach(var a in args)p.ArgumentList.Add(a);var proc=new Process{StartInfo=p};proc.ErrorDataReceived+=(_,e)=>{if(e.Data!=null)try{File.AppendAllText(logFile,e.Data+Environment.NewLine);}catch{}};if(!proc.Start())throw new Exception("Falha no codificador.");proc.BeginErrorReadLine();return proc;
 }
 void StartVideo(){
  int h=(int)resolution.SelectedItem!,f=(int)fps.SelectedItem!,w=h*16/9/2*2;
  int rate=(h switch{1080=>7500,720=>4200,480=>2100,360=>1050,_=>525})*f/60;
  string enc=new[]{"libx264","h264_nvenc","h264_qsv","h264_amf"}[codec.SelectedIndex];
  var args=new List<string>{"-hide_banner","-loglevel","warning","-filter_complex",$"gfxcapture={(source!.IsMonitor?"hmonitor":"hwnd")}={source.Handle.ToInt64()}:width={w}:height={h}:resize_mode=scale_aspect:max_framerate={f},hwdownload,format=bgra,fps={f},format=yuv420p[v]","-map","[v]","-an","-c:v",enc,"-profile:v","baseline","-bf","0","-g",Math.Max(12,f/2).ToString(),"-b:v",rate+"k","-maxrate",rate+"k","-bufsize",Math.Max(100,rate/3)+"k"};
  if(enc=="libx264")args.AddRange(new[]{"-preset","ultrafast","-tune","zerolatency","-x264-params","repeat-headers=1:scenecut=0"});
  if(enc=="h264_nvenc")args.AddRange(new[]{"-preset","p2","-tune","ull","-zerolatency","1"});
  if(enc=="h264_qsv")args.AddRange(new[]{"-preset","veryfast","-async_depth","1"});
  if(enc=="h264_amf")args.AddRange(new[]{"-usage","ultralowlatency"});
  args.AddRange(new[]{"-f","rtp","-payload_type","96","-flush_packets","1",$"rtp://127.0.0.1:{session!.VideoPort}?pkt_size=1100"});video=Encoder(args.ToArray());
 }
 async Task StartAudio(){
  var fmt=new WaveFormat(48000,16,2);
  var builder=new WasapiRecorderBuilder();
  if(source!.IsMonitor)builder.WithLoopbackCapture();else builder.WithProcessLoopback((uint)source.Pid,ProcessLoopbackMode.IncludeTargetProcessTree);
  recorder=await builder.WithFormat(fmt).WithBufferLength(40).BuildAsync().WaitAsync(TimeSpan.FromSeconds(8));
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
  if(busy||preparing||session!=null||sources.SelectedItem is not Source s)return;
  if(!File.Exists(ffmpeg)){if(preparing)return;preparing=true;start.Enabled=false;LockSource(true);try{await PrepareEncoder();}catch(Exception ex){status.Text="Falha ao preparar vídeo: "+ex.Message;return;}finally{preparing=false;LockSource(false);start.Enabled=true;}}
  if(!SourceValid(s)){status.Text="Fonte indisponível. Atualize a lista.";return;}
  bool useAudio=audioOn.Enabled&&soundWanted;
  if(MessageBox.Show($"Compartilhar {s.Title}?\nÁudio: {(useAudio?(s.IsMonitor?"saída padrão do sistema (inclusive outras aplicações)":"processo selecionado e seus filhos"):"sem áudio")}\nQualquer pessoa com o convite pode assistir.","Confirmar",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
  busy=true;start.Enabled=false;LockSource(true);source=s;
  try{File.WriteAllText(logFile,"");session=new PeerSession{WithAudio=useAudio,AnnouncementPeer=botPeer,AnnouncementKey=botKey};session.Status+=m=>{if(!closing&&!IsDisposed)BeginInvoke((Action)(()=>status.Text=m));};await session.Start();if(useAudio)await StartAudio();StartVideo();
   previous=previousTick=0;timer.Start();stop.Enabled=apply.Enabled=copy.Enabled=watch.Enabled=true;LockSource(true);tray.Visible=true;status.Text="Ao vivo. Copie o convite e envie aos amigos. Minimize para a bandeja.";
  }catch(Exception e){Stop();status.Text=e.Message;}finally{busy=false;if(session==null){LockSource(false);AudioPolicy();}}
 }
 async Task Apply(){
  if(busy||session==null)return;busy=true;apply.Enabled=false;
  try{Kill(ref video);if(session.WithAudio){StopAudio();await StartAudio();}StartVideo();status.Text="Qualidade alterada; conexões mantidas. Pode haver breve interrupção.";}
  catch(Exception e){Stop();status.Text=e.Message;}finally{busy=false;apply.Enabled=session!=null;}
 }
 static void Kill(ref Process? p){var old=p;p=null;if(old==null)return;try{if(!old.HasExited){old.Kill(true);old.WaitForExit(1500);}}catch{}old.Dispose();}
 void StopAudio(){audioQuit?.Cancel();try{recorder?.StopRecording();recorder?.Dispose();}catch{}recorder=null;Kill(ref audioEncoder);}
 void Stop(){timer.Stop();Kill(ref video);StopAudio();session?.Dispose();session=null;tray.Visible=false;stop.Enabled=apply.Enabled=copy.Enabled=watch.Enabled=false;LockSource(false);if(!closing){busy=false;AudioPolicy();}}
}
