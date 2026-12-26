using System;
using System.IO;
using System.Text;
using System.Globalization;
using System.Reflection;

namespace Angelus.SwitchSound {
    internal static class Log {
        static readonly object Gate=new object();
        const long MaxBytes=1024*1024;
        public static string FilePath { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"SwitchSound.log"); } }
        public static string LastWriteError { get; private set; }

        public static void Info(string context,string message) { Write("INFO",context,message); }
        public static void Warn(string context,string message) { Write("WARN",context,message); }
        public static void Error(string context,Exception ex) {
            Write("ERROR",context,String.Format(CultureInfo.InvariantCulture,
                "HRESULT=0x{0:X8} | {1}",ex.HResult,ex.ToString()));
        }
        public static void Error(string context,string message) { Write("ERROR",context,message); }
        public static void Start() {
            Info("Application",String.Format(CultureInfo.InvariantCulture,
                "Démarrage v{0} | Windows {1} | .NET {2} | Processus {3} bits",
                Assembly.GetExecutingAssembly().GetName().Version,Environment.OSVersion.Version,
                Environment.Version,IntPtr.Size*8));
        }
        static void Write(string level,string context,string message) {
            lock(Gate) {
                try {
                    string path=FilePath;
                    if(File.Exists(path) && new FileInfo(path).Length>=MaxBytes) {
                        string backup=path+".1";
                        if(File.Exists(backup)) File.Delete(backup);
                        File.Move(path,backup);
                    }
                    string time=DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz",CultureInfo.InvariantCulture);
                    string line=time+" ["+level+"] ["+context+"] "+message+Environment.NewLine;
                    File.AppendAllText(path,line,new UTF8Encoding(false));
                    LastWriteError=null;
                } catch(Exception ex) {
                    // A read-only folder or a locked log must never stop audio switching.
                    LastWriteError=ex.Message;
                }
            }
        }
        public static string Describe(AudioState state) {
            if(state==null) return "État audio indisponible.";
            StringBuilder sb=new StringBuilder();
            string[] roles={"Console","Multimédia","Communications"};
            for(int role=0;role<3;role++) {
                if(role>0) sb.Append(" | ");
                sb.Append(roles[role]).Append(": sortie=").Append(state.Name(0,role))
                  .Append("; micro=").Append(state.Name(1,role));
            }
            sb.Append(" | Périphériques présents : ");
            foreach(Device d in state.Devices) sb.Append(d.Flow==0?"[Sortie] ":"[Micro] ").Append(d.Name).Append("; ");
            return sb.ToString();
        }
    }
}
