using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Interop;
namespace ChipFlow {
    // Reads only the installed library's device catalog. No JLINKARM_Open or target connection.
    public sealed class DevicePicker {
        [StructLayout(LayoutKind.Sequential)]
        struct DeviceHeader { public uint SizeOfStruct; public IntPtr Name; }
        [StructLayout(LayoutKind.Sequential)]
        struct Selection { public uint SizeOfStruct, CoreIndex; }
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int SelectDevice(IntPtr parent,uint flags,ref Selection info);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int ReadDevice(int index,ref DeviceHeader header);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl,CharSet=CharSet.Ansi)]
        delegate int LookupDevice([MarshalAs(UnmanagedType.LPStr)]string name);
        [DllImport("kernel32.dll",SetLastError=true,CharSet=CharSet.Unicode)]
        static extern IntPtr LoadLibraryEx(string file,IntPtr reserved,uint flags);
        [DllImport("kernel32.dll",SetLastError=true,CharSet=CharSet.Ansi,ExactSpelling=true)]
        static extern IntPtr GetProcAddress(IntPtr module,string proc);
        readonly SelectDevice select;
        readonly ReadDevice read;
        readonly LookupDevice lookup;
        readonly IntPtr module;
        static readonly Dictionary<string,DevicePicker> loaded=new Dictionary<string,DevicePicker>(StringComparer.OrdinalIgnoreCase);
        static Delegate Entry(IntPtr mod,string name,Type type){
            IntPtr fn=GetProcAddress(mod,"JLINKARM_DEVICE_"+name);
            if(fn==IntPtr.Zero)fn=GetProcAddress(mod,"JLINK_DEVICE_"+name);
            if(fn==IntPtr.Zero)throw new MissingMethodException(L.NoPicker);
            return Marshal.GetDelegateForFunctionPointer(fn,type);
        }
        DevicePicker(string file){
            module=LoadLibraryEx(file,IntPtr.Zero,0x100|0x1000);
            if(module==IntPtr.Zero)throw new Win32Exception(Marshal.GetLastWin32Error());
            select=(SelectDevice)Entry(module,"SelectDialog",typeof(SelectDevice));
            read=(ReadDevice)Entry(module,"GetInfo",typeof(ReadDevice));
            lookup=(LookupDevice)Entry(module,"GetIndex",typeof(LookupDevice));
        }
        public static DevicePicker For(string commander){
            if(!Commander.Executable(commander))throw new FileNotFoundException(L.MissingCommander);
            var path=Path.Combine(Path.GetDirectoryName(commander),Environment.Is64BitProcess?"JLink_x64.dll":"JLinkARM.dll");
            if(!File.Exists(path))throw new FileNotFoundException(L.MissingDll);
            DevicePicker api;
            if(!loaded.TryGetValue(path,out api))loaded[path]=api=new DevicePicker(path);
            return api;
        }
        public string NameAt(int index){
            if(index<0)return null;
            var header=new DeviceHeader{SizeOfStruct=(uint)Marshal.SizeOf(typeof(DeviceHeader))};
            int result=read(index,ref header);
            if(result<0 || header.Name==IntPtr.Zero)throw new InvalidDataException(L.MissingDeviceName);
            string name=Marshal.PtrToStringAnsi(header.Name);
            if(String.IsNullOrWhiteSpace(name) || !DeviceInfo.ValidOrEmpty(name))throw new InvalidDataException(L.BadDeviceName);
            return name;
        }
        public int IndexOf(string name){return lookup(name);}
        public string Pick(IntPtr owner){
            var info=new Selection{SizeOfStruct=(uint)Marshal.SizeOf(typeof(Selection))};
            ComponentDispatcher.PushModal();
            try{
                int index=select(owner,0,ref info);
                return NameAt(index);
            }finally{ComponentDispatcher.PopModal();}
        }
    }
}
