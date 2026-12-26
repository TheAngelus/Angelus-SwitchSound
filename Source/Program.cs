using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Angelus SwitchSound")]
[assembly: AssemblyDescription("Gestion des profils audio Windows")]
[assembly: AssemblyProduct("Angelus SwitchSound")]
[assembly: AssemblyVersion("1.1.1.0")]
[assembly: AssemblyFileVersion("1.1.1.0")]

namespace Angelus.SwitchSound {
    internal static class Program {
        [STAThread] static void Main() {
            bool first;
            using(Mutex instance=new Mutex(true,@"Local\Angelus.SwitchSound.v1",out first)) {
                if(!first) { MessageBox.Show("SwitchSound est déjà actif près de l'horloge.","Angelus SwitchSound",MessageBoxButtons.OK,MessageBoxIcon.Information); return; }
                Log.Start();
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException+=(sender,e)=>{
                    Log.Error("Interface",e.Exception);
                    MessageBox.Show(e.Exception.Message+"\n\nConsultez SwitchSound.log.","Angelus SwitchSound",MessageBoxButtons.OK,MessageBoxIcon.Error);
                };
                AppDomain.CurrentDomain.UnhandledException+=(sender,e)=>{
                    Exception ex=e.ExceptionObject as Exception;
                    if(ex!=null) Log.Error("Exception non gérée",ex);
                    else Log.Error("Exception non gérée",Convert.ToString(e.ExceptionObject));
                };
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                try { Application.Run(new TrayApp(Settings.Load())); }
                catch(Exception ex) { Log.Error("Démarrage",ex); MessageBox.Show(ex.Message+"\n\nVérifiez que le dossier est accessible en écriture et que profiles.json est valide.","Angelus SwitchSound",MessageBoxButtons.OK,MessageBoxIcon.Error); }
            }
        }
    }

    internal static class Assets {
        public static Icon Get(string name) {
            if(name!="speakers" && name!="headset" && name!="broadcast") name="default";
            using(Stream stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Angelus."+name+".ico"))
                using(Icon icon=new Icon(stream)) return (Icon)icon.Clone();
        }
    }

    internal sealed class TrayApp : ApplicationContext {
        Settings settings;
        AudioState state;
        string readError, lastReadFailure, lastAudioDescription;
        readonly NotifyIcon tray;
        readonly ContextMenuStrip menu;
        readonly System.Windows.Forms.Timer timer;
        readonly Hotkeys keys;
        readonly ToastWindow toast;
        Icon trayArt;
        readonly Dictionary<int,Profile> shortcuts=new Dictionary<int,Profile>();
        SettingsForm settingWindow;
        bool switching;
        string activeIcon;

