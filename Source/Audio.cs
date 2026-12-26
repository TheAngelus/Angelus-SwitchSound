using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace Angelus.SwitchSound {
    internal sealed class Device {
        public string Id, Name;
        public int Flow;
        public override string ToString() { return Name; }
    }

    internal sealed class AudioState {
        public readonly List<Device> Devices = new List<Device>();
        public readonly string[,] Defaults = new string[2,3];
        public Device Find(string id) { return Devices.Find(d => String.Equals(d.Id,id,StringComparison.OrdinalIgnoreCase)); }
        public string Name(int flow, int role) { Device d=Find(Defaults[flow,role]); return d==null ? "Non disponible" : d.Name; }
        public bool IsDefault(Device d, int role) {
            return d!=null && String.Equals(d.Id,Defaults[d.Flow,role],StringComparison.OrdinalIgnoreCase);
        }
        public bool Matches(Profile p) {
            Device o=Resolve(p.Output,0), i=Resolve(p.Input,1);
            return IsDefault(o,1) && IsDefault(i,1);
        }
        public bool MatchesAll(Profile p) {
            Device o=Resolve(p.Output,0), i=Resolve(p.Input,1);
            for (int role=0;role<3;role++) if (!IsDefault(o,role)||!IsDefault(i,role)) return false;
            return true;
        }
        public Device Resolve(Selector s, int flow) {
            if(s==null) return null;
            if(!String.IsNullOrEmpty(s.Id)) {
                Device found=Devices.Find(d=>d.Flow==flow && String.Equals(d.Id,s.Id,StringComparison.OrdinalIgnoreCase));
                if(found!=null) return found;
            }
            if(String.IsNullOrWhiteSpace(s.Pattern)) return null;
            List<Device> matches=Devices.FindAll(d=>d.Flow==flow && Regex.IsMatch(d.Name,s.Pattern,RegexOptions.IgnoreCase,TimeSpan.FromMilliseconds(100)));
            return matches.Count==1 ? matches[0] : null;
        }
    }

    internal static class Audio {
        static readonly Guid EnumeratorClass = new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E");
        static readonly Guid PolicyClass = new Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9");
        static readonly PropertyKey FriendlyName = new PropertyKey { Format=new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), Id=14 };

        internal static AudioState Read() {
            IMMDeviceEnumerator en=null;
            AudioState state=new AudioState();
            try {
                en=(IMMDeviceEnumerator)Activator.CreateInstance(Type.GetTypeFromCLSID(EnumeratorClass,true));
                for(int flow=0;flow<2;flow++) {
                    IMMDeviceCollection list=null;
                    try {
                        Check(en.EnumAudioEndpoints(flow,1,out list),"EnumAudioEndpoints, flow="+flow);
                        uint count; Check(list.GetCount(out count),"IMMDeviceCollection.GetCount");
                        for(uint n=0;n<count;n++) {
                            IMMDevice raw=null;
                            try {
                                Check(list.Item(n,out raw),"IMMDeviceCollection.Item, index="+n);
                                string id; Check(raw.GetId(out id),"IMMDevice.GetId");
                                state.Devices.Add(new Device { Id=id, Name=ReadName(raw,id), Flow=flow });
                            } finally { Release(raw); }
                        }
                    } finally { Release(list); }
                    for(int role=0;role<3;role++) {
                        IMMDevice raw=null;
                        try {
                            if(en.GetDefaultAudioEndpoint(flow,role,out raw)>=0 && raw!=null) {
                                string id; if(raw.GetId(out id)>=0) state.Defaults[flow,role]=id;
                            }
                        } finally { Release(raw); }
                    }
                }
            } finally { Release(en); }
            state.Devices.Sort((a,b)=>StringComparer.CurrentCultureIgnoreCase.Compare(a.Name,b.Name));
            return state;
        }

        static string ReadName(IMMDevice device,string fallback) {
            IPropertyStore store=null;
            PropVariant value=new PropVariant();
            try {
                if(device.OpenPropertyStore(0,out store)<0 || store==null) return fallback;
                PropertyKey key=FriendlyName;
                if(store.GetValue(ref key,out value)<0 || value.Type!=31 || value.Value==IntPtr.Zero) return fallback;
                return Marshal.PtrToStringUni(value.Value) ?? fallback;
            } finally { PropVariantClear(ref value); Release(store); }
        }

        internal static void Apply(Profile p) {
            AudioState state=Read();
            Device output=state.Resolve(p.Output,0),input=state.Resolve(p.Input,1);
            if(output==null || input==null) throw new InvalidOperationException("Profil indisponible : vérifiez les deux périphériques. Aucun changement effectué.");
            IPolicyConfig policy=null;
            try {
                policy=(IPolicyConfig)Activator.CreateInstance(Type.GetTypeFromCLSID(PolicyClass,true));
                // A separate Core Audio role exists for console, multimedia and communications.
                for(int role=0;role<3;role++) {
                    Check(policy.SetDefaultEndpoint(output.Id,role),"Sortie : "+output.Name+", rôle="+role);
                    Check(policy.SetDefaultEndpoint(input.Id,role),"Micro : "+input.Name+", rôle="+role);
                }
            } finally { Release(policy); }
        }
        static void Check(int hr,string operation) {
            if(hr<0) throw new COMException(operation+" : "+Marshal.GetExceptionForHR(hr).Message,hr);
        }
        static void Release(object obj) { if(obj!=null && Marshal.IsComObject(obj)) Marshal.ReleaseComObject(obj); }
        [DllImport("ole32.dll")] static extern int PropVariantClear(ref PropVariant variant);
    }

    [StructLayout(LayoutKind.Sequential)] internal struct PropertyKey { public Guid Format; public uint Id; }
    [StructLayout(LayoutKind.Explicit,Size=24)] internal struct PropVariant {
        [FieldOffset(0)] public ushort Type;
        [FieldOffset(8)] public IntPtr Value;
    }
    [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDeviceEnumerator {
        [PreserveSig] int EnumAudioEndpoints(int flow,uint mask,out IMMDeviceCollection devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int flow,int role,out IMMDevice device);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id,out IMMDevice device);
        [PreserveSig] int RegisterEndpointNotificationCallback(IntPtr callback);
        [PreserveSig] int UnregisterEndpointNotificationCallback(IntPtr callback);
    }
    [ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDeviceCollection {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int Item(uint index,out IMMDevice device);
    }
    [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDevice {
        [PreserveSig] int Activate(ref Guid iid,uint clsctx,IntPtr activationParams,out IntPtr obj);
        [PreserveSig] int OpenPropertyStore(uint access,out IPropertyStore properties);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetState(out uint state);
    }
    [ComImport,Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IPropertyStore {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index,out PropertyKey key);
        [PreserveSig] int GetValue(ref PropertyKey key,out PropVariant value);
        [PreserveSig] int SetValue(ref PropertyKey key,ref PropVariant value);
        [PreserveSig] int Commit();
    }
    // Undocumented Windows PolicyConfig COM interface, retained for compatibility
    // with the Windows audio endpoint selection mechanism. Only method 13 is called.
    [ComImport,Guid("F8679F50-850A-41CF-9C72-430F290290C8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IPolicyConfig {
        [PreserveSig] int GetMixFormat();
        [PreserveSig] int GetDeviceFormat();
        [PreserveSig] int ResetDeviceFormat();
        [PreserveSig] int SetDeviceFormat();
        [PreserveSig] int GetProcessingPeriod();
        [PreserveSig] int SetProcessingPeriod();
        [PreserveSig] int GetShareMode();
        [PreserveSig] int SetShareMode();
        [PreserveSig] int GetPropertyValue();
        [PreserveSig] int SetPropertyValue();
        [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id,int role);
        [PreserveSig] int SetEndpointVisibility();
    }
}
