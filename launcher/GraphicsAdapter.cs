using System;
using System.Runtime.InteropServices;

// DXGI_ADAPTER_DESC1 and IDXGIFactory1 / IDXGIAdapter1 from the Windows SDK.
sealed record GraphicsAdapter(string Name,ulong MemoryMiB) {
    internal static readonly Lazy<GraphicsAdapter> Current=new(Detect);
    // A conservative starting point, not a benchmark. Leave Ultra opt-in.
    internal int Recommended=>MemoryMiB>=4096?2:MemoryMiB>=1536?1:0;
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Description {
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string Name;
        public uint Vendor,Device,Subsystem,Revision;
        public nuint DedicatedVideo,DedicatedSystem,Shared;
        public uint LuidLow,LuidHigh,Flags;
    }
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("dxgi.dll",ExactSpelling=true)]
    static extern int CreateDXGIFactory1(in Guid iid,out IntPtr factory);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate int Enumerate(IntPtr factory,uint index,out IntPtr adapter);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate int GetDescription(IntPtr adapter,out Description info);
    static T Method<T>(IntPtr obj,int slot) where T:Delegate =>
        Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(obj),slot*IntPtr.Size));
    static GraphicsAdapter Detect(){
        if(!OperatingSystem.IsWindows())return null;
        try{
            var iid=new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
            if(CreateDXGIFactory1(in iid,out var factory)<0)return null;
            try{
                var next=Method<Enumerate>(factory,12);
                GraphicsAdapter best=null;
                for(uint i=0;i<32 && next(factory,i,out var adapter)>=0;i++){
                    try{
                        if(Method<GetDescription>(adapter,10)(adapter,out var desc)<0 ||
                            (desc.Flags&3)!=0 || string.IsNullOrWhiteSpace(desc.Name))continue;
                        ulong mb=(ulong)desc.DedicatedVideo>>20;
                        if(best==null || mb>best.MemoryMiB)best=new(desc.Name.Trim(),mb);
                    }finally{Marshal.Release(adapter);}
                }
                return best;
            }finally{Marshal.Release(factory);}
        }catch(Exception e) when(e is DllNotFoundException or EntryPointNotFoundException or COMException or PlatformNotSupportedException){return null;}
    }
}
