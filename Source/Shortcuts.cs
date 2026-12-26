using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Angelus.SwitchSound {
    internal static class ShortcutSpec {
        public static bool Parse(string text,out uint mods,out uint key) {
            mods=0; key=0;
            if(String.IsNullOrWhiteSpace(text)) return false;
            string[] parts=text.Trim().Split('+');
            if(parts.Length<2) return false;
            for(int i=0;i<parts.Length-1;i++) {
                uint bit;
                switch(parts[i].Trim().ToUpperInvariant()) {
                    case "CTRL":case "CONTROL":bit=2;break;
                    case "ALT":bit=1;break;
                    case "MAJ":case "SHIFT":bit=4;break;
                    case "WIN":case "WINDOWS":bit=8;break;
                    default:return false;
                }
                if((mods&bit)!=0) return false;
                mods|=bit;
            }
            string last=parts[parts.Length-1].Trim();
            Keys k;
            if(last.Length==1 && last[0]>='0' && last[0]<='9') k=(Keys)last[0];
            else if(!Enum.TryParse<Keys>(last,true,out k)) return false;
            if(!Allowed(k)) return false;
            key=(uint)k;
            return mods!=0;
        }
        static bool Allowed(Keys k) {
            int v=(int)k;
            return (v>=0x41&&v<=0x5A)||(v>=0x30&&v<=0x39)||(v>=0x70&&v<=0x87)||(v>=0x60&&v<=0x6F)
                || k==Keys.Space||k==Keys.Left||k==Keys.Right||k==Keys.Up||k==Keys.Down||
                k==Keys.Home||k==Keys.End||k==Keys.PageUp||k==Keys.PageDown||k==Keys.Insert||k==Keys.Delete||
                k==Keys.Back||k==Keys.Enter||k==Keys.Tab||
                (v>=0xBA&&v<=0xC0)||(v>=0xDB&&v<=0xDE)||v==0xE2;
        }
        public static string Format(uint mods,uint key) {
            string s="";
            if((mods&2)!=0) s+="Ctrl+";
            if((mods&1)!=0) s+="Alt+";
            if((mods&4)!=0) s+="Maj+";
            if((mods&8)!=0) s+="Win+";
            return s+(key>=48&&key<=57?((char)key).ToString():((Keys)key).ToString());
        }
        public static string Normalize(string value) {
            uint mods,key;
            return Parse(value,out mods,out key)?Format(mods,key):null;
        }
        public static string Capture(Keys keyData) {
            Keys k=keyData&Keys.KeyCode;
            uint mods=0;
            if((keyData&Keys.Control)!=0) mods|=2;
            if((keyData&Keys.Alt)!=0) mods|=1;
            if((keyData&Keys.Shift)!=0) mods|=4;
            if(GetKeyState(0x5B)<0 || GetKeyState(0x5C)<0) mods|=8;
            return mods!=0&&Allowed(k)?Format(mods,(uint)k):null;
        }
        [DllImport("user32.dll")] static extern short GetKeyState(int key);
    }

    internal sealed class CaptureForm : Form {
        public string Shortcut { get; private set; }
        readonly Label hint;
        public CaptureForm() {
            Text="Capturer un raccourci"; Font=new Font("Segoe UI",10); BackColor=Theme.Bg; ForeColor=Theme.Text;
            FormBorderStyle=FormBorderStyle.FixedDialog; StartPosition=FormStartPosition.CenterParent;
            ShowInTaskbar=false; MaximizeBox=false; MinimizeBox=false; KeyPreview=true; ClientSize=new Size(420,156);
            TableLayoutPanel layout=new TableLayoutPanel { Dock=DockStyle.Fill,Padding=new Padding(16),RowCount=3,ColumnCount=1 };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute,35));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,39));
            Label title=Theme.Label("Appuie sur les touches du raccourci",false); title.Font=new Font("Segoe UI Semibold",13);
            layout.Controls.Add(title,0,0);
            hint=Theme.Label("Exemple : Ctrl + Alt + H. Échap pour annuler.",true); hint.AutoEllipsis=false;
            layout.Controls.Add(hint,0,1);
            Button cancel=Theme.Button("Annuler",false); cancel.DialogResult=DialogResult.Cancel; cancel.Anchor=AnchorStyles.Right;
            layout.Controls.Add(cancel,0,2); CancelButton=cancel; Controls.Add(layout);
        }
        bool AcceptKey(Keys keyData) {
            string captured=ShortcutSpec.Capture(keyData);
            if(captured!=null) { Shortcut=captured; DialogResult=DialogResult.OK; Close(); return true; }
            Keys k=keyData&Keys.KeyCode;
            if(k!=Keys.Escape && k!=Keys.Tab) {
                hint.Text="Maintiens Ctrl, Alt, Maj ou Win et appuie sur une autre touche.";
                return true;
            }
            return false;
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys keyData) {
            return AcceptKey(keyData)||base.ProcessCmdKey(ref msg,keyData);
        }
        protected override void OnKeyDown(KeyEventArgs e) {
            if(AcceptKey(e.KeyData)) { e.Handled=true; e.SuppressKeyPress=true; }
            else base.OnKeyDown(e);
        }
    }
}
