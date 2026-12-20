import {spawnSync} from "node:child_process";
import {Client,GatewayIntentBits,version} from "discord.js";
import {existsSync} from "node:fs";
import {join,dirname} from "node:path";
const settings=String.raw`
$ErrorActionPreference='Stop'
$OutputEncoding=[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
[Windows.Forms.Application]::EnableVisualStyles()
$dir=Join-Path $env:LOCALAPPDATA 'TigerStream\Bot'
$file=Join-Path $dir 'settings.json'
$token=''; $guild=''
if(Test-Path $file){
 try {
  $c=Get-Content $file -Raw | ConvertFrom-Json
  $guild=[string]$c.guild
  $sec=ConvertTo-SecureString ([string]$c.token)
  $token=[Net.NetworkCredential]::new('', $sec).Password
 } catch {$token=''}
}
if($token -and $guild -match '^\d{17,20}$' -and $env:TIGERSTREAM_RECONFIGURE -ne '1'){
 @{token=$token;guild=$guild}|ConvertTo-Json -Compress
 exit 0
}
$f=[Windows.Forms.Form]::new()
$f.Text='Tiger Stream - Configurar bot'
$f.StartPosition='CenterScreen';$f.ClientSize=[Drawing.Size]::new(490,245)
$f.FormBorderStyle='FixedDialog';$f.MaximizeBox=$false;$f.MinimizeBox=$false
$f.BackColor=[Drawing.Color]::FromArgb(21,26,28);$f.ForeColor=[Drawing.Color]::White
$f.Font=[Drawing.Font]::new('Segoe UI',10)
function Label($text,$x,$y,$w,$h){$l=[Windows.Forms.Label]::new();$l.Text=$text;$l.SetBounds($x,$y,$w,$h);$f.Controls.Add($l)}
Label 'Tiger Stream | Administrador' 18 12 450 30
Label 'Token do bot (Discord Developer Portal)' 18 50 450 22
$t=[Windows.Forms.TextBox]::new();$t.SetBounds(18,75,450,28);$t.UseSystemPasswordChar=$true;$t.Text=$token;$f.Controls.Add($t)
Label 'ID do servidor Discord' 18 113 450 22
$g=[Windows.Forms.TextBox]::new();$g.SetBounds(18,139,450,28);$g.Text=$guild;$f.Controls.Add($g)
Label 'Dados protegidos pelo Windows neste usuário.' 18 178 450 22
$b=[Windows.Forms.Button]::new();$b.Text='Salvar e iniciar';$b.SetBounds(310,205,158,30);$b.BackColor=[Drawing.Color]::FromArgb(135,230,65);$b.ForeColor=[Drawing.Color]::Black;$b.FlatStyle='Flat'
$b.Add_Click({
 if($t.Text.Trim() -notmatch '^[A-Za-z0-9._-]{20,}$' -or $g.Text.Trim() -notmatch '^\d{17,20}$'){
  [void][Windows.Forms.MessageBox]::Show('Confira o token e o ID do servidor.','Tiger Stream');return
 }
 $f.DialogResult=[Windows.Forms.DialogResult]::OK;$f.Close()
})
$f.Controls.Add($b);$f.AcceptButton=$b
if($f.ShowDialog() -ne [Windows.Forms.DialogResult]::OK){$f.Dispose();exit 2}
$token=$t.Text.Trim();$guild=$g.Text.Trim();$f.Dispose()
New-Item -ItemType Directory -Path $dir -Force | Out-Null
$secure=ConvertTo-SecureString $token -AsPlainText -Force
@{token=(ConvertFrom-SecureString $secure);guild=$guild}|ConvertTo-Json -Compress|Set-Content $file -Encoding UTF8
@{token=$token;guild=$guild}|ConvertTo-Json -Compress
`;
async function main(){
 if(process.argv.includes("--self-test")){
  const c=new Client({intents:[GatewayIntentBits.Guilds]});
  if(!version||typeof WebSocket!=="function"||!c.channels)throw Error("Dependências ausentes");
  console.log("Tiger Stream Bot: runtime OK");
  await c.destroy();return;
 }
 if(process.platform!=="win32")throw Error("Esta edição é para Windows.");
 process.title="Tiger Stream Bot";
 console.log("Tiger Stream Bot | Administrador");
 console.log("Mantenha esta janela aberta. Ctrl+C encerra o bot.");
 // Configuration never becomes part of the public executable.
 const powershell=join(process.env.SystemRoot||"C:\\Windows","System32","WindowsPowerShell","v1.0","powershell.exe");
 const result=spawnSync(powershell,["-NoLogo","-NoProfile","-NonInteractive","-STA","-EncodedCommand",Buffer.from(settings,"utf16le").toString("base64")],{encoding:"utf8",windowsHide:true,env:{...process.env,TIGERSTREAM_RECONFIGURE:process.argv.includes("--configurar")?"1":"0"}});
 if(result.status===2)return;
 if(result.error||result.status!==0)throw Error("Não foi possível abrir/salvar a configuração do Windows.");
 let config;try{config=JSON.parse(result.stdout.trim());}catch{throw Error("Configuração inválida.");}
 if(!/^[A-Za-z0-9._-]{20,}$/.test(config.token)||!/^\d{17,20}$/.test(config.guild))throw Error("Dados de configuração inválidos.");
 process.env.DISCORD_TOKEN=config.token;process.env.DISCORD_GUILD_ID=config.guild;
 await import("./bot.js");
}
main().catch(e=>{console.error("Falha: "+e.message);console.error("Confira os dados. Para reconfigurar, execute com --configurar.");process.exitCode=1;setTimeout(()=>{},20000);});
