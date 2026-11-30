using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Web.Script.Serialization;

internal static class ProcessSampler
{
    [DllImport("kernel32.dll",SetLastError=true)]private static extern IntPtr OpenProcess(uint access,bool inherit,int processId);
    [DllImport("kernel32.dll")]private static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll",SetLastError=true)]private static extern bool GetProcessTimes(IntPtr handle,out long create,out long exit,out long kernel,out long user);
    [DllImport("user32.dll")]private static extern bool ShowWindow(IntPtr window,int command);
    [DllImport("user32.dll")]private static extern uint GetGuiResources(IntPtr process,int flags);
    private static long Cpu(IntPtr handle){long c,e,k,u;if(!GetProcessTimes(handle,out c,out e,out k,out u))throw new Exception("GetProcessTimes "+Marshal.GetLastWin32Error());return k+u;}
    private static int Main(string[] args)
    {
        int id=int.Parse(args[0]),seconds=int.Parse(args[1]);bool minimize=args.Length>2&&args[2]=="--minimized";
        Process process=Process.GetProcessById(id);IntPtr window=process.MainWindowHandle,handle=OpenProcess(0x1000,false,id);
        if(handle==IntPtr.Zero)throw new Exception("OpenProcess "+Marshal.GetLastWin32Error());
        try
        {
            if(minimize)ShowWindow(window,6);Thread.Sleep(2000);
            long begin=Cpu(handle);Stopwatch clock=Stopwatch.StartNew();Thread.Sleep(seconds*1000);
            double elapsed=clock.Elapsed.TotalSeconds,cpuMs=(Cpu(handle)-begin)/10000.0;process.Refresh();
            Console.WriteLine(new JavaScriptSerializer().Serialize(new{ProcessId=id,Mode=minimize?"Production minimized":args.Length>2?args[2]:"Production window + preview",Seconds=elapsed,CpuMilliseconds=cpuMs,LogicalProcessors=Environment.ProcessorCount,CpuPercent=cpuMs/(elapsed*10*Environment.ProcessorCount),WorkingSetMB=process.WorkingSet64/1048576.0,PrivateMB=process.PrivateMemorySize64/1048576.0,GdiObjects=GetGuiResources(process.Handle,0),UserObjects=GetGuiResources(process.Handle,1),VisibleMainWindow=process.MainWindowHandle!=IntPtr.Zero}));return 0;
        }
        finally{if(minimize)ShowWindow(window,9);CloseHandle(handle);process.Dispose();}
    }
}
