using System.Runtime.InteropServices;

namespace AnchorFeeds.Services;

/// <summary>
/// Decodes a local MP3/WAV file to PCM so the histogram can follow MediaElement playback.
/// </summary>
internal sealed class MediaFoundationPcmReader : IDisposable
{
    private static readonly Guid PcmSubtype = new("00000001-0000-0010-8000-00AA00389B71");
    private static readonly Guid IeeeFloatSubtype = new("00000003-0000-0010-8000-00AA00389B71");
    private static readonly Guid MajorTypeAudio = new("73647561-0000-0010-8000-00AA00389B71");
    private static readonly Guid MtMajorType = new("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
    private static readonly Guid MtSubtype = new("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
    private static readonly Guid MtAudioSamplesPerSecond = new("5faeeae7-0290-4c31-9e8a-c534f68d9dba");
    private static readonly Guid MtAudioNumChannels = new("37e48bf5-645e-4c5b-89de-ada9e29b696a");
    private static readonly Guid MtAudioBitsPerSample = new("f2deb57f-40fa-4764-aa33-ed4f2d1ff669");
    private static readonly object StartupSync = new();
    private static int _startupCount;

    private IMFSourceReader? _reader;
    private string? _path;
    private int _sampleRate = 24000;
    private int _channels = 1;
    private int _bitsPerSample = 16;
    private bool _ieeeFloat;
    private bool _disposed;

    public int SampleRate => _sampleRate;

    public bool TryOpen(string path)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (string.Equals(_path, path, StringComparison.OrdinalIgnoreCase) && _reader is not null)
        {
            return true;
        }

        CloseReader();
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return false;
        }

        try
        {
            EnsureStartup();
            var hr = Native.MFCreateSourceReaderFromURL(path, IntPtr.Zero, out var reader);
            if (hr < 0 || reader is null)
            {
                ReleaseStartup();
                return false;
            }

            _reader = reader;
            ConfigurePcmOutput();
            ReadOutputFormat();
            _path = path;
            return true;
        }
        catch (Exception ex)
        {
            DiagnosticLog.Write("Histogram", $"Media Foundation could not open '{path}': {ex.Message}");
            CloseReader();
            return false;
        }
    }

