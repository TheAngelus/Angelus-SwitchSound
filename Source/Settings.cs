using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Angelus.SwitchSound {
    [DataContract] internal sealed class Selector {
        [DataMember] public string Id;
        [DataMember] public string Pattern;
        [DataMember] public string Label;
        public Selector Copy() { return new Selector { Id=Id,Pattern=Pattern,Label=Label }; }
        public static Selector From(Device d) { return new Selector { Id=d.Id,Pattern="^"+Regex.Escape(d.Name)+"$",Label=d.Name }; }
        public override string ToString() { return Label ?? Pattern ?? "(non configuré)"; }
    }
    [DataContract] internal sealed class Profile {
        [DataMember] public string Name;
        [DataMember] public Selector Output, Input;
        [DataMember] public string Icon;
        [DataMember(EmitDefaultValue=false)] public string IconColor;
        [DataMember] public string Hotkey;
        public Profile Copy() { return new Profile { Name=Name,Output=Output.Copy(),Input=Input.Copy(),Icon=Icon,IconColor=IconColor,Hotkey=Hotkey }; }
    }
    [DataContract] internal sealed class Settings {
        [DataMember] public List<Profile> Profiles;
        [DataMember(EmitDefaultValue=false)] public bool? VisualNotifications;
        public bool NotificationsEnabled { get { return VisualNotifications!=false; } }
        public static string FilePath { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"profiles.json"); } }
        public static Settings New() {
            return new Settings { Profiles=new List<Profile> {
                new Profile { Name="Haut-parleurs", Icon="speakers",Hotkey="",Output=new Selector { Pattern=@"^(Haut[- ]parleurs|Speakers)\s*\(\s*High Definition Audio Device\s*\)$",Label="Haut-parleurs (High Definition Audio Device)" },Input=new Selector { Pattern=@"\bQ9-1\b",Label="Microphone (Q9-1)" } },
                new Profile { Name="Casque OW810",Icon="headset",Hotkey="",Output=new Selector { Pattern=@"\bOW810\b",Label="Haut-parleurs (OW810)" },Input=new Selector { Pattern=@"\bOW810\b",Label="Microphone (OW810)" } },
                new Profile { Name="NVIDIA Broadcast",Icon="broadcast",Hotkey="",Output=new Selector { Pattern=@"\bNVIDIA Broadcast\b",Label="Speakers (NVIDIA Broadcast)" },Input=new Selector { Pattern=@"\bNVIDIA Broadcast\b",Label="Microphone (NVIDIA Broadcast)" } }
            } };
        }
        public Settings Copy() { return new Settings { Profiles=Profiles.ConvertAll(p=>p.Copy()),VisualNotifications=VisualNotifications }; }
        static DataContractJsonSerializer Serializer() { return new DataContractJsonSerializer(typeof(Settings)); }
        public static Settings Load() {
            if(!File.Exists(FilePath)) {
                Settings defaults=New(); defaults.Save(); return defaults;
            }
            using(FileStream f=File.OpenRead(FilePath)) {
                Settings s=(Settings)Serializer().ReadObject(f);
                if(s==null || s.Profiles==null) throw new InvalidDataException("Le fichier profiles.json est invalide.");
                foreach(Profile p in s.Profiles) {
                    if(p==null || String.IsNullOrWhiteSpace(p.Name) || p.Output==null || p.Input==null) throw new InvalidDataException("Profil incomplet dans profiles.json.");
                    foreach(Selector selector in new[]{p.Output,p.Input}) if(!String.IsNullOrWhiteSpace(selector.Pattern)) new Regex(selector.Pattern,RegexOptions.IgnoreCase,TimeSpan.FromMilliseconds(100));
                }
                return s;
            }
        }
        public void Save() {
            string temp=FilePath+".tmp";
            try {
                using(FileStream f=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None)) {
                    Serializer().WriteObject(f,this); f.Flush(true);
                }
                if(File.Exists(FilePath)) File.Replace(temp,FilePath,null);
                else File.Move(temp,FilePath);
            } finally { if(File.Exists(temp)) File.Delete(temp); }
        }
    }

    internal static class Startup {
        const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
        const string ValueName="AngelusSwitchSound";
        public static bool Enabled {
            get {
                using(RegistryKey k=Registry.CurrentUser.OpenSubKey(RunKey,false))
                    return k!=null && String.Equals(k.GetValue(ValueName) as string,Command,StringComparison.OrdinalIgnoreCase);
            }
        }
        static string Command { get { return "\""+System.Windows.Forms.Application.ExecutablePath+"\""; } }
        public static void Set(bool value) {
            using(RegistryKey k=Registry.CurrentUser.CreateSubKey(RunKey)) {
                if(value) k.SetValue(ValueName,Command,RegistryValueKind.String);
                else k.DeleteValue(ValueName,false);
            }
        }
    }
}
