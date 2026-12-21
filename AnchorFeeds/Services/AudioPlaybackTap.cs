using System.Runtime.InteropServices;

namespace AnchorFeeds.Services;

/// <summary>
/// Taps live playback audio for the histogram. MediaElement does not expose PCM, so this
/// prefers WASAPI process loopback, then Media Foundation decode of the playing file,
/// then the Windows audio session peak meter.
/// </summary>
internal sealed class AudioPlaybackTap : IDisposable
{
    private readonly object _sync = new();
    private readonly float[] _sampleRing = new float[AudioSpectrum.DefaultFftSize * 2];
    private readonly MediaFoundationPcmReader _fileReader = new();
    private Thread? _worker;
    private CancellationTokenSource? _cancellation;
    private WasapiLoopbackCapture? _loopback;
    private SessionPeakMeter? _peakMeter;
    private string? _sourcePath;
    private TimeSpan _position;
    private bool _playing;
    private bool _muted;
    private double _volume = 1;
    private int _sampleRate = 24000;
    private int _ringCount;
    private bool _disposed;
    private string _mode = "idle";

    public string Mode
    {
        get
        {
            lock (_sync)
            {
                return _mode;
            }
        }
    }

    public int SampleRate
    {
        get
        {
            lock (_sync)
            {
                return _sampleRate;
            }
        }
    }

    public void SetPlayback(string? sourcePath, TimeSpan position, bool playing, bool muted, double volume)
    {
        lock (_sync)
        {
            _sourcePath = sourcePath;
            _position = position < TimeSpan.Zero ? TimeSpan.Zero : position;
            _playing = playing;
            _muted = muted;
            _volume = Math.Clamp(volume, 0, 1);
        }
    }

