using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Win32;
record Settings(string Music,string Node,string Python,string Group,int Slot,string Guild,string Token);
static class Program{
 public static readonly string Data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TigerHost");
 static readonly string Config=Path.Combine(Data,"config.bin");
 [STAThread] static void Main(){
  ApplicationConfiguration.Initialize();
  using var one=new Mutex(true,@"Local\TigerHost.Tray",out bool first);if(!first)return;
  Directory.CreateDirectory(Data);
  Settings? config=null;
  try{if(File.Exists(Config))config=JsonSerializer.Deserialize<Settings>(ProtectedData.Unprotect(File.ReadAllBytes(Config),null,DataProtectionScope.CurrentUser));}catch{}
  if(config==null){
   using var setup=new Setup();if(setup.ShowDialog()!=DialogResult.OK||setup.Value==null)return;
   config=setup.Value;
   File.WriteAllBytes(Config,ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(config),null,DataProtectionScope.CurrentUser));
  }
  Application.Run(new HostContext(config));
 }
 public static void Extract(string name,string target){using var input=Assembly.GetExecutingAssembly().GetManifestResourceStream(name)??throw new IOException("Recurso ausente.");using var output=File.Create(target);input.CopyTo(output);}
}
static class Look{
 public static readonly Color Bg=Color.FromArgb(13,16,18),Surface=Color.FromArgb(22,28,30),Text=Color.FromArgb(235,242,241),Muted=Color.FromArgb(159,174,176),Green=Color.FromArgb(135,230,65);
 public static void Form(Form f,string title,int w,int h){f.Text=title;f.ClientSize=new Size(w,h);f.StartPosition=FormStartPosition.CenterScreen;f.FormBorderStyle=FormBorderStyle.FixedSingle;f.MaximizeBox=false;f.BackColor=Bg;f.ForeColor=Text;f.Font=new Font("Segoe UI",10);}
 public static Label Label(Control p,string t,int x,int y,int w,int h,int size=10,bool bold=false,Color? color=null){var l=new Label{Text=t,Bounds=new Rectangle(x,y,w,h),Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=color??Text,AutoEllipsis=true};p.Controls.Add(l);return l;}
 public static Button Button(Control p,string t,int x,int y,int w,int h,Action a){var b=new Button{Text=t,Bounds=new Rectangle(x,y,w,h),FlatStyle=FlatStyle.Flat,BackColor=Green,ForeColor=Bg};b.FlatAppearance.BorderSize=0;b.Click+=(_,_)=>a();p.Controls.Add(b);return b;}
 public static Panel Card(Control p,int x,int y,int w,int h){var c=new Panel{BackColor=Surface,Bounds=new Rectangle(x,y,w,h)};p.Controls.Add(c);return c;}
}
sealed class Setup:Form{
 public Settings? Value;
 readonly TextBox music=new(),group=new(),guild=new(),token=new();
 readonly NumericUpDown slot=new(){Minimum=0,Maximum=7,Value=0};
 readonly CheckBox consent=new(){Text="Autorizo este PC a hospedar os bots automaticamente enquanto o Tiger Host estiver aberto.",AutoSize=false};
 public Setup(){
  Look.Form(this,"Tiger Host — configuração inicial",610,500);
  Look.Label(this,"Tiger Host",20,12,570,40,22,true);
  Look.Label(this,"Versão de teste • usa o TigorBot V24.11 já preparado neste PC.",20,53,570,24,10,false,Look.Muted);
  Look.Label(this,"Pasta do TigorBot Music (motor preparado e token configurado)",20,88,570,24);
  Box(music,20,114,450);Look.Button(this,"Selecionar",480,114,110,29,()=>{using var f=new FolderBrowserDialog();if(f.ShowDialog()==DialogResult.OK)music.Text=f.SelectedPath;});
  Look.Label(this,"Chave privada da fila (64 caracteres hexadecimais)",20,153,570,23);
  Box(group,20,177,450);group.Text=Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
  Look.Button(this,"Copiar chave",480,177,110,29,()=>{if(group.TextLength>0)Clipboard.SetText(group.Text);});
  Look.Label(this,"Posição: 0 = dono; 1 a 7 = convidados (uma por PC)",20,215,570,23);
  slot.SetBounds(20,241,90,29);Controls.Add(slot);
  Look.Label(this,"ID do servidor Discord",20,278,570,23);Box(guild,20,301,570);
  Look.Label(this,"Token privado do Tiger Stream",20,336,570,23);Box(token,20,360,570);token.UseSystemPasswordChar=true;
  consent.SetBounds(20,398,570,44);Controls.Add(consent);
  Look.Button(this,"Salvar e entrar na fila",360,452,230,34,Save);
 }
 void Box(TextBox b,int x,int y,int w){b.SetBounds(x,y,w,29);b.BackColor=Look.Surface;b.ForeColor=Look.Text;b.BorderStyle=BorderStyle.FixedSingle;Controls.Add(b);}
 void Save(){
  try{
   if(!consent.Checked)throw new Exception("Marque a autorização para hospedar.");
   var dir=Path.GetFullPath(music.Text.Trim());
   var paths=File.ReadAllLines(Path.Combine(dir,".desktop","runtime-paths.txt"));
   if(paths.Length<2||!File.Exists(paths[0])||!File.Exists(paths[1])||!File.Exists(Path.Combine(dir,"main.mjs"))||!File.Exists(Path.Combine(dir,".env"))||!Directory.Exists(Path.Combine(dir,"node_modules","discord.js")))throw new Exception("Prepare o TigorBot Music V24.11 primeiro e selecione sua pasta.");
   string key=group.Text.Trim().ToLowerInvariant(),g=guild.Text.Trim(),t=token.Text.Trim();
   if(!System.Text.RegularExpressions.Regex.IsMatch(key,@"\A[a-f0-9]{64}\z")||!System.Text.RegularExpressions.Regex.IsMatch(g,@"\A\d{17,20}\z")||!System.Text.RegularExpressions.Regex.IsMatch(t,@"\A[A-Za-z0-9._-]{20,}\z"))throw new Exception("Confira a chave, o ID e o token.");
   Value=new Settings(dir,paths[0],paths[1],key,(int)slot.Value,g,t);DialogResult=DialogResult.OK;Close();
  }catch(Exception e){MessageBox.Show(e.Message,"Configuração");}
 }
}
sealed class HostContext:ApplicationContext{
 readonly Settings settings;
 readonly NotifyIcon tray;
 readonly Form view=new();
 readonly Label music,stream,queue,state;
 readonly System.Windows.Forms.Timer timer=new(){Interval=1500};
 readonly string file=Path.Combine(Program.Data,"status.json");
 Process? worker;IntPtr job;bool quitting;DateTime retry=DateTime.MinValue;
 public HostContext(Settings s){
  settings=s;Look.Form(view,"Tiger Host",520,354);view.ShowInTaskbar=false;
  Look.Label(view,"Tiger Host",18,10,480,43,24,true);
  Look.Label(view,"Central de hospedagem automática",20,55,480,25,10,false,Look.Muted);
  var a=Look.Card(view,20,90,235,76);Look.Label(a,"Tiger Music",12,8,210,28,13,true);music=Look.Label(a,"Aguardando",12,39,210,25,10,false,Look.Green);
  var b=Look.Card(view,265,90,235,76);Look.Label(b,"Tiger Stream",12,8,210,28,13,true);stream=Look.Label(b,"Aguardando",12,39,210,25,10,false,Look.Green);
  var c=Look.Card(view,20,176,480,100);Look.Label(c,"Fila de hospedagem",12,7,450,24,11,true);
  queue=Look.Label(c,"Conectando…",12,32,450,26,10,false,Look.Muted);
  state=Look.Label(c,"Aguardando",12,60,450,29,11,true,Look.Green);
  var startup=new CheckBox{Text="Iniciar junto com o Windows",Bounds=new Rectangle(20,287,480,29),ForeColor=Look.Text,Checked=StartupEnabled()};view.Controls.Add(startup);
  startup.CheckedChanged+=(_,_)=>{try{using var k=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");if(startup.Checked)k.SetValue("TigerHost","\""+Environment.ProcessPath+"\"");else k.DeleteValue("TigerHost",false);}catch{state.Text="Não foi possível alterar a inicialização.";}};
  Look.Label(view,"v0.1.0 • experimental • sem notificações",20,322,480,21,9,false,Look.Muted);
  view.FormClosing+=(_,e)=>{if(!quitting&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;view.Hide();}};
  view.Resize+=(_,_)=>{if(view.WindowState==FormWindowState.Minimized)view.Hide();};
  tray=new NotifyIcon{Icon=SystemIcons.Application,Text="Tiger Host — aguardando",Visible=true};
  var menu=new ContextMenuStrip();menu.Items.Add("Expandir",null,(_,_)=>Expand());menu.Items.Add("Encerrar Tiger Host",null,(_,_)=>ExitThread());tray.ContextMenuStrip=menu;
  timer.Tick+=(_,_)=>Tick();timer.Start();Start();
 }
 bool StartupEnabled(){try{using var k=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");return string.Equals(k?.GetValue("TigerHost") as string,"\""+Environment.ProcessPath+"\"",StringComparison.OrdinalIgnoreCase);}catch{return false;}}
 void Expand(){view.ShowInTaskbar=true;view.Show();view.WindowState=FormWindowState.Normal;view.Activate();}
 void Start(){
  if(quitting)return;
  try{
   var dir=Path.Combine(settings.Music,".desktop");Directory.CreateDirectory(dir);
   var entry=Path.Combine(dir,"tiger-host.mjs");var bot=Path.Combine(dir,"tiger-stream-host.mjs");
   Program.Extract("host.mjs",entry);Program.Extract("stream.mjs",bot);
   File.Delete(file);
   job=Job.Make();
   var psi=new ProcessStartInfo(settings.Node){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=settings.Music};psi.ArgumentList.Add(entry);
   worker=new Process{StartInfo=psi};worker.OutputDataReceived+=(_,_)=>{};worker.ErrorDataReceived+=(_,_)=>{};
   if(!worker.Start())throw new Exception("Motor indisponível.");
   if(!Job.AssignProcessToJobObject(job,worker.Handle))throw new Exception("Não foi possível proteger os motores.");
   worker.BeginOutputReadLine();worker.BeginErrorReadLine();
   worker.StandardInput.WriteLine(JsonSerializer.Serialize(new{group=settings.Group,slot=settings.Slot,music=settings.Music,stream=bot,guild=settings.Guild,token=settings.Token,python=settings.Python,status=file}));worker.StandardInput.Flush();
  }catch{Stop();state.Text="Motor indisponível. Confira a instalação V24.11.";retry=DateTime.UtcNow.AddSeconds(15);}
 }
 void Tick(){
  if(quitting)return;
  if(worker==null||worker.HasExited){if(worker!=null){Stop();retry=DateTime.UtcNow.AddSeconds(10);}if(DateTime.UtcNow>=retry)Start();return;}
  try{
   using var d=JsonDocument.Parse(File.ReadAllText(file));var x=d.RootElement;
   if(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()-x.GetProperty("updated").GetInt64()>15000){state.Text="Reconectando";Stop();retry=DateTime.UtcNow.AddSeconds(10);return;}
   music.Text=x.GetProperty("music").GetString();stream.Text=x.GetProperty("stream").GetString();state.Text=x.GetProperty("state").GetString();
   var order=x.GetProperty("queue").EnumerateArray().Select(v=>v.GetInt32()).ToArray();
   queue.Text=string.Join("  →  ",order.Select(n=>n==settings.Slot?"Você":n==0?"Dono":"Host "+n));
   tray.Text="Tiger Host — "+(state.Text.Length>40?state.Text[..40]:state.Text);
  }catch{}
 }
 void Stop(){
  var p=worker;worker=null;
  if(p!=null){try{p.StandardInput.Close();if(!p.WaitForExit(6500))p.Kill(true);}catch{}p.Dispose();}
  if(job!=IntPtr.Zero){Job.CloseHandle(job);job=IntPtr.Zero;}
 }
 protected override void ExitThreadCore(){quitting=true;timer.Stop();Stop();tray.Visible=false;tray.Dispose();view.Dispose();base.ExitThreadCore();}
}
static class Job{
 [StructLayout(LayoutKind.Sequential)]struct Basic{public long a,b;public uint flags;public UIntPtr min,max;public uint processes;public UIntPtr affinity;public uint priority,scheduling;}
 [StructLayout(LayoutKind.Sequential)]struct Io{public ulong a,b,c,d,e,f;}
 [StructLayout(LayoutKind.Sequential)]struct Extended{public Basic basic;public Io io;public UIntPtr processMemory,jobMemory,peakProcess,peakJob;}
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr CreateJobObject(IntPtr attr,string? name);
 [DllImport("kernel32.dll")]static extern bool SetInformationJobObject(IntPtr job,int type,IntPtr data,uint length);
 [DllImport("kernel32.dll")]public static extern bool AssignProcessToJobObject(IntPtr job,IntPtr process);
 [DllImport("kernel32.dll")]public static extern bool CloseHandle(IntPtr handle);
 public static IntPtr Make(){
  IntPtr h=CreateJobObject(IntPtr.Zero,null);if(h==IntPtr.Zero)throw new IOException("Job indisponível.");
  var v=new Extended{basic=new Basic{flags=0x2000}};int size=Marshal.SizeOf<Extended>();var mem=Marshal.AllocHGlobal(size);
  try{Marshal.StructureToPtr(v,mem,false);if(!SetInformationJobObject(h,9,mem,(uint)size)){CloseHandle(h);throw new IOException("Proteção indisponível.");}return h;}finally{Marshal.FreeHGlobal(mem);}
 }
}
