using System.Drawing.Drawing2D;
static class NativeLook {
 public static GraphicsPath Shape(Rectangle r,int radius=8){
  var p=new GraphicsPath();int d=Math.Min(Math.Min(r.Width,r.Height),radius*2);
  if(d<2){p.AddRectangle(r);return p;}
  p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);
  p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
 }
 public static void Draw(Graphics g,Rectangle r,Color bg,Color edge,int radius=8){
  g.SmoothingMode=SmoothingMode.AntiAlias;using var p=Shape(r,radius);using var b=new SolidBrush(bg);using var pen=new Pen(edge);
  g.FillPath(b,p);g.DrawPath(pen,p);
 }
}
sealed class StreamCard:Panel {
 public StreamCard(){BackColor=Theme.Surface;DoubleBuffered=true;}
 protected override void OnPaintBackground(PaintEventArgs e){e.Graphics.Clear(Parent?.BackColor??Theme.Background);NativeLook.Draw(e.Graphics,new Rectangle(0,0,Width-1,Height-1),Theme.Surface,Theme.Border,10);}
}
sealed class StreamButton:Button {
 bool hover,selected;
 public bool Selected{get=>selected;set{selected=value;Invalidate();}}
 public bool Primary{get;set;}
 public bool Danger{get;set;}
 public StreamButton(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;TabStop=true;UseVisualStyleBackColor=false;}
 protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
 protected override void OnEnabledChanged(EventArgs e){base.OnEnabledChanged(e);Invalidate();}
 protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
 protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
 protected override void OnPaint(PaintEventArgs e){
  e.Graphics.Clear(Parent?.BackColor??Theme.Background);
  Color bg=!Enabled?Color.FromArgb(32,35,36):Primary?(hover?Color.FromArgb(160,239,91):Theme.Green):Selected?Theme.DarkGreen: Danger?Color.FromArgb(51,36,36):hover?Color.FromArgb(52,59,61):Theme.Field;
  Color edge=Enabled&&(Primary||Selected)?Theme.Green:Theme.Border;
  Color fg=!Enabled?Color.FromArgb(135,142,143):Primary?Color.FromArgb(14,25,13):Selected?Theme.Green:Danger?Color.FromArgb(246,182,179):Theme.Text;
  NativeLook.Draw(e.Graphics,new Rectangle(0,0,Width-1,Height-1),bg,edge,7);
  TextRenderer.DrawText(e.Graphics,Text,Font,new Rectangle(5,2,Width-10,Height-4),fg,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix);
  if(Focused&&ShowFocusCues){using var pen=new Pen(Theme.Muted){DashStyle=DashStyle.Dot};e.Graphics.DrawRectangle(pen,3,3,Width-7,Height-7);}
 }
}
sealed class DarkSelect:Control{
 readonly List<object> items=new();int index=-1;
 public List<object> Items=>items;
 public event EventHandler? SelectedIndexChanged;
 public Func<object,string>? Format{get;set;}
 public string Placeholder{get;set;}="Selecione";
 public int SelectedIndex{get=>index>=0&&index<items.Count?index:-1;set{int next=value>=0&&value<items.Count?value:-1;if(index==next)return;index=next;Invalidate();SelectedIndexChanged?.Invoke(this,EventArgs.Empty);}}
 public object? SelectedItem{get=>SelectedIndex<0?null:items[index];set=>SelectedIndex=value==null?-1:items.IndexOf(value);}
 public DarkSelect(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.Selectable,true);TabStop=true;Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.ComboBox;}
 public void Reset(){SelectedIndex=-1;items.Clear();Invalidate();}
 string Display(object o)=>Format?.Invoke(o)??o.ToString()??"";
 protected override void OnPaint(PaintEventArgs e){
  e.Graphics.Clear(Parent?.BackColor??Theme.Background);
  NativeLook.Draw(e.Graphics,new Rectangle(0,0,Width-1,Height-1),Enabled?Theme.Field:Theme.Surface,Focused&&Enabled?Theme.Green:Theme.Border,6);
  string text=SelectedItem is object o?Display(o):Placeholder;
  TextRenderer.DrawText(e.Graphics,text,Font,new Rectangle(10,0,Math.Max(1,Width-36),Height),Enabled&&SelectedIndex>=0?Theme.Text:Theme.Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
  int x=Width-17,y=Height/2;using var pen=new Pen(Enabled?Theme.Muted:Theme.Border,1.7f);e.Graphics.DrawLines(pen,new[]{new Point(x-4,y-2),new Point(x,y+2),new Point(x+4,y-2)});
 }
 protected override void OnEnabledChanged(EventArgs e){base.OnEnabledChanged(e);Invalidate();}
 protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
 protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
 protected override bool IsInputKey(Keys k)=>(k&Keys.KeyCode) is Keys.Up or Keys.Down or Keys.Enter or Keys.Space||base.IsInputKey(k);
 protected override void OnKeyDown(KeyEventArgs e){base.OnKeyDown(e);if(!Enabled)return;if(e.KeyCode==Keys.Up){SelectedIndex=Math.Max(0,SelectedIndex-1);e.Handled=true;}else if(e.KeyCode==Keys.Down){SelectedIndex=Math.Min(items.Count-1,SelectedIndex+1);e.Handled=true;}else if(e.KeyCode is Keys.Enter or Keys.Space){OpenList();e.Handled=true;}}
 protected override void OnClick(EventArgs e){base.OnClick(e);Focus();OpenList();}
 void OpenList(){
  if(!Enabled||items.Count==0)return;
  var menu=new ContextMenuStrip{BackColor=Theme.Field,ForeColor=Theme.Text,ShowImageMargin=false,ShowCheckMargin=false,Font=Font,Renderer=new ToolStripProfessionalRenderer(new MenuColors())};
  for(int i=0;i<items.Count;i++){int k=i;var entry=new ToolStripMenuItem((i==SelectedIndex?"✓  ":"    ")+Display(items[i]).Replace("&","&&")){ForeColor=Theme.Text,BackColor=Theme.Field};entry.Click+=(_,_)=>SelectedIndex=k;menu.Items.Add(entry);}
  menu.Closed+=(_,_)=>menu.Dispose();menu.Show(this,new Point(0,Height));
 }
 sealed class MenuColors:ProfessionalColorTable{
  public override Color ToolStripDropDownBackground=>Theme.Field;
  public override Color MenuBorder=>Theme.Border;
  public override Color MenuItemBorder=>Theme.Border;
  public override Color MenuItemSelected=>Theme.DarkGreen;
  public override Color MenuItemSelectedGradientBegin=>Theme.DarkGreen;
  public override Color MenuItemSelectedGradientEnd=>Theme.DarkGreen;
  public override Color ImageMarginGradientBegin=>Theme.Field;
  public override Color ImageMarginGradientMiddle=>Theme.Field;
  public override Color ImageMarginGradientEnd=>Theme.Field;
 }
}