        public TrayApp(Settings initial) {
            settings=initial;
            trayArt=IconArt.Tray(null);
            menu=new ContextMenuStrip { ShowImageMargin=true, ShowCheckMargin=false, ShowItemToolTips=true, Font=new Font("Segoe UI",10),
                BackColor=Theme.Surface,ForeColor=Theme.Text,Renderer=new DarkMenuRenderer(),ImageScalingSize=new Size(27,27),Padding=new Padding(5) };
            menu.Opening+=(s,e)=>{ RefreshState(); BuildMenu(); };
            tray=new NotifyIcon { Icon=trayArt, Text="Angelus SwitchSound", ContextMenuStrip=menu, Visible=true };
            tray.MouseUp+=(s,e)=> { if(e.Button==MouseButtons.Left) menu.Show(Cursor.Position); };
            toast=new ToastWindow();
            keys=new Hotkeys();
            keys.Pressed+=id=>{ Profile p; if(shortcuts.TryGetValue(id,out p)) Switch(p); };
            timer=new System.Windows.Forms.Timer { Interval=3000 };
            timer.Tick+=(s,e)=>{ if(!switching) RefreshState(); };
            RefreshState();
            BuildMenu();
            RegisterKeys();
            timer.Start();
        }
        void RefreshState() {
            try {
                state=Audio.Read(); readError=null;
                if(lastReadFailure!=null) Log.Info("Core Audio","Lecture rétablie.");
                lastReadFailure=null;
                string description=Log.Describe(state);
                if(lastAudioDescription!=description) {
                    Log.Info("Core Audio",description);
                    lastAudioDescription=description;
                }
            } catch(Exception ex) {
                state=null; readError=ex.Message;
                string signature=ex.GetType().FullName+"|"+ex.HResult+"|"+ex.Message;
                if(lastReadFailure!=signature) Log.Error("Lecture Core Audio",ex);
                lastReadFailure=signature;
                lastAudioDescription=null;
            }
            Profile active=Active();
            string key=IconArt.Key(active==null?null:active.Icon)+"|"+IconArt.Hex(IconArt.ColorFor(active));
            if(key!=activeIcon) {
                Icon next=IconArt.Tray(active);
                tray.Icon=next;
                if(trayArt!=null) trayArt.Dispose();
                trayArt=next; activeIcon=key;
            }
            string status=state==null ? "Erreur audio" : active==null ? "Configuration libre" : active.Name;
            if(state!=null && active!=null && !state.MatchesAll(active)) status+=" *";
            string text=state==null?"SwitchSound : "+status:
                Short(status,21)+"\nS: "+Short(DeviceLabel(state.Name(0,1)),17)+"\nM: "+Short(DeviceLabel(state.Name(1,1)),17);
            tray.Text=text.Length>63?text.Substring(0,63):text;
        }
        static string Short(string value,int max) { return value.Length<=max?value:value.Substring(0,max-1)+"…"; }
        static string DeviceLabel(string value) {
            int open=value.LastIndexOf('(');
            return open>=0&&value.EndsWith(")")?value.Substring(open+1,value.Length-open-2):value;
        }
        Profile Active() {
            if(state==null) return null;
            return settings.Profiles.Find(p=>state.Matches(p));
        }
        static ToolStripMenuItem Item(string title,Action click) {
            ToolStripMenuItem item=new ToolStripMenuItem(title.Replace("&","&&")) { ForeColor=Theme.Text,Padding=new Padding(3,3,7,3) };
            item.Click+=(s,e)=>click(); return item;
        }
        static ToolStripLabel BoundedLabel(string text) {
            return new ToolStripLabel(Short(text,62)) { ToolTipText=text,ForeColor=Theme.Muted,Padding=new Padding(4,2,4,2) };
        }
        void ClearMenu() {
            while(menu.Items.Count>0) {
                ToolStripItem item=menu.Items[0]; menu.Items.RemoveAt(0);
                Image image=item.Image; item.Image=null; if(image!=null) image.Dispose();
                item.Dispose();
            }
        }
        void BuildMenu() {
            ClearMenu();
            Profile active=Active();
            string status=state==null?"Erreur de lecture audio":active==null?"Configuration personnalisée":"Actif : "+active.Name;
            ToolStripLabel header=new ToolStripLabel("Angelus SwitchSound") { Font=new Font("Segoe UI Semibold",12), ForeColor=Theme.Text,Padding=new Padding(4,5,4,2) };
            menu.Items.Add(header);
            ToolStripLabel stateLabel=BoundedLabel(status); stateLabel.ForeColor=active!=null?Theme.Success:Theme.Warning; menu.Items.Add(stateLabel);
            if(state!=null) {
                menu.Items.Add(BoundedLabel("Sortie : "+state.Name(0,1)));
                menu.Items.Add(BoundedLabel("Micro : "+state.Name(1,1)));
                if(active!=null && !state.MatchesAll(active)) menu.Items.Add(new ToolStripLabel("Rôles audio différents — réactiver le profil") { ForeColor=Theme.Warning });
            } else {
                menu.Items.Add(Item("Afficher le détail de l’erreur…",()=>{
                    MessageBox.Show(readError??"Erreur audio inconnue.","Diagnostic audio",MessageBoxButtons.OK,MessageBoxIcon.Error);
                }));
            }
            menu.Items.Add(new ToolStripSeparator());
            foreach(Profile p in settings.Profiles) {
                Profile profile=p;
                bool available=state!=null && state.Resolve(p.Output,0)!=null && state.Resolve(p.Input,1)!=null;
                bool selected=state!=null&&state.Matches(p);
                ToolStripMenuItem item=Item(Short(p.Name,40)+(selected?"  ✓":available?"":"  (indisponible)"),()=>Switch(profile));
                item.Image=IconArt.ForProfile(p,27);
                item.Enabled=available&&!switching;
                item.ForeColor=selected?Theme.Success:Theme.Text;
                item.ToolTipText=p.Name+" | "+p.Output.ToString()+" + "+p.Input.ToString();
                item.ShortcutKeyDisplayString=p.Hotkey??"";
                menu.Items.Add(item);
            }
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Item("Gérer les profils…",ShowSettings));
            ToolStripMenuItem run=Item("Démarrer avec Windows",ToggleStartup);
            try { if(Startup.Enabled) run.Text+="  ✓"; } catch { run.Enabled=false; }
            menu.Items.Add(run);
            menu.Items.Add(Item("Notifications visuelles"+(settings.NotificationsEnabled?"  ✓":""),ToggleNotifications));
            menu.Items.Add(Item("Paramètres audio Windows",()=>{
                try { System.Diagnostics.Process.Start("ms-settings:sound"); }
                catch(Exception ex) { Log.Error("Paramètres Windows",ex); MessageBox.Show(ex.Message); }
            }));
            menu.Items.Add(Item("Ouvrir le journal (log)",OpenLog));
            menu.Items.Add(Item("À propos…",ShowAbout));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Item("Quitter",ExitThread));
        }
        void ShowAbout() {
            using(AboutForm dialog=new AboutForm(OpenLog)) dialog.ShowDialog();
        }
        void OpenLog() {
            try {
                if(!File.Exists(Log.FilePath)) Log.Info("Journal","Ouverture demandée.");
                if(!File.Exists(Log.FilePath)) throw new IOException(Log.LastWriteError??"Le journal n'a pas pu être créé.");
                System.Diagnostics.Process.Start("notepad.exe","\""+Log.FilePath+"\"");
            } catch(Exception ex) {
                Log.Error("Ouverture du journal",ex);
                MessageBox.Show(ex.Message,"Journal SwitchSound",MessageBoxButtons.OK,MessageBoxIcon.Error);
            }
        }
        void ToggleNotifications() {
            bool? previous=settings.VisualNotifications;
            try {
                settings.VisualNotifications=!settings.NotificationsEnabled;
                settings.Save();
                if(!settings.NotificationsEnabled) toast.HideToast();
                Log.Info("Notifications",settings.NotificationsEnabled?"Visuelles activées":"Visuelles désactivées");
            } catch(Exception ex) {
                settings.VisualNotifications=previous;
                Log.Error("Notifications",ex); Warn(ex.Message);
            }
        }
        void ToggleStartup() {
            try { bool enabled=!Startup.Enabled; Startup.Set(enabled); Log.Info("Démarrage automatique",enabled?"Activé":"Désactivé"); }
            catch(Exception ex) { Log.Error("Démarrage automatique",ex); Warn(ex.Message); }
        }
        void ShowSettings() {
            if(settingWindow!=null && !settingWindow.IsDisposed) { settingWindow.Activate(); return; }
            bool paused=false;
            try {
                RefreshState();
                if(state==null) { Warn("Impossible de lire les périphériques : "+readError); return; }
                // Release our own global shortcuts while the editor captures keys.
                keys.Clear(); shortcuts.Clear(); paused=true;
                settingWindow=new SettingsForm(settings,state);
                if(settingWindow.ShowDialog()==DialogResult.OK) {
                    settingWindow.Result.Save(); settings=settingWindow.Result;
                    Log.Info("Profils",settings.Profiles.Count+" profil(s) enregistré(s).");
                    RefreshState();
                }
            } catch(Exception ex) { Log.Error("Gestion des profils",ex); MessageBox.Show(ex.Message,"Angelus SwitchSound",MessageBoxButtons.OK,MessageBoxIcon.Error); }
            finally {
                if(settingWindow!=null) { settingWindow.Dispose(); settingWindow=null; }
                if(paused) RegisterKeys();
            }
        }
        void Switch(Profile p) {
            if(switching || settingWindow!=null) return;
            switching=true;
            Log.Info("Commutation","Activation demandée : "+p.Name);
            try {
                Audio.Apply(p);
                for(int attempt=0;attempt<4;attempt++) {
                    Thread.Sleep(120); RefreshState();
                    if(state!=null&&state.MatchesAll(p)) break;
                }
                if(state==null || !state.MatchesAll(p)) Warn("Windows n'a pas confirmé tous les rôles. Vérifiez les périphériques actifs.",p);
                else {
                    Log.Info("Commutation","Profil confirmé pour les trois rôles : "+p.Name);
                    NotifySuccess(p);
                }
            } catch(Exception ex) {
                Log.Error("Commutation : "+p.Name,ex);
                RefreshState();
                Warn(ex.Message+"\nVérifiez l'état actuel dans le menu.",p);
            } finally { switching=false; }
        }
        void NotifySuccess(Profile p) {
            if(!settings.NotificationsEnabled) return;
            try { toast.ShowSuccess(p,state); }
            catch(Exception ex) {
                Log.Error("Notification visuelle",ex);
                tray.BalloonTipTitle=p.Name; tray.BalloonTipText="Sortie et microphone activés.";
                tray.BalloonTipIcon=ToolTipIcon.Info; tray.ShowBalloonTip(1800);
            }
        }
        void Warn(string message,Profile p=null) {
            Log.Warn("Notification",message);
            if(settings.NotificationsEnabled) {
                try { toast.ShowWarning(message,p); return; }
                catch(Exception ex) { Log.Error("Notification visuelle",ex); }
            }
            tray.BalloonTipTitle="Angelus SwitchSound";
            tray.BalloonTipText=message.Length>250?message.Substring(0,247)+"...":message;
            tray.BalloonTipIcon=ToolTipIcon.Warning; tray.ShowBalloonTip(5000);
        }
        void RegisterKeys() {
            keys.Clear(); shortcuts.Clear();
            List<string> failed=new List<string>();
            int id=1;
            foreach(Profile p in settings.Profiles) {
                if(String.IsNullOrEmpty(p.Hotkey)) continue;
                if(keys.Add(id,p.Hotkey)) shortcuts.Add(id,p);
                else failed.Add(p.Name+" ("+p.Hotkey+")");
                id++;
            }
            if(failed.Count>0) Warn("Raccourcis indisponibles : "+String.Join(", ",failed.ToArray()));
        }
        protected override void ExitThreadCore() {
            Log.Info("Application","Arrêt.");
            timer.Stop(); timer.Dispose(); keys.Dispose(); toast.Dispose();
            tray.Visible=false; tray.Dispose(); ClearMenu(); menu.Dispose();
            if(trayArt!=null) trayArt.Dispose();
            base.ExitThreadCore();
        }
    }

    internal sealed class Hotkeys : NativeWindow,IDisposable {
        readonly List<int> ids=new List<int>();
        public event Action<int> Pressed;
        public Hotkeys() { CreateHandle(new CreateParams { Caption="Angelus.SwitchSound.Hotkeys", Parent=new IntPtr(-3) }); }
        public bool Add(int id,string shortcut) {
            uint modifier,key;
            if(!ShortcutSpec.Parse(shortcut,out modifier,out key)) { Log.Warn("Raccourcis","Format invalide : "+shortcut); return false; }
            if(!RegisterHotKey(Handle,id,modifier|0x4000,key)) {
                Log.Warn("Raccourcis","Windows a refusé "+shortcut+" (code "+Marshal.GetLastWin32Error()+").");
                return false;
            }
            ids.Add(id); return true;
        }
        public void Clear() { foreach(int id in ids) UnregisterHotKey(Handle,id); ids.Clear(); }
        protected override void WndProc(ref Message m) {
            if(m.Msg==0x0312) { if(Pressed!=null) Pressed(m.WParam.ToInt32()); }
            else base.WndProc(ref m);
        }
        public void Dispose() { Clear(); DestroyHandle(); }
        [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint key);
        [DllImport("user32.dll",SetLastError=true)] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
    }
}
