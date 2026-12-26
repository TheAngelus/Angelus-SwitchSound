using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Angelus.SwitchSound {
    // A single, reusable, non-activating top-level window; independent of the taskbar.
    internal sealed class ToastWindow : Form {
        readonly System.Windows.Forms.Timer timer;
        readonly Stopwatch clock=new Stopwatch();
        readonly Font statusFont=new Font("Segoe UI Semibold",9);
        readonly Font titleFont=new Font("Segoe UI Semibold",15);
        readonly Font detailFont=new Font("Segoe UI",9.5f);
        Bitmap art;
        string status="",title="",line1="",line2="";
        Color accent=Theme.Success;
        bool warning;
        int duration;

        public ToastWindow() {
            FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false; TopMost=true;
            StartPosition=FormStartPosition.Manual; AutoScaleMode=AutoScaleMode.None;
            BackColor=Theme.Surface; ClientSize=new Size(424,126);
            SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
            using(GraphicsPath path=Theme.Round(new RectangleF(0,0,Width,Height),13)) Region=new Region(path);
            timer=new System.Windows.Forms.Timer { Interval=45 };
            timer.Tick+=(s,e)=>{
                if(clock.ElapsedMilliseconds>=duration) HideToast();
                else Invalidate();
            };
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams {
            get {
                CreateParams p=base.CreateParams;
                p.ExStyle|=0x08000000|0x00000080|0x00000008; // WS_EX_NOACTIVATE | TOOLWINDOW | TOPMOST
                return p;
            }
        }
        protected override void WndProc(ref Message m) {
            if(m.Msg==0x0021) { m.Result=new IntPtr(4); return; } // MA_NOACTIVATEANDEAT
            base.WndProc(ref m);
        }

        public void ShowSuccess(Profile p,AudioState state) {
            status="PROFIL ACTIVÉ"; title=p.Name; warning=false; accent=IconArt.ColorFor(p);
            line1="Sortie : "+state.Name(0,1); line2="Micro : "+state.Name(1,1);
            ShowToast(p,3000);
        }
        public void ShowWarning(string detail,Profile p) {
            status="ATTENTION"; title=p==null?"Angelus SwitchSound":p.Name; warning=true; accent=Theme.Warning;
            line1=detail??"Une erreur est survenue."; line2="Voir le journal SwitchSound pour le détail.";
            ShowToast(p,5000);
        }
        void ShowToast(Profile p,int milliseconds) {
            duration=milliseconds;
            if(art!=null) art.Dispose();
            art=IconArt.ForProfile(p,50);
            IntPtr foreground=GetForegroundWindow();
            Screen screen=foreground==IntPtr.Zero || foreground==Handle?Screen.FromPoint(Cursor.Position):Screen.FromHandle(foreground);
            Rectangle work=screen.WorkingArea;
            const int margin=18;
            int x=Math.Max(work.Left,work.Right-Width-margin);
            int y=Math.Max(work.Top,work.Bottom-Height-margin);
            Location=new Point(x,y);
            clock.Restart();
            if(!Visible) Show();
            // The placement remains topmost without activating the window.
            SetWindowPos(Handle,new IntPtr(-1),x,y,Width,Height,0x0010|0x0040); // SWP_NOACTIVATE | SWP_SHOWWINDOW
            timer.Stop(); timer.Start(); Invalidate();
        }

        public void HideToast() {
            timer.Stop(); clock.Stop();
            if(Visible) Hide();
        }
        protected override void OnPaint(PaintEventArgs e) {
            Graphics g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(GraphicsPath panel=Theme.Round(new RectangleF(0.7f,0.7f,Width-1.4f,Height-1.4f),13))
            using(SolidBrush bg=new SolidBrush(Theme.Surface))
            using(Pen border=new Pen(Theme.Border)) {
                g.FillPath(bg,panel); g.DrawPath(border,panel);
            }
            if(art!=null) g.DrawImage(art,new Rectangle(15,35,50,50));
            Color statusColor=warning?Theme.Warning:Theme.Success;
            DrawText(g,status,statusFont,statusColor,new Rectangle(81,11,Width-96,19));
            DrawText(g,title,titleFont,Theme.Text,new Rectangle(81,31,Width-96,30));
            DrawText(g,line1,detailFont,Theme.Muted,new Rectangle(81,63,Width-96,22));
            DrawText(g,line2,detailFont,Theme.Muted,new Rectangle(81,85,Width-96,22));
            double fraction=Math.Max(0.0,1.0-clock.Elapsed.TotalMilliseconds/Math.Max(1,duration));
            Rectangle track=new Rectangle(15,Height-10,Width-30,3);
            using(SolidBrush inactive=new SolidBrush(Theme.Border)) g.FillRectangle(inactive,track);
            using(SolidBrush active=new SolidBrush(accent)) g.FillRectangle(active,track.X,track.Y,(int)(track.Width*fraction),track.Height);
        }
        static void DrawText(Graphics g,string text,Font font,Color color,Rectangle bounds) {
            TextRenderer.DrawText(g,text??"",font,bounds,color,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|
                TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine);
        }
        protected override void Dispose(bool disposing) {
            if(disposing) {
                if(timer!=null) { timer.Stop(); timer.Dispose(); }
                if(art!=null) art.Dispose();
                statusFont.Dispose(); titleFont.Dispose(); detailFont.Dispose();
            }
            base.Dispose(disposing);
        }
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll",SetLastError=true)] static extern bool SetWindowPos(IntPtr hwnd,IntPtr insertAfter,int x,int y,int cx,int cy,uint flags);
    }

    // Fixed-size, owner-painted text button avoids the blank labels observed in
    // nested TableLayoutPanel controls in the previous Windows build.
    internal sealed class ShortcutActionButton : Button {
        bool hovering,pressed;
        public ShortcutActionButton(string text) {
            Text=text; AccessibleName=text; AutoSize=false; Dock=DockStyle.Fill;
            Margin=new Padding(3); Padding=new Padding(0); FlatStyle=FlatStyle.Flat;
            UseVisualStyleBackColor=false; BackColor=Theme.Surface2; ForeColor=Theme.Text;
            Font=new Font("Segoe UI Semibold",10); Cursor=Cursors.Hand;
            FlatAppearance.BorderSize=0;
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        }
        protected override void OnPaint(PaintEventArgs e) {
            e.Graphics.Clear(Parent==null?Theme.Surface:Parent.BackColor);
            Rectangle rect=new Rectangle(1,1,ClientSize.Width-2,ClientSize.Height-2);
            if(rect.Width<12||rect.Height<12) return;
            Color bg=pressed?Theme.Accent:hovering?Theme.Selected:Theme.Surface2;
            using(GraphicsPath path=Theme.Round(rect,5))
            using(SolidBrush fill=new SolidBrush(bg))
            using(Pen border=new Pen(Focused?Theme.Accent:Theme.Border)) {
                e.Graphics.SmoothingMode=SmoothingMode.AntiAlias; e.Graphics.FillPath(fill,path); e.Graphics.DrawPath(border,path);
            }
            TextRenderer.DrawText(e.Graphics,Text,Font,rect,Enabled?Theme.Text:Theme.Muted,
                TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
        }
        protected override void OnMouseEnter(EventArgs e) { hovering=true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovering=false; pressed=false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { pressed=true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed=false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void Dispose(bool disposing) { if(disposing) Font.Dispose(); base.Dispose(disposing); }
    }
}
