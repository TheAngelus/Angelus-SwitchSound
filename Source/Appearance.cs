using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Angelus.SwitchSound {
    internal static class Theme {
        public static readonly Color Bg=Color.FromArgb(21,27,38), Surface=Color.FromArgb(31,39,54), Surface2=Color.FromArgb(41,52,70),
            Border=Color.FromArgb(57,70,89), Text=Color.FromArgb(239,244,251), Muted=Color.FromArgb(166,181,201),
            Accent=Color.FromArgb(74,145,237), Selected=Color.FromArgb(48,72,103), Success=Color.FromArgb(110,225,171),
            Warning=Color.FromArgb(249,194,111);
        public static Button Button(string text,bool primary) {
            Button b=new Button { Text=text,AutoSize=true,MinimumSize=new Size(84,34),Height=36,Padding=new Padding(8,0,8,0),Margin=new Padding(0,0,8,0),
                FlatStyle=FlatStyle.Flat,UseVisualStyleBackColor=false,BackColor=primary?Color.FromArgb(40,105,192):Surface2,ForeColor=Text,Cursor=Cursors.Hand };
            b.FlatAppearance.BorderSize=0;
            b.FlatAppearance.MouseOverBackColor=primary?Color.FromArgb(49,121,215):Selected;
            b.FlatAppearance.MouseDownBackColor=Selected;
            return b;
        }
        public static Label Label(string text,bool muted) {
            return new Label { Text=text,ForeColor=muted?Muted:Text,BackColor=Color.Transparent,Dock=DockStyle.Fill,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft };
        }
        public static TextBox TextField(string value) {
            return new TextBox { Text=value??"",BackColor=Surface,ForeColor=Text,BorderStyle=BorderStyle.FixedSingle,Dock=DockStyle.Fill };
        }
        public static ComboBox Drop() {
            ComboBox c=new ComboBox { Dock=DockStyle.Fill,DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,
                BackColor=Surface,ForeColor=Text,DropDownWidth=600,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=27 };
            c.DrawItem+=(s,e)=>{
                if(e.Index<0) return;
                Color bg=(e.State&DrawItemState.Selected)!=0?Selected:Surface;
                using(SolidBrush b=new SolidBrush(bg)) e.Graphics.FillRectangle(b,e.Bounds);
                TextRenderer.DrawText(e.Graphics,Convert.ToString(c.Items[e.Index]),c.Font,e.Bounds,Text,
                    TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
                e.DrawFocusRectangle();
            };
            return c;
        }
        public static GraphicsPath Round(RectangleF r,float radius) {
            GraphicsPath p=new GraphicsPath();
            float d=2*radius;
            p.AddArc(r.X,r.Y,d,d,180,90); p.AddArc(r.Right-d,r.Y,d,d,270,90);
            p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90); p.AddArc(r.X,r.Bottom-d,d,d,90,90); p.CloseFigure();
            return p;
        }
    }

    internal sealed class DarkMenuColors : ProfessionalColorTable {
        public DarkMenuColors() { UseSystemColors=false; }
        public override Color ToolStripDropDownBackground { get { return Theme.Surface; } }
        public override Color ImageMarginGradientBegin { get { return Theme.Surface; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.Surface; } }
        public override Color ImageMarginGradientEnd { get { return Theme.Surface; } }
        public override Color MenuBorder { get { return Theme.Border; } }
        public override Color MenuItemSelected { get { return Theme.Selected; } }
        public override Color MenuItemBorder { get { return Theme.Selected; } }
        public override Color MenuItemSelectedGradientBegin { get { return Theme.Selected; } }
        public override Color MenuItemSelectedGradientEnd { get { return Theme.Selected; } }
        public override Color CheckBackground { get { return Theme.Surface2; } }
        public override Color CheckSelectedBackground { get { return Theme.Selected; } }
        public override Color CheckPressedBackground { get { return Theme.Selected; } }
        public override Color SeparatorDark { get { return Theme.Border; } }
        public override Color SeparatorLight { get { return Theme.Border; } }
    }
    internal sealed class DarkMenuRenderer : ToolStripProfessionalRenderer {
        public DarkMenuRenderer():base(new DarkMenuColors()) { RoundedEdges=false; }
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e) {
            if(!e.Item.Selected || !e.Item.Enabled) return;
            Rectangle r=new Rectangle(2,1,e.Item.Width-4,e.Item.Height-2);
            if(r.Width<12 || r.Height<12) return;
            using(GraphicsPath p=Theme.Round(r,6))
            using(SolidBrush b=new SolidBrush(Theme.Selected)) {
                e.Graphics.SmoothingMode=SmoothingMode.AntiAlias; e.Graphics.FillPath(b,p);
            }
        }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) {
            e.TextColor=e.Item.Enabled?e.Item.ForeColor:Theme.Muted;
            base.OnRenderItemText(e);
        }
    }

    internal static class IconArt {
        public static readonly string[] Keys={"default","speakers","headset","broadcast","microphone","monitor","gamepad","music","phone","bluetooth","surround","studio"};
        public static readonly string[] Labels={"Audio","Haut-parleurs","Casque","Diffusion","Microphone","Écran","Jeu","Musique","Téléphone","Bluetooth","Surround","Studio"};
        public static readonly string[] Palette={"#64748B","#16966B","#397DDE","#8558C8","#2AA9BD","#DB5367","#E58A33","#E0B52F","#E958A8","#E8EDF4","#202A3A"};
        public static string Key(string value) { return Array.IndexOf(Keys,value)>=0?value:"default"; }
        public static Color DefaultColor(string icon) {
            switch(Key(icon)) {
                case "speakers":return Color.FromArgb(22,150,107);
                case "headset":return Color.FromArgb(57,125,222);
                case "broadcast":case "microphone":return Color.FromArgb(133,88,200);
                case "monitor":case "bluetooth":return Color.FromArgb(42,169,189);
                default:return Color.FromArgb(100,116,139);
            }
        }
        public static Color ParseColor(string value,string icon) {
            int rgb;
            if(value!=null && value.Length==7 && value[0]=='#' && Int32.TryParse(value.Substring(1),NumberStyles.HexNumber,CultureInfo.InvariantCulture,out rgb))
                return Color.FromArgb((rgb>>16)&255,(rgb>>8)&255,rgb&255);
            return DefaultColor(icon);
        }
        public static Color ColorFor(Profile p) { return p==null?DefaultColor("default"):ParseColor(p.IconColor,p.Icon); }
        public static string Hex(Color c) { return String.Format(CultureInfo.InvariantCulture,"#{0:X2}{1:X2}{2:X2}",c.R,c.G,c.B); }
        public static Bitmap ForProfile(Profile p,int size) { return Render(p==null?"default":p.Icon,ColorFor(p),size); }
        public static Bitmap Render(string icon,Color color,int size) {
            Bitmap bmp=new Bitmap(size,size,PixelFormat.Format32bppArgb);
            using(Graphics g=Graphics.FromImage(bmp)) {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                g.ScaleTransform(size/64f,size/64f);
                using(GraphicsPath rounded=Theme.Round(new RectangleF(2,2,60,60),15))
                using(SolidBrush bg=new SolidBrush(color))
                using(Pen border=new Pen(Color.FromArgb(125,255,255,255),1.6f)) {
                    g.FillPath(bg,rounded); g.DrawPath(border,rounded);
                }
                double luminance=(color.R*0.299+color.G*0.587+color.B*0.114);
                Color ink=luminance>165?Color.FromArgb(20,29,43):Color.White;
                using(Pen p=new Pen(ink,4.2f))
                using(SolidBrush fill=new SolidBrush(ink)) {
                    p.StartCap=LineCap.Round; p.EndCap=LineCap.Round; p.LineJoin=LineJoin.Round;
                    Draw(g,p,fill,Key(icon));
                }
            }
            return bmp;
        }
        static void Draw(Graphics g,Pen p,SolidBrush b,string icon) {
            switch(icon) {
                case "speakers":
                    g.FillPolygon(b,new[]{new Point(13,25),new Point(22,25),new Point(32,16),new Point(32,48),new Point(22,39),new Point(13,39)});
                    g.DrawArc(p,27,22,18,20,-65,130); g.DrawArc(p,28,14,27,36,-60,120); break;
                case "headset":
                    g.DrawArc(p,14,13,36,39,180,180);
                    g.FillRectangle(b,13,31,9,16); g.FillRectangle(b,42,31,9,16);
                    g.DrawLine(p,50,45,43,51); g.DrawLine(p,43,51,34,51); break;
                case "microphone":case "broadcast":
                    using(GraphicsPath capsule=Theme.Round(new RectangleF(25,11,14,27),7)) g.FillPath(b,capsule);
                    g.DrawArc(p,20,20,24,25,0,180); g.DrawLine(p,32,45,32,52); g.DrawLine(p,25,52,39,52);
                    if(icon=="broadcast") { g.DrawArc(p,5,14,20,26,125,110); g.DrawArc(p,39,14,20,26,-55,110); } break;
                case "monitor":
                    g.DrawRectangle(p,12,16,40,28); g.DrawLine(p,32,44,32,51); g.DrawLine(p,23,51,41,51); break;
                case "gamepad":
                    using(GraphicsPath r=Theme.Round(new RectangleF(10,21,44,24),11)) g.DrawPath(p,r);
                    g.DrawLine(p,17,33,29,33); g.DrawLine(p,23,27,23,39);
                    g.FillEllipse(b,37,29,5,5); g.FillEllipse(b,44,35,5,5); break;
                case "music":
                    g.DrawLine(p,28,43,28,17); g.DrawLine(p,28,17,47,12); g.DrawLine(p,47,12,47,38);
                    g.FillEllipse(b,16,39,14,10); g.FillEllipse(b,35,34,14,10); break;
                case "phone":
                    using(GraphicsPath r=Theme.Round(new RectangleF(20,10,24,44),5)) g.DrawPath(p,r);
                    g.DrawLine(p,28,47,36,47); break;
                case "bluetooth":
                    g.DrawLines(p,new[]{new Point(23,18),new Point(44,40),new Point(32,51),new Point(32,13),new Point(44,24),new Point(23,46)}); break;
                case "surround":
                    g.DrawEllipse(p,14,14,36,36); g.DrawEllipse(p,23,23,18,18); g.FillEllipse(b,29,29,6,6); break;
                case "studio":
                    for(int i=0;i<3;i++) {
                        int x=18+14*i, y=new[]{25,39,19}[i];
                        g.DrawLine(p,x,14,x,50); g.FillRectangle(b,x-5,y-3,10,6);
                    } break;
                default:
                    int[] heights={13,28,39,22,13};
                    for(int i=0;i<5;i++) { int x=14+i*9,h=heights[i]; g.DrawLine(p,x,32-h/2,x,32+h/2); }
                    break;
            }
        }
        public static Icon Tray(Profile p) {
            using(Bitmap bitmap=ForProfile(p,32)) {
                IntPtr handle=bitmap.GetHicon();
                try { using(Icon borrowed=Icon.FromHandle(handle)) return (Icon)borrowed.Clone(); }
                finally { DestroyIcon(handle); }
            }
        }
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr hIcon);
    }
}
