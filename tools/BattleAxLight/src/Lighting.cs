using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Campbell.BattleAxLight
{
    // Single Colorful NVIDIA GPU, identified by the known 5501 protocol. No fan/clock SDK.
    internal static class Lighting
    {
        private const uint NvidiaVendor = 0x10DE, ColorfulSubsystemVendor = 0x7377;
        private static readonly byte[] IdentityRequest = { 0xAA, 0xEF, 0x81, 0x02, 0x1C, 0x02 };

        static Lighting()
        {
            if (IntPtr.Size != 8) throw new InvalidOperationException("需要 64 位进程。");
        }

        [StructLayout(LayoutKind.Explicit, Size = 64)]
        private struct I2cInfo
        {
            [FieldOffset(0)] public uint Version;
            [FieldOffset(4)] public uint DisplayMask;
            [FieldOffset(8)] public byte IsDdcPort;
            [FieldOffset(9)] public byte Address;
            [FieldOffset(16)] public IntPtr RegisterAddress;
            [FieldOffset(24)] public uint RegisterSize;
            [FieldOffset(32)] public IntPtr Data;
            [FieldOffset(40)] public uint DataSize;
            [FieldOffset(44)] public uint Speed;
            [FieldOffset(48)] public uint SpeedKhz;
            [FieldOffset(52)] public byte Port;
            [FieldOffset(56)] public uint IsPortSet;
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr Query(uint id);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int Simple();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int Enumerate(IntPtr handles, out uint count);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int Pci(IntPtr gpu, out uint device, out uint subsystem, out uint revision, out uint extDevice);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Ansi)] private delegate int Name(IntPtr gpu, StringBuilder text);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int Transfer(IntPtr gpu, ref I2cInfo info, ref uint unknown);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern IntPtr LoadLibraryExW(string path, IntPtr reserved, uint flags);
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, ExactSpelling = true)] private static extern IntPtr GetProcAddress(IntPtr library, string name);
        [DllImport("kernel32.dll")] private static extern bool FreeLibrary(IntPtr library);

        internal sealed class Result
        {
            public string Time = DateTimeOffset.Now.ToString("o");
            public string Stage;
            public bool TransmissionAccepted;
            public string GpuName, DeviceId, SubsystemId, ControllerId, IdentityResponse, ColorPacket, Error;
            public string RequestedColor;
            public int RequestedBrightness, IdentityRequests, ColorWrites;
            public int IdentityWriteStatus = int.MinValue, IdentityReadStatus = int.MinValue, ColorWriteStatus = int.MinValue, UnloadStatus = int.MinValue;
            public bool FanOrClockApiUsed = false;
            internal Result Copy() { return (Result)MemberwiseClone(); }
        }

        private static Delegate Resolve(Query query, uint id, Type type)
        {
            IntPtr p = query(id);
            if (p == IntPtr.Zero) throw new InvalidOperationException("NVAPI 接口不可用：" + id.ToString("X8"));
            return Marshal.GetDelegateForFunctionPointer(p, type);
        }

        private static I2cInfo Info(IntPtr data, uint size)
        {
            return new I2cInfo { Version = 0x30040, Address = 0xC2, Data = data, DataSize = size, Speed = 0xFFFF, Port = 1, IsPortSet = 1 };
        }

        private static bool IsExactController(byte[] data)
        {
            if (data.Length < 8 || data[0] != 0xAA || data[1] != 0xEF || data[2] != 0x81 || data[3] != 0x02) return false;
            int sum = 0;
            for (int i = 0; i < 6; i++) sum += data[i];
            return (sum & 0xFFFF) == (data[6] | (data[7] << 8)) && data[4] == 0x01 && data[5] == 0x55;
        }

        private static void RequireSingleGpu(uint count)
        {if(count!=1)throw new InvalidOperationException(count==0?"未检测到 NVIDIA 显卡。":"当前仅支持单张 NVIDIA 显卡，不支持多卡。");}

        private static bool IsColorfulNvidia(uint device,uint subsystem)
        {return (device&0xffff)==NvidiaVendor&&(subsystem&0xffff)==ColorfulSubsystemVendor;}

        internal static byte[] ColorFrame(byte red, byte green, byte blue, int brightness)
        {
            byte[] frame = { 0xAA, 0xEF, 0x12, 0x03, 0x01, 0, 0, 0, 0, 0, 0 };
            FillColorFrame(frame, red, green, blue, brightness);
            return frame;
        }

        private static void FillColorFrame(byte[] frame, byte red, byte green, byte blue, int brightness)
        {
            if (brightness < 0 || brightness > 100) throw new ArgumentOutOfRangeException("brightness");
            frame[5] = (byte)((brightness * 255 + 50) / 100);
            frame[6] = red; frame[7] = green; frame[8] = blue;
            int sum = 0;
            for (int i = 0; i < 9; i++) sum += frame[i];
            frame[9] = (byte)(sum & 0xFF);
            frame[10] = (byte)(sum >> 8);
        }

        internal static void SelfTest()
        {
            if (IntPtr.Size != 8 || Marshal.SizeOf(typeof(I2cInfo)) != 64) throw new InvalidOperationException("需要 64 位进程。");
            string[] fields = { "Version", "DisplayMask", "IsDdcPort", "Address", "RegisterAddress", "RegisterSize", "Data", "DataSize", "Speed", "SpeedKhz", "Port", "IsPortSet" };
            int[] offsets = { 0, 4, 8, 9, 16, 24, 32, 40, 44, 48, 52, 56 };
            for (int i = 0; i < fields.Length; i++)
                if (Marshal.OffsetOf(typeof(I2cInfo), fields[i]).ToInt32() != offsets[i]) throw new InvalidOperationException("I2C 布局错误。");
            RequireSingleGpu(1);
            foreach(uint count in new uint[]{0,2,64})
            {bool blocked=false;try{RequireSingleGpu(count);}catch(InvalidOperationException){blocked=true;}if(!blocked)throw new InvalidOperationException("非单卡配置被接受。");}
            // Synthetic IDs prove that vendor detection is independent of a particular SKU.
            if(!IsColorfulNvidia(0x2D0510DE,0x21007377)||!IsColorfulNvidia(0x999910DE,0xABCD7377))throw new InvalidOperationException("七彩虹 NVIDIA 识别仍限定具体型号。");
            if(IsColorfulNvidia(0x999910DE,0xABCD1043)||IsColorfulNvidia(0x99991002,0xABCD7377)||IsColorfulNvidia(0x99998086,0xABCD7377))throw new InvalidOperationException("非目标厂商被接受。");
            byte[] fixture = { 0xAA, 0xEF, 0x81, 0x02, 0x01, 0x55, 0x72, 0x02 };
            if (!IsExactController(fixture)) throw new InvalidOperationException("合法身份回复被拒绝。");
            fixture[6] ^= 1;
            if (IsExactController(fixture)) throw new InvalidOperationException("损坏校验和被接受。");
            fixture = new byte[] { 0xAA, 0xEF, 0x81, 0x02, 0x02, 0x55, 0x73, 0x02 };
            if (IsExactController(fixture)) throw new InvalidOperationException("非目标控制器被接受。");
            if (Hex(ColorFrame(255, 255, 255, 100)) != "AA EF 12 03 01 FF FF FF FF AB 05") throw new InvalidOperationException("白色报文错误。");
            if (Hex(ColorFrame(255, 0, 0, 100)) != "AA EF 12 03 01 FF FF 00 00 AD 03") throw new InvalidOperationException("红色报文错误。");
            if (ColorFrame(1, 2, 3, 0)[5] != 0 || ColorFrame(1, 2, 3, 50)[5] != 128) throw new InvalidOperationException("亮度转换错误。");
            bool rejected = false;
            try { ColorFrame(0, 0, 0, 101); } catch (ArgumentOutOfRangeException) { rejected = true; }
            if (!rejected) throw new InvalidOperationException("非法亮度被接受。");
        }

        private static string Hex(byte[] data) { return BitConverter.ToString(data).Replace('-', ' '); }

        internal static Result Apply(Settings settings)
        {
            settings.Validate();
            Result result = new Result { RequestedColor = settings.Color, RequestedBrightness = settings.Brightness };
            try
            {
                using (Session session = new Session(result))
                {
                    byte red, green, blue;
                    Settings.ParseColor(settings.Color, out red, out green, out blue);
                    session.SendColor(red, green, blue, settings.Brightness);
                    session.CaptureResult();
                }
            }
            catch (Exception ex) { result.Error = ex.Message; result.TransmissionAccepted = false; }
            return result;
        }

        // A preview keeps this checked session open; one-shot Apply disposes it immediately.
        internal static Session OpenSession() { return new Session(new Result()); }

        internal sealed class Session : IDisposable
        {
            internal readonly Result Status;
            private readonly int ownerThread = Thread.CurrentThread.ManagedThreadId;
            private Mutex mutex;
            private bool locked, initialized, disposed, faulted;
            private IntPtr library, handles, buffer, target;
            private Simple unload;
            private Transfer write;
            private readonly byte[] frame = { 0xAA, 0xEF, 0x12, 0x03, 0x01, 0, 0, 0, 0, 0, 0 };

            internal Session(Result result)
            {
                Status = result;
                try
                {
                    result.Stage = "acquire-lock";
                    mutex = new Mutex(false, @"Local\CampbellBattleAxLight.Hardware");
                    try { locked = mutex.WaitOne(0); } catch (AbandonedMutexException) { locked = true; }
                    if (!locked) throw new InvalidOperationException("另一个灯光设置正在应用，请稍后再试。");
                    result.Stage = "load-system-nvapi";
                    library = LoadLibraryExW(Path.Combine(Environment.SystemDirectory, "nvapi64.dll"), IntPtr.Zero, 0x800);
                    if (library == IntPtr.Zero) throw new InvalidOperationException("无法加载 NVIDIA 驱动接口：" + Marshal.GetLastWin32Error());
                    IntPtr address = GetProcAddress(library, "nvapi_QueryInterface");
                    if (address == IntPtr.Zero) throw new InvalidOperationException("NVAPI 入口不可用。");
                    Query query = (Query)Marshal.GetDelegateForFunctionPointer(address, typeof(Query));
                    Simple initialize = (Simple)Resolve(query, 0x0150E828, typeof(Simple));
                    unload = (Simple)Resolve(query, 0xD22BDD7E, typeof(Simple));
                    int status = initialize();
                    if (status != 0) throw new InvalidOperationException("NVAPI 初始化失败：" + status);
                    initialized = true;
                    result.Stage = "identify-single-gpu";
                    Enumerate enumerate = (Enumerate)Resolve(query, 0xE5AC921F, typeof(Enumerate));
                    Pci pci = (Pci)Resolve(query, 0x2DDFB66E, typeof(Pci));
                    Name name = (Name)Resolve(query, 0xCEEE8E9F, typeof(Name));
                    handles = Marshal.AllocHGlobal(64 * IntPtr.Size);
                    for (int i = 0; i < 64; i++) Marshal.WriteIntPtr(handles, i * IntPtr.Size, IntPtr.Zero);
                    uint count;
                    status = enumerate(handles, out count);
                    if (status != 0 || count > 64) throw new InvalidOperationException("无法枚举显卡：" + status);
                    RequireSingleGpu(count);
                    target = Marshal.ReadIntPtr(handles);
                    if(target==IntPtr.Zero)throw new InvalidOperationException("显卡句柄无效，已停止。");
                    uint device, subsystem, revision, extDevice;
                    status = pci(target, out device, out subsystem, out revision, out extDevice);
                    if (status != 0) throw new InvalidOperationException("无法读取显卡厂商信息：" + status);
                    result.DeviceId = device.ToString("X8");
                    result.SubsystemId = subsystem.ToString("X8");
                    if(!IsColorfulNvidia(device,subsystem))throw new InvalidOperationException("当前仅支持七彩虹 NVIDIA 显卡，未查询灯控。");
                    StringBuilder gpuName = new StringBuilder(64);
                    result.GpuName = name(target, gpuName)==0?gpuName.ToString():"七彩虹 NVIDIA 显卡";
                    write = (Transfer)Resolve(query, 0x283AC65A, typeof(Transfer));
                    Transfer read = (Transfer)Resolve(query, 0x4D7B0709, typeof(Transfer));
                    buffer = Marshal.AllocHGlobal(64);
                    Marshal.Copy(new byte[64], 0, buffer, 64);
                    Marshal.Copy(IdentityRequest, 0, buffer, IdentityRequest.Length);
                    I2cInfo info = Info(buffer, (uint)IdentityRequest.Length);
                    uint unknown = 0;
                    result.Stage = "identity-query";
                    result.IdentityRequests = 1;
                    result.IdentityWriteStatus = write(target, ref info, ref unknown);
                    if (result.IdentityWriteStatus != 0) throw new InvalidOperationException("灯控身份请求失败：" + result.IdentityWriteStatus);
                    Thread.Sleep(50);
                    Marshal.Copy(new byte[64], 0, buffer, 64);
                    info = Info(buffer, 64);
                    unknown = 0;
                    result.IdentityReadStatus = read(target, ref info, ref unknown);
                    if (result.IdentityReadStatus != 0 || info.DataSize < 8 || info.DataSize > 64 || info.Data != buffer) throw new InvalidOperationException("灯控身份读取失败：" + result.IdentityReadStatus);
                    byte[] reply = new byte[(int)info.DataSize];
                    Marshal.Copy(buffer, reply, 0, reply.Length);
                    result.IdentityResponse = Hex(reply);
                    if (!IsExactController(reply)) throw new InvalidOperationException("未匹配已知的5501灯控身份或回复校验错误，未发送颜色。");
                    result.ControllerId = "5501";
                    result.Stage = "session-ready";
                }
                catch (Exception ex)
                {
                    result.Error = ex.Message;
                    Dispose();
                    throw;
                }
            }

            internal void SendColor(byte red, byte green, byte blue, int brightness)
            {
                if (Thread.CurrentThread.ManagedThreadId != ownerThread) throw new InvalidOperationException("灯控会话必须在同一线程使用。");
                if (disposed || faulted || !locked || target == IntPtr.Zero) throw new InvalidOperationException("灯控会话不可用。");
                FillColorFrame(frame, red, green, blue, brightness);
                Status.RequestedBrightness = brightness;
                Status.Stage = "rgb-write";
                // Sole setting packet: 0x0312 RGB/brightness. No mode, fan or EEPROM packet.
                Marshal.Copy(frame, 0, buffer, frame.Length);
                I2cInfo info = Info(buffer, (uint)frame.Length);
                uint unknown = 0;
                Status.ColorWrites++;
                Status.ColorWriteStatus = write(target, ref info, ref unknown);
                if (Status.ColorWriteStatus != 0)
                {
                    faulted = true;
                    Status.TransmissionAccepted = false;
                    Status.Error = "颜色发送失败：" + Status.ColorWriteStatus;
                    CaptureResult();
                    throw new InvalidOperationException(Status.Error);
                }
                Status.TransmissionAccepted = true;
                Status.Stage = "complete";
            }

            internal Result CaptureResult()
            {
                Status.RequestedColor = "#" + frame[6].ToString("X2") + frame[7].ToString("X2") + frame[8].ToString("X2");
                Status.ColorPacket = Hex(frame);
                return Status;
            }

            public void Dispose()
            {
                if (disposed) return;
                if (Thread.CurrentThread.ManagedThreadId != ownerThread) throw new InvalidOperationException("灯控会话必须在同一线程关闭。");
                disposed = true;
                if (buffer != IntPtr.Zero) { Marshal.FreeHGlobal(buffer); buffer = IntPtr.Zero; }
                if (handles != IntPtr.Zero) { Marshal.FreeHGlobal(handles); handles = IntPtr.Zero; }
                if (initialized && unload != null) { Status.UnloadStatus = unload(); initialized = false; }
                if (library != IntPtr.Zero) { FreeLibrary(library); library = IntPtr.Zero; }
                if (locked) { mutex.ReleaseMutex(); locked = false; }
                if (mutex != null) { mutex.Dispose(); mutex = null; }
            }
        }
    }
}