    public int ReadMono(TimeSpan position, Span<float> destination)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_reader is null || destination.Length == 0)
        {
            return 0;
        }

        try
        {
            Seek(position);
            var written = 0;
            while (written < destination.Length)
            {
                var hr = _reader.ReadSample(
                    Native.FirstAudioStream,
                    0,
                    out _,
                    out var flags,
                    out _,
                    out var sample);
                if (hr < 0 || sample is null || (flags & Native.EndOfStream) != 0)
                {
                    break;
                }

                try
                {
                    written += CopySample(sample, destination[written..]);
                }
                finally
                {
                    Marshal.ReleaseComObject(sample);
                }
            }

            return written;
        }
        catch (Exception ex)
        {
            DiagnosticLog.Write("Histogram", $"Media Foundation read failed: {ex.Message}");
            return 0;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        CloseReader();
        _disposed = true;
    }

    private void ConfigurePcmOutput()
    {
        if (_reader is null)
        {
            return;
        }

        Native.Check(_reader.SetStreamSelection(Native.AllStreams, false));
        Native.Check(_reader.SetStreamSelection(Native.FirstAudioStream, true));
        Native.Check(Native.MFCreateMediaType(out var mediaType));
        try
        {
            Native.Check(mediaType.SetGUID(MtMajorType, MajorTypeAudio));
            Native.Check(mediaType.SetGUID(MtSubtype, IeeeFloatSubtype));
            var hr = _reader.SetCurrentMediaType(Native.FirstAudioStream, IntPtr.Zero, mediaType);
            if (hr < 0)
            {
                Native.Check(mediaType.SetGUID(MtSubtype, PcmSubtype));
                Native.Check(mediaType.SetUINT32(MtAudioBitsPerSample, 16));
                Native.Check(_reader.SetCurrentMediaType(Native.FirstAudioStream, IntPtr.Zero, mediaType));
            }
        }
        finally
        {
            Marshal.ReleaseComObject(mediaType);
        }
    }

    private void ReadOutputFormat()
    {
        if (_reader is null)
        {
            return;
        }

        Native.Check(_reader.GetCurrentMediaType(Native.FirstAudioStream, out var mediaType));
        try
        {
            if (mediaType.GetUINT32(MtAudioSamplesPerSecond, out var sampleRate) >= 0 && sampleRate > 0)
            {
                _sampleRate = (int)sampleRate;
            }

            if (mediaType.GetUINT32(MtAudioNumChannels, out var channels) >= 0 && channels > 0)
            {
                _channels = (int)channels;
            }

            if (mediaType.GetUINT32(MtAudioBitsPerSample, out var bits) >= 0 && bits > 0)
            {
                _bitsPerSample = (int)bits;
            }

            _ieeeFloat = mediaType.GetGUID(MtSubtype, out var subtype) >= 0 && subtype == IeeeFloatSubtype;
        }
        finally
        {
            Marshal.ReleaseComObject(mediaType);
        }
    }

    private void Seek(TimeSpan position)
    {
        if (_reader is null)
        {
            return;
        }

        var variant = PropVariant.FromInt64(Math.Max(0, position.Ticks));
        try
        {
            Native.Check(_reader.SetCurrentPosition(Guid.Empty, ref variant));
        }
        finally
        {
            variant.Clear();
        }
    }

    private int CopySample(IMFSample sample, Span<float> destination)
    {
        Native.Check(sample.ConvertToContiguousBuffer(out var buffer));
        try
        {
            Native.Check(buffer.Lock(out var data, out _, out var length));
            try
            {
                return _ieeeFloat
                    ? CopyFloat(data, length, destination)
                    : CopyPcm16(data, length, destination);
            }
            finally
            {
                buffer.Unlock();
            }
        }
        finally
        {
            Marshal.ReleaseComObject(buffer);
        }
    }

    private int CopyFloat(IntPtr data, int length, Span<float> destination)
    {
        var frames = length / (sizeof(float) * Math.Max(1, _channels));
        var written = 0;
        for (var frame = 0; frame < frames && written < destination.Length; frame++)
        {
            var mix = 0f;
            for (var channel = 0; channel < _channels; channel++)
            {
                mix += Marshal.PtrToStructure<float>(data + ((frame * _channels + channel) * sizeof(float)));
            }

            destination[written++] = mix / _channels;
        }

        return written;
    }

    private int CopyPcm16(IntPtr data, int length, Span<float> destination)
    {
        var bytesPerSample = Math.Max(1, _bitsPerSample / 8);
        var frames = length / (bytesPerSample * Math.Max(1, _channels));
        var written = 0;
        for (var frame = 0; frame < frames && written < destination.Length; frame++)
        {
            var mix = 0f;
            for (var channel = 0; channel < _channels; channel++)
            {
                var sample = Marshal.PtrToStructure<short>(data + ((frame * _channels + channel) * bytesPerSample));
                mix += sample / 32768f;
            }

            destination[written++] = mix / _channels;
        }

        return written;
    }

    private void CloseReader()
    {
        if (_reader is not null)
        {
            Marshal.ReleaseComObject(_reader);
            _reader = null;
            ReleaseStartup();
        }

        _path = null;
    }

    private static void EnsureStartup()
    {
        lock (StartupSync)
        {
            if (_startupCount == 0)
            {
                Native.Check(Native.MFStartup(0x00020070, 0));
            }

            _startupCount++;
        }
    }

    private static void ReleaseStartup()
    {
        lock (StartupSync)
        {
            if (_startupCount == 0)
            {
                return;
            }

            _startupCount--;
            if (_startupCount == 0)
            {
                Native.MFShutdown();
            }
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropVariant
    {
        public ushort Vt;
        public ushort Reserved1;
        public ushort Reserved2;
        public ushort Reserved3;
        public long Value;
        public long Padding;

        public static PropVariant FromInt64(long value) => new()
        {
            Vt = 20,
            Value = value
        };

        public void Clear()
        {
            Vt = 0;
            Value = 0;
        }
    }

    private static class Native
    {
        public const int FirstAudioStream = unchecked((int)0xFFFFFFFD);
        public const int AllStreams = unchecked((int)0xFFFFFFFE);
        public const int EndOfStream = 0x2;

        [DllImport("mfplat.dll", ExactSpelling = true)]
        public static extern int MFStartup(int version, int flags);

        [DllImport("mfplat.dll", ExactSpelling = true)]
        public static extern int MFShutdown();

        [DllImport("mfplat.dll", ExactSpelling = true)]
        public static extern int MFCreateMediaType(out IMFMediaType mediaType);

        [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        public static extern int MFCreateSourceReaderFromURL(
            string url,
            IntPtr attributes,
            out IMFSourceReader reader);

        public static void Check(int hr)
        {
            if (hr < 0)
            {
                Marshal.ThrowExceptionForHR(hr);
            }
        }
    }

    [ComImport]
    [Guid("70ae66f2-c809-4e4f-8915-bdcb406b7993")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMFSourceReader
    {
        [PreserveSig] int GetStreamSelection(int streamIndex, [MarshalAs(UnmanagedType.Bool)] out bool selected);
        [PreserveSig] int SetStreamSelection(int streamIndex, [MarshalAs(UnmanagedType.Bool)] bool selected);
        [PreserveSig] int GetNativeMediaType(int streamIndex, int mediaTypeIndex, out IMFMediaType mediaType);
        [PreserveSig] int GetCurrentMediaType(int streamIndex, out IMFMediaType mediaType);
        [PreserveSig] int SetCurrentMediaType(int streamIndex, IntPtr reserved, IMFMediaType mediaType);
        [PreserveSig] int SetCurrentPosition([MarshalAs(UnmanagedType.LPStruct)] Guid guidTimeFormat, ref PropVariant position);
        [PreserveSig] int ReadSample(int streamIndex, int controlFlags, out int actualStreamIndex, out int streamFlags, out long timestamp, out IMFSample? sample);
        [PreserveSig] int Flush(int streamIndex);
        [PreserveSig] int GetServiceForStream(int streamIndex, ref Guid service, ref Guid riid, out IntPtr obj);
        [PreserveSig] int GetPresentationAttribute(int streamIndex, ref Guid guid, IntPtr value);
    }

    [ComImport]
    [Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMFMediaType
    {
        [PreserveSig] int GetItem([MarshalAs(UnmanagedType.LPStruct)] Guid key, IntPtr value);
        [PreserveSig] int GetItemType([MarshalAs(UnmanagedType.LPStruct)] Guid key, out int type);
        [PreserveSig] int CompareItem([MarshalAs(UnmanagedType.LPStruct)] Guid key, IntPtr value, [MarshalAs(UnmanagedType.Bool)] out bool result);
        [PreserveSig] int Compare(IMFMediaType mediaType, int flags, out int result);
        [PreserveSig] int GetUINT32([MarshalAs(UnmanagedType.LPStruct)] Guid key, out uint value);
        [PreserveSig] int GetUINT64([MarshalAs(UnmanagedType.LPStruct)] Guid key, out ulong value);
        [PreserveSig] int GetDouble([MarshalAs(UnmanagedType.LPStruct)] Guid key, out double value);
        [PreserveSig] int GetGUID([MarshalAs(UnmanagedType.LPStruct)] Guid key, out Guid value);
        [PreserveSig] int GetStringLength([MarshalAs(UnmanagedType.LPStruct)] Guid key, out uint length);
        [PreserveSig] int GetString([MarshalAs(UnmanagedType.LPStruct)] Guid key, IntPtr value, uint size, out uint length);
        [PreserveSig] int GetAllocatedString([MarshalAs(UnmanagedType.LPStruct)] Guid key, out IntPtr value, out uint length);
        [PreserveSig] int GetBlobSize([MarshalAs(UnmanagedType.LPStruct)] Guid key, out uint size);
        [PreserveSig] int GetBlob([MarshalAs(UnmanagedType.LPStruct)] Guid key, IntPtr buffer, uint size, out uint blobSize);
        [PreserveSig] int GetUnknown([MarshalAs(UnmanagedType.LPStruct)] Guid key, [MarshalAs(UnmanagedType.LPStruct)] Guid riid, out IntPtr obj);
        [PreserveSig] int SetItem([MarshalAs(UnmanagedType.LPStruct)] Guid key, IntPtr value);
        [PreserveSig] int DeleteItem([MarshalAs(UnmanagedType.LPStruct)] Guid key);
        [PreserveSig] int DeleteAllItems();
        [PreserveSig] int SetUINT32([MarshalAs(UnmanagedType.LPStruct)] Guid key, uint value);
        [PreserveSig] int SetUINT64([MarshalAs(UnmanagedType.LPStruct)] Guid key, ulong value);
        [PreserveSig] int SetDouble([MarshalAs(UnmanagedType.LPStruct)] Guid key, double value);
        [PreserveSig] int SetGUID([MarshalAs(UnmanagedType.LPStruct)] Guid key, [MarshalAs(UnmanagedType.LPStruct)] Guid value);
        [PreserveSig] int SetString([MarshalAs(UnmanagedType.LPStruct)] Guid key, [MarshalAs(UnmanagedType.LPWStr)] string value);
        [PreserveSig] int SetBlob([MarshalAs(UnmanagedType.LPStruct)] Guid key, IntPtr buffer, uint size);
        [PreserveSig] int SetUnknown([MarshalAs(UnmanagedType.LPStruct)] Guid key, [MarshalAs(UnmanagedType.IUnknown)] object obj);
        [PreserveSig] int LockStore();
        [PreserveSig] int UnlockStore();
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetItemByIndex(uint index, out Guid key, IntPtr value);
        [PreserveSig] int CopyAllItems(IntPtr destination);

        [PreserveSig] int GetMajorType(out Guid majorType);
        [PreserveSig] int IsCompressedFormat([MarshalAs(UnmanagedType.Bool)] out bool compressed);
        [PreserveSig] int IsEqual(IMFMediaType mediaType, out int flags);
        [PreserveSig] int GetRepresentation(Guid representation, out IntPtr data);
        [PreserveSig] int FreeRepresentation(Guid representation, IntPtr data);
    }

    [ComImport]
    [Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMFSample
    {
        [PreserveSig] int GetItem([MarshalAs(UnmanagedType.LPStruct)] Guid key, IntPtr value);
        [PreserveSig] int GetItemType([MarshalAs(UnmanagedType.LPStruct)] Guid key, out int type);
        [PreserveSig] int CompareItem([MarshalAs(UnmanagedType.LPStruct)] Guid key, IntPtr value, [MarshalAs(UnmanagedType.Bool)] out bool result);
        [PreserveSig] int Compare(IntPtr attributes, int flags, out int result);
        [PreserveSig] int GetUINT32([MarshalAs(UnmanagedType.LPStruct)] Guid key, out uint value);
        [PreserveSig] int GetUINT64([MarshalAs(UnmanagedType.LPStruct)] Guid key, out ulong value);
        [PreserveSig] int GetDouble([MarshalAs(UnmanagedType.LPStruct)] Guid key, out double value);
        [PreserveSig] int GetGUID([MarshalAs(UnmanagedType.LPStruct)] Guid key, out Guid value);
        [PreserveSig] int GetStringLength([MarshalAs(UnmanagedType.LPStruct)] Guid key, out uint length);
        [PreserveSig] int GetString([MarshalAs(UnmanagedType.LPStruct)] Guid key, IntPtr value, uint size, out uint length);
        [PreserveSig] int GetAllocatedString([MarshalAs(UnmanagedType.LPStruct)] Guid key, out IntPtr value, out uint length);
        [PreserveSig] int GetBlobSize([MarshalAs(UnmanagedType.LPStruct)] Guid key, out uint size);
        [PreserveSig] int GetBlob([MarshalAs(UnmanagedType.LPStruct)] Guid key, IntPtr buffer, uint size, out uint blobSize);
        [PreserveSig] int GetUnknown([MarshalAs(UnmanagedType.LPStruct)] Guid key, [MarshalAs(UnmanagedType.LPStruct)] Guid riid, out IntPtr obj);
        [PreserveSig] int SetItem([MarshalAs(UnmanagedType.LPStruct)] Guid key, IntPtr value);
        [PreserveSig] int DeleteItem([MarshalAs(UnmanagedType.LPStruct)] Guid key);
        [PreserveSig] int DeleteAllItems();
        [PreserveSig] int SetUINT32([MarshalAs(UnmanagedType.LPStruct)] Guid key, uint value);
        [PreserveSig] int SetUINT64([MarshalAs(UnmanagedType.LPStruct)] Guid key, ulong value);
        [PreserveSig] int SetDouble([MarshalAs(UnmanagedType.LPStruct)] Guid key, double value);
        [PreserveSig] int SetGUID([MarshalAs(UnmanagedType.LPStruct)] Guid key, [MarshalAs(UnmanagedType.LPStruct)] Guid value);
        [PreserveSig] int SetString([MarshalAs(UnmanagedType.LPStruct)] Guid key, [MarshalAs(UnmanagedType.LPWStr)] string value);
        [PreserveSig] int SetBlob([MarshalAs(UnmanagedType.LPStruct)] Guid key, IntPtr buffer, uint size);
        [PreserveSig] int SetUnknown([MarshalAs(UnmanagedType.LPStruct)] Guid key, [MarshalAs(UnmanagedType.IUnknown)] object obj);
        [PreserveSig] int LockStore();
        [PreserveSig] int UnlockStore();
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetItemByIndex(uint index, out Guid key, IntPtr value);
        [PreserveSig] int CopyAllItems(IntPtr destination);
        [PreserveSig] int GetSampleFlags(out uint flags);
        [PreserveSig] int SetSampleFlags(uint flags);
        [PreserveSig] int GetSampleTime(out long time);
        [PreserveSig] int SetSampleTime(long time);
        [PreserveSig] int GetSampleDuration(out long duration);
        [PreserveSig] int SetSampleDuration(long duration);
        [PreserveSig] int GetBufferCount(out uint count);
        [PreserveSig] int GetBufferByIndex(uint index, out IMFMediaBuffer buffer);
        [PreserveSig] int ConvertToContiguousBuffer(out IMFMediaBuffer buffer);
        [PreserveSig] int AddBuffer(IMFMediaBuffer buffer);
        [PreserveSig] int RemoveBufferByIndex(uint index);
        [PreserveSig] int RemoveAllBuffers();
        [PreserveSig] int GetTotalLength(out uint length);
        [PreserveSig] int CopyToBuffer(IMFMediaBuffer buffer);
    }

    [ComImport]
    [Guid("045fa593-8799-42b8-bc8d-8968c6453507")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMFMediaBuffer
    {
        [PreserveSig] int Lock(out IntPtr buffer, out int maxLength, out int currentLength);
        [PreserveSig] int Unlock();
        [PreserveSig] int GetCurrentLength(out int length);
        [PreserveSig] int SetCurrentLength(int length);
        [PreserveSig] int GetMaxLength(out int length);
    }
}