    public void Start()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        lock (_sync)
        {
            if (_worker is not null)
            {
                return;
            }

            _cancellation = new CancellationTokenSource();
            _worker = new Thread(CaptureLoop)
            {
                IsBackground = true,
                Name = "AnchorFeeds.AudioHistogram"
            };
            _worker.Start(_cancellation.Token);
        }
    }

    public void Stop()
    {
        Thread? worker;
        CancellationTokenSource? cancellation;
        lock (_sync)
        {
            worker = _worker;
            cancellation = _cancellation;
            _worker = null;
            _cancellation = null;
        }

        cancellation?.Cancel();
        if (worker is not null && worker != Thread.CurrentThread)
        {
            worker.Join(TimeSpan.FromSeconds(1));
        }

        cancellation?.Dispose();
        ReleaseCapture();
        lock (_sync)
        {
            _ringCount = 0;
            _mode = "idle";
        }
    }

    public bool TryCopySamples(Span<float> destination, out int sampleRate)
    {
        lock (_sync)
        {
            sampleRate = _sampleRate;
            if (_ringCount <= 0)
            {
                destination.Clear();
                return false;
            }

            var count = Math.Min(destination.Length, _ringCount);
            _sampleRing.AsSpan(_ringCount - count, count).CopyTo(destination);
            if (count < destination.Length)
            {
                destination[count..].Clear();
            }

            return true;
        }
    }

    public float ReadPeak()
    {
        lock (_sync)
        {
            if (!_playing || _muted || _volume <= 0)
            {
                return 0;
            }
        }

        try
        {
            _peakMeter ??= SessionPeakMeter.TryCreate();
            return (_peakMeter?.ReadPeak() ?? 0f) * (float)_volume;
        }
        catch
        {
            return 0;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Stop();
        _fileReader.Dispose();
        _peakMeter?.Dispose();
        _peakMeter = null;
        _disposed = true;
    }

    private void CaptureLoop(object? state)
    {
        var token = (CancellationToken)state!;
        try
        {
            _loopback = WasapiLoopbackCapture.TryStart();
            lock (_sync)
            {
                _mode = _loopback is not null ? "wasapi-loopback" : "file-decode";
                if (_loopback is not null)
                {
                    _sampleRate = _loopback.SampleRate;
                }
            }

            if (_loopback is null)
            {
                DiagnosticLog.Write("Histogram", "WASAPI process loopback unavailable; decoding the playing audio file instead.");
            }

            var scratch = new float[AudioSpectrum.DefaultFftSize];
            while (!token.IsCancellationRequested)
            {
                string? path;
                TimeSpan position;
                bool playing;
                bool muted;
                double volume;
                lock (_sync)
                {
                    path = _sourcePath;
                    position = _position;
                    playing = _playing;
                    muted = _muted;
                    volume = _volume;
                }

                if (!playing || muted || volume <= 0)
                {
                    lock (_sync)
                    {
                        _ringCount = 0;
                    }

                    token.WaitHandle.WaitOne(30);
                    continue;
                }

                var captured = 0;
                if (_loopback is not null)
                {
                    captured = _loopback.ReadMono(scratch);
                    if (captured > 0)
                    {
                        // Process loopback already includes MediaElement volume.
                        PushSamples(scratch.AsSpan(0, captured), _loopback.SampleRate);
                    }
                }
                else if (!string.IsNullOrWhiteSpace(path) && _fileReader.TryOpen(path))
                {
                    captured = _fileReader.ReadMono(position, scratch);
                    if (captured > 0)
                    {
                        Scale(scratch.AsSpan(0, captured), (float)volume);
                        PushSamples(scratch.AsSpan(0, captured), _fileReader.SampleRate);
                    }
                }
                else
                {
                    lock (_sync)
                    {
                        _mode = "session-peak";
                    }
                }

                token.WaitHandle.WaitOne(captured > 0 ? 12 : 30);
            }
        }
        catch (Exception ex)
        {
            DiagnosticLog.Write("Histogram", $"Audio tap stopped: {ex.Message}");
        }
        finally
        {
            ReleaseCapture();
        }
    }

    private void PushSamples(ReadOnlySpan<float> samples, int sampleRate)
    {
        lock (_sync)
        {
            _sampleRate = sampleRate > 0 ? sampleRate : _sampleRate;
            foreach (var sample in samples)
            {
                if (_ringCount < _sampleRing.Length)
                {
                    _sampleRing[_ringCount++] = sample;
                }
                else
                {
                    Array.Copy(_sampleRing, 1, _sampleRing, 0, _sampleRing.Length - 1);
                    _sampleRing[^1] = sample;
                }
            }
        }
    }

    private void ReleaseCapture()
    {
        _loopback?.Dispose();
        _loopback = null;
    }

    private static void Scale(Span<float> samples, float volume)
    {
        if (Math.Abs(volume - 1f) < 0.001f)
        {
            return;
        }

        for (var i = 0; i < samples.Length; i++)
        {
            samples[i] *= volume;
        }
    }

    private sealed class WasapiLoopbackCapture : IDisposable
    {
        private readonly IAudioClient _client;
        private readonly IAudioCaptureClient _capture;
        private readonly int _channels;
        private readonly int _bitsPerSample;
        private readonly bool _ieeeFloat;
        private bool _disposed;

        private WasapiLoopbackCapture(IAudioClient client, IAudioCaptureClient capture, WaveFormat format)
        {
            _client = client;
            _capture = capture;
            SampleRate = format.SamplesPerSec;
            _channels = Math.Max(1, (int)format.Channels);
            _bitsPerSample = format.BitsPerSample;
            _ieeeFloat = format.FormatTag == 3 || (format.FormatTag == 0xFFFE && format.BitsPerSample == 32);
        }

        public int SampleRate { get; }

        public static WasapiLoopbackCapture? TryStart()
        {
            IAudioClient? client = null;
            IAudioCaptureClient? capture = null;
            try
            {
                client = ActivateProcessLoopback();
                var format = WaveFormat.Pcm16Stereo44100();
                var formatPtr = Marshal.AllocHGlobal(Marshal.SizeOf<WaveFormat>());
                try
                {
                    Marshal.StructureToPtr(format, formatPtr, false);
                    Marshal.ThrowExceptionForHR(client.Initialize(
                        0,
                        0x00020000,
                        10_000_000,
                        0,
                        formatPtr,
                        IntPtr.Zero));
                }
                finally
                {
                    Marshal.FreeHGlobal(formatPtr);
                }

                var captureId = typeof(IAudioCaptureClient).GUID;
                Marshal.ThrowExceptionForHR(client.GetService(ref captureId, out var service));
                capture = (IAudioCaptureClient)service;
                Marshal.ThrowExceptionForHR(client.Start());
                return new WasapiLoopbackCapture(client, capture, format);
            }
            catch (Exception ex)
            {
                DiagnosticLog.Write("Histogram", $"WASAPI loopback start failed: {ex.Message}");
                if (capture is not null)
                {
                    Marshal.ReleaseComObject(capture);
                }

                if (client is not null)
                {
                    Marshal.ReleaseComObject(client);
                }

                return null;
            }
        }

        public int ReadMono(Span<float> destination)
        {
            if (_disposed)
            {
                return 0;
            }

            var written = 0;
            while (written < destination.Length)
            {
                Marshal.ThrowExceptionForHR(_capture.GetNextPacketSize(out var packetFrames));
                if (packetFrames == 0)
                {
                    break;
                }

                Marshal.ThrowExceptionForHR(_capture.GetBuffer(
                    out var data,
                    out var frames,
                    out var flags,
                    out _,
                    out _));
                try
                {
                    if ((flags & 0x2) != 0 || data == IntPtr.Zero)
                    {
                        var silent = Math.Min((int)frames, destination.Length - written);
                        destination.Slice(written, silent).Clear();
                        written += silent;
                    }
                    else
                    {
                        written += CopyPacket(data, (int)frames, destination[written..]);
                    }
                }
                finally
                {
                    _capture.ReleaseBuffer(frames);
                }
            }

            return written;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            try
            {
                _client.Stop();
            }
            catch
            {
                // The audio client may already be gone during shutdown.
            }

            Marshal.ReleaseComObject(_capture);
            Marshal.ReleaseComObject(_client);
            _disposed = true;
        }

        private int CopyPacket(IntPtr data, int frames, Span<float> destination)
        {
            var written = 0;
            var bytesPerSample = Math.Max(1, _bitsPerSample / 8);
            for (var frame = 0; frame < frames && written < destination.Length; frame++)
            {
                var mix = 0f;
                for (var channel = 0; channel < _channels; channel++)
                {
                    var offset = ((frame * _channels) + channel) * bytesPerSample;
                    mix += _ieeeFloat
                        ? Marshal.PtrToStructure<float>(data + offset)
                        : Marshal.PtrToStructure<short>(data + offset) / 32768f;
                }

                destination[written++] = mix / _channels;
            }

            return written;
        }

        private static IAudioClient ActivateProcessLoopback()
        {
            var activation = new AudioClientActivationParams
            {
                ActivationType = 1,
                TargetProcessId = (uint)Environment.ProcessId,
                ProcessLoopbackMode = 0
            };
            var blob = Marshal.AllocHGlobal(Marshal.SizeOf<AudioClientActivationParams>());
            var variantPtr = Marshal.AllocHGlobal(24);
            try
            {
                Marshal.StructureToPtr(activation, blob, false);
                for (var i = 0; i < 24; i++)
                {
                    Marshal.WriteByte(variantPtr, i, 0);
                }

                Marshal.WriteInt16(variantPtr, 65);
                Marshal.WriteInt32(variantPtr, 8, Marshal.SizeOf<AudioClientActivationParams>());
                Marshal.WriteIntPtr(variantPtr, 16, blob);

                var handler = new ActivateHandler();
                var audioClientId = typeof(IAudioClient).GUID;
                ActivateAudioInterfaceAsync(
                    "VAD\\Process_Loopback",
                    ref audioClientId,
                    variantPtr,
                    handler,
                    out var operation);
                if (!handler.Completed.Wait(TimeSpan.FromSeconds(2)))
                {
                    throw new TimeoutException("Timed out activating process loopback.");
                }

                Marshal.ThrowExceptionForHR(operation.GetActivateResult(out var activateHr, out var activated));
                Marshal.ThrowExceptionForHR(activateHr);
                Marshal.ReleaseComObject(operation);
                return (IAudioClient)activated;
            }
            finally
            {
                Marshal.FreeHGlobal(variantPtr);
                Marshal.FreeHGlobal(blob);
            }
        }

        [DllImport("Mmdevapi.dll", ExactSpelling = true, PreserveSig = false)]
        private static extern void ActivateAudioInterfaceAsync(
            [MarshalAs(UnmanagedType.LPWStr)] string deviceInterfacePath,
            ref Guid riid,
            IntPtr activationParams,
            IActivateAudioInterfaceCompletionHandler completionHandler,
            out IActivateAudioInterfaceAsyncOperation activationOperation);
    }

    private sealed class SessionPeakMeter : IDisposable
    {
        private readonly IAudioMeterInformation _meter;
        private bool _disposed;

        private SessionPeakMeter(IAudioMeterInformation meter) => _meter = meter;

        public static SessionPeakMeter? TryCreate()
        {
            try
            {
                var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
                Marshal.ThrowExceptionForHR(enumerator.GetDefaultAudioEndpoint(0, 0, out var device));
                var managerId = typeof(IAudioSessionManager2).GUID;
                Marshal.ThrowExceptionForHR(device.Activate(ref managerId, 23, IntPtr.Zero, out var managerObj));
                var manager = (IAudioSessionManager2)managerObj;
                Marshal.ThrowExceptionForHR(manager.GetSessionEnumerator(out var sessions));
                Marshal.ThrowExceptionForHR(sessions.GetCount(out var count));
                var processId = Environment.ProcessId;
                for (var i = 0; i < count; i++)
                {
                    Marshal.ThrowExceptionForHR(sessions.GetSession(i, out var control));
                    if (control is IAudioSessionControl2 control2 &&
                        control2.GetProcessId(out var sessionPid) >= 0 &&
                        sessionPid == processId)
                    {
                        var meter = (IAudioMeterInformation)control;
                        Marshal.ReleaseComObject(sessions);
                        Marshal.ReleaseComObject(manager);
                        Marshal.ReleaseComObject(device);
                        Marshal.ReleaseComObject(enumerator);
                        return new SessionPeakMeter(meter);
                    }

                    Marshal.ReleaseComObject(control);
                }

                Marshal.ReleaseComObject(sessions);
                Marshal.ReleaseComObject(manager);
                Marshal.ReleaseComObject(device);
                Marshal.ReleaseComObject(enumerator);
                return null;
            }
            catch (Exception ex)
            {
                DiagnosticLog.Write("Histogram", $"Session peak meter unavailable: {ex.Message}");
                return null;
            }
        }

        public float ReadPeak()
        {
            if (_disposed)
            {
                return 0;
            }

            return _meter.GetPeakValue(out var peak) >= 0 ? peak : 0;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            Marshal.ReleaseComObject(_meter);
            _disposed = true;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AudioClientActivationParams
    {
        public int ActivationType;
        public uint TargetProcessId;
        public int ProcessLoopbackMode;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct WaveFormat
    {
        public ushort FormatTag;
        public ushort Channels;
        public int SamplesPerSec;
        public int AvgBytesPerSec;
        public ushort BlockAlign;
        public ushort BitsPerSample;
        public ushort ExtraSize;

        public static WaveFormat Pcm16Stereo44100() => new()
        {
            FormatTag = 1,
            Channels = 2,
            SamplesPerSec = 44100,
            AvgBytesPerSec = 44100 * 4,
            BlockAlign = 4,
            BitsPerSample = 16
        };
    }

    [ComVisible(true)]
    [ClassInterface(ClassInterfaceType.None)]
    private sealed class ActivateHandler : IActivateAudioInterfaceCompletionHandler, IAgileObject
    {
        public ManualResetEventSlim Completed { get; } = new(false);

        public void ActivateCompleted(IActivateAudioInterfaceAsyncOperation activateOperation) => Completed.Set();
    }

    [ComImport]
    [Guid("41D949AB-9862-444A-80F6-C261334DA5EB")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IActivateAudioInterfaceCompletionHandler
    {
        void ActivateCompleted(IActivateAudioInterfaceAsyncOperation activateOperation);
    }

    [ComImport]
    [Guid("72A22D78-CDE4-431D-B8CC-843A71199B6D")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IActivateAudioInterfaceAsyncOperation
    {
        [PreserveSig]
        int GetActivateResult(out int activateResult, [MarshalAs(UnmanagedType.IUnknown)] out object activatedInterface);
    }

    [ComImport]
    [Guid("94EA2B94-E9CC-49E0-C0FF-EE64CA8F5B90")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAgileObject
    {
    }

    [ComImport]
    [Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioClient
    {
        [PreserveSig] int Initialize(int shareMode, int streamFlags, long bufferDuration, long periodicity, IntPtr format, IntPtr sessionGuid);
        [PreserveSig] int GetBufferSize(out uint bufferSize);
        [PreserveSig] int GetStreamLatency(out long latency);
        [PreserveSig] int GetCurrentPadding(out uint padding);
        [PreserveSig] int IsFormatSupported(int shareMode, IntPtr format, out IntPtr closestMatch);
        [PreserveSig] int GetMixFormat(out IntPtr format);
        [PreserveSig] int GetDevicePeriod(out long defaultPeriod, out long minimumPeriod);
        [PreserveSig] int Start();
        [PreserveSig] int Stop();
        [PreserveSig] int Reset();
        [PreserveSig] int SetEventHandle(IntPtr eventHandle);
        [PreserveSig] int GetService(ref Guid interfaceId, [MarshalAs(UnmanagedType.IUnknown)] out object service);
    }

    [ComImport]
    [Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioCaptureClient
    {
        [PreserveSig] int GetBuffer(out IntPtr data, out uint frames, out int flags, out long devicePosition, out long qpcPosition);
        [PreserveSig] int ReleaseBuffer(uint frames);
        [PreserveSig] int GetNextPacketSize(out uint frames);
    }

    [ComImport]
    [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumerator
    {
    }

    [ComImport]
    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
        [PreserveSig] int RegisterEndpointNotificationCallback(IntPtr client);
        [PreserveSig] int UnregisterEndpointNotificationCallback(IntPtr client);
    }

    [ComImport]
    [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object activated);
        [PreserveSig] int OpenPropertyStore(int access, out IntPtr properties);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetState(out int state);
    }

    [ComImport]
    [Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionManager2
    {
        [PreserveSig] int GetAudioSessionControl(IntPtr sessionGuid, uint flags, out IntPtr session);
        [PreserveSig] int GetSimpleAudioVolume(IntPtr sessionGuid, uint flags, out IntPtr volume);
        [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator sessions);
        [PreserveSig] int RegisterSessionNotification(IntPtr notification);
        [PreserveSig] int UnregisterSessionNotification(IntPtr notification);
        [PreserveSig] int RegisterDuckNotification([MarshalAs(UnmanagedType.LPWStr)] string sessionId, IntPtr duck);
        [PreserveSig] int UnregisterDuckNotification(IntPtr duck);
    }

    [ComImport]
    [Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionEnumerator
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetSession(int index, [MarshalAs(UnmanagedType.IUnknown)] out object session);
    }

    [ComImport]
    [Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionControl2
    {
        [PreserveSig] int GetState(out int state);
        [PreserveSig] int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string name);
        [PreserveSig] int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string name, ref Guid context);
        [PreserveSig] int GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string path);
        [PreserveSig] int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string path, ref Guid context);
        [PreserveSig] int GetGroupingParam(out Guid grouping);
        [PreserveSig] int SetGroupingParam(ref Guid grouping, ref Guid context);
        [PreserveSig] int RegisterAudioSessionNotification(IntPtr notifications);
        [PreserveSig] int UnregisterAudioSessionNotification(IntPtr notifications);
        [PreserveSig] int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetProcessId(out uint processId);
        [PreserveSig] int IsSystemSoundsSession();
        [PreserveSig] int SetDuckingPreference([MarshalAs(UnmanagedType.Bool)] bool optOut);
    }

    [ComImport]
    [Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioMeterInformation
    {
        [PreserveSig] int GetPeakValue(out float peak);
        [PreserveSig] int GetMeteringChannelCount(out uint count);
        [PreserveSig] int GetChannelsPeakValues(uint count, [Out] float[] peaks);
        [PreserveSig] int QueryHardwareSupport(out uint mask);
    }
}
