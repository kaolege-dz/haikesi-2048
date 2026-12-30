using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Augment2048
{
    internal sealed class WaveData
    {
        public ushort Channels;
        public uint SampleRate;
        public ushort Bits;
        public short[] Samples;

        public static WaveData Load(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            if (bytes.Length < 44) throw new InvalidDataException("WAV too short");
            if (Encoding.ASCII.GetString(bytes, 0, 4) != "RIFF" || Encoding.ASCII.GetString(bytes, 8, 4) != "WAVE")
                throw new InvalidDataException("Not a RIFF/WAVE file");
            int pos = 12;
            ushort format = 0, channels = 0, bits = 0, blockAlign = 0;
            uint rate = 0;
            int dataPos = -1, dataBytes = 0;
            while (pos + 8 <= bytes.Length)
            {
                string id = Encoding.ASCII.GetString(bytes, pos, 4);
                int size = BitConverter.ToInt32(bytes, pos + 4);
                int body = pos + 8;
                if (size < 0 || body + size > bytes.Length) size = bytes.Length - body;
                if (id == "fmt " && size >= 16)
                {
                    format = BitConverter.ToUInt16(bytes, body);
                    channels = BitConverter.ToUInt16(bytes, body + 2);
                    rate = BitConverter.ToUInt32(bytes, body + 4);
                    blockAlign = BitConverter.ToUInt16(bytes, body + 12);
                    bits = BitConverter.ToUInt16(bytes, body + 14);
                }
                else if (id == "data")
                {
                    dataPos = body;
                    dataBytes = size;
                    break;
                }
                pos = body + size + (size & 1);
            }
            if (format != 1 || channels < 1 || bits != 16 || dataPos < 0)
                throw new InvalidDataException("Only 16-bit PCM WAV is supported");
            int frameBytes = channels * 2;
            int frames = dataBytes / frameBytes;
            short[] samples = new short[frames];
            for (int i = 0; i < frames; i++)
            {
                if (channels == 1)
                {
                    samples[i] = BitConverter.ToInt16(bytes, dataPos + i * 2);
                }
                else
                {
                    int sum = 0;
                    for (int c = 0; c < channels; c++) sum += BitConverter.ToInt16(bytes, dataPos + i * frameBytes + c * 2);
                    samples[i] = (short)(sum / channels);
                }
            }
            WaveData d = new WaveData();
            d.Channels = 1;
            d.SampleRate = rate;
            d.Bits = 16;
            d.Samples = samples;
            return d;
        }
    }

    public sealed class AudioManager : IDisposable
    {
        private const string MenuCategory = "主菜单";
        private const string GameCategory = "游戏中";
        private const string DefeatCategory = "失败";
        private const uint WaveMapper = 0xFFFFFFFFu;
        private const uint CallbackNull = 0;
        private const uint WhdrDone = 0x00000001u;

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct WaveFormatEx
        {
            public ushort FormatTag;
            public ushort Channels;
            public uint SamplesPerSec;
            public uint AvgBytesPerSec;
            public ushort BlockAlign;
            public ushort BitsPerSample;
            public ushort Size;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WaveHdr
        {
            public IntPtr Data;
            public uint BufferLength;
            public uint BytesRecorded;
            public IntPtr User;
            public uint Flags;
            public uint Loops;
            public IntPtr Next;
            public IntPtr Reserved;
        }

        [DllImport("winmm.dll")]
        private static extern uint waveOutOpen(out IntPtr hwo, uint device, ref WaveFormatEx format, IntPtr callback, IntPtr instance, uint flags);
        [DllImport("winmm.dll")]
        private static extern uint waveOutPrepareHeader(IntPtr hwo, IntPtr header, uint size);
        [DllImport("winmm.dll")]
        private static extern uint waveOutWrite(IntPtr hwo, IntPtr header, uint size);
        [DllImport("winmm.dll")]
        private static extern uint waveOutReset(IntPtr hwo);
        [DllImport("winmm.dll")]
        private static extern uint waveOutUnprepareHeader(IntPtr hwo, IntPtr header, uint size);
        [DllImport("winmm.dll")]
        private static extern uint waveOutClose(IntPtr hwo);

        private sealed class WaveBuffer : IDisposable
        {
            private IntPtr data;
            private IntPtr header;
            private int bytes;
            private bool prepared;
            private readonly int headerSize = Marshal.SizeOf(typeof(WaveHdr));

            public WaveBuffer(short[] source, int offset, int count, float volume)
            {
                bytes = count * 2;
                data = Marshal.AllocHGlobal(bytes);
                for (int i = 0; i < count; i++)
                {
                    int value = (int)(source[offset + i] * volume);
                    if (value > short.MaxValue) value = short.MaxValue;
                    if (value < short.MinValue) value = short.MinValue;
                    Marshal.WriteInt16(data, i * 2, (short)value);
                }
                WaveHdr h = new WaveHdr();
                h.Data = data;
                h.BufferLength = (uint)bytes;
                h.Flags = 0;
                header = Marshal.AllocHGlobal(headerSize);
                Marshal.StructureToPtr(h, header, false);
            }

            public bool PrepareAndWrite(IntPtr handle)
            {
                if (header == IntPtr.Zero) return false;
                uint code = waveOutPrepareHeader(handle, header, (uint)headerSize);
                if (code != 0) return false;
                prepared = true;
                code = waveOutWrite(handle, header, (uint)headerSize);
                return code == 0;
            }

            public bool Done
            {
                get
                {
                    if (header == IntPtr.Zero) return true;
                    WaveHdr h = (WaveHdr)Marshal.PtrToStructure(header, typeof(WaveHdr));
                    return (h.Flags & WhdrDone) != 0;
                }
            }

            public void Dispose(IntPtr handle)
            {
                if (header != IntPtr.Zero)
                {
                    if (prepared && handle != IntPtr.Zero) waveOutUnprepareHeader(handle, header, (uint)headerSize);
                    Marshal.FreeHGlobal(header);
                    header = IntPtr.Zero;
                }
                if (data != IntPtr.Zero)
                {
                    Marshal.FreeHGlobal(data);
                    data = IntPtr.Zero;
                }
                prepared = false;
            }

            void IDisposable.Dispose() { }
        }

        private sealed class WaveOutStream : IDisposable
        {
            private IntPtr handle;
            private WaveData wave;
            private float volume;
            private int readOffset;
            private readonly List<WaveBuffer> buffers = new List<WaveBuffer>();
            // Four 256ms buffers keep about one second queued ahead of the sound card.
            // This absorbs paint/mouse bursts without audible underruns.
            private const int BufferSamples = 8192;

            public bool IsOpen { get { return handle != IntPtr.Zero; } }

            public WaveOutStream(WaveData data, float initialVolume)
            {
                wave = data;
                volume = initialVolume;
                WaveFormatEx fmt = new WaveFormatEx();
                fmt.FormatTag = 1;
                fmt.Channels = 1;
                fmt.SamplesPerSec = data.SampleRate;
                fmt.BitsPerSample = 16;
                fmt.BlockAlign = 2;
                fmt.AvgBytesPerSec = data.SampleRate * 2;
                fmt.Size = 0;
                IntPtr h;
                if (waveOutOpen(out h, WaveMapper, ref fmt, IntPtr.Zero, IntPtr.Zero, CallbackNull) == 0) handle = h;
                FillQueue();
            }

            public void SetVolume(float value)
            {
                volume = Math.Max(0f, Math.Min(1f, value));
            }

            private void FillQueue()
            {
                if (handle == IntPtr.Zero) return;
                while (buffers.Count < 4 && readOffset < wave.Samples.Length)
                {
                    int count = Math.Min(BufferSamples, wave.Samples.Length - readOffset);
                    WaveBuffer buffer = new WaveBuffer(wave.Samples, readOffset, count, volume);
                    readOffset += count;
                    if (!buffer.PrepareAndWrite(handle))
                    {
                        buffer.Dispose(handle);
                        break;
                    }
                    buffers.Add(buffer);
                }
            }

            public bool Update()
            {
                if (handle == IntPtr.Zero) return true;
                for (int i = buffers.Count - 1; i >= 0; i--)
                {
                    if (!buffers[i].Done) continue;
                    buffers[i].Dispose(handle);
                    buffers.RemoveAt(i);
                }
                FillQueue();
                return readOffset >= wave.Samples.Length && buffers.Count == 0;
            }

            public void Dispose()
            {
                if (handle != IntPtr.Zero)
                {
                    waveOutReset(handle);
                    for (int i = 0; i < buffers.Count; i++) buffers[i].Dispose(handle);
                    buffers.Clear();
                    waveOutClose(handle);
                    handle = IntPtr.Zero;
                }
            }
        }

        private sealed class SfxVoice : IDisposable
        {
            private IntPtr handle;
            private readonly WaveData wave;
            private WaveBuffer current;

            public bool IsOpen { get { return handle != IntPtr.Zero; } }

            public SfxVoice(WaveData data)
            {
                wave = data;
                WaveFormatEx fmt = new WaveFormatEx();
                fmt.FormatTag = 1;
                fmt.Channels = 1;
                fmt.SamplesPerSec = data.SampleRate;
                fmt.BitsPerSample = 16;
                fmt.BlockAlign = 2;
                fmt.AvgBytesPerSec = data.SampleRate * 2;
                IntPtr h;
                if (waveOutOpen(out h, WaveMapper, ref fmt, IntPtr.Zero, IntPtr.Zero, CallbackNull) == 0) handle = h;
            }

            public void Play(float volume)
            {
                if (handle == IntPtr.Zero) return;
                waveOutReset(handle);
                if (current != null)
                {
                    current.Dispose(handle);
                    current = null;
                }
                current = new WaveBuffer(wave.Samples, 0, wave.Samples.Length, volume);
                if (!current.PrepareAndWrite(handle))
                {
                    current.Dispose(handle);
                    current = null;
                }
            }

            public void Dispose()
            {
                if (handle != IntPtr.Zero)
                {
                    waveOutReset(handle);
                    if (current != null)
                    {
                        current.Dispose(handle);
                        current = null;
                    }
                    waveOutClose(handle);
                    handle = IntPtr.Zero;
                }
            }
        }

        private readonly string audioDirectory;
        private readonly string cacheDirectory;
        private readonly Dictionary<string, List<SfxVoice>> sfxPools = new Dictionary<string, List<SfxVoice>>();
        private readonly Dictionary<string, int> sfxCursor = new Dictionary<string, int>();
        private readonly Dictionary<string, List<string>> musicPlaylists = new Dictionary<string, List<string>>();
        private readonly Dictionary<string, WaveData> decodedMusic = new Dictionary<string, WaveData>();
        private readonly Random random;
        private readonly List<int> shuffleBag = new List<int>();
        private List<string> activePlaylist;
        private string activeCategory = "";
        private int activeTrackIndex;
        private WaveOutStream musicStream;
        private double sfxVolume = 0.8;
        private double musicVolume = 0.65;

        public bool MusicAvailable { get; private set; }

        public string CurrentCategory { get { return activeCategory; } }

        public string CurrentTrackName
        {
            get
            {
                if (activePlaylist == null || activePlaylist.Count == 0) return "";
                return Path.GetFileName(activePlaylist[activeTrackIndex]);
            }
        }

        public string MusicSummary
        {
            get
            {
                return MenuCategory + " " + musicPlaylists[MenuCategory].Count + " / " +
                    GameCategory + " " + musicPlaylists[GameCategory].Count + " / " +
                    DefeatCategory + " " + musicPlaylists[DefeatCategory].Count;
            }
        }

        public AudioManager(string baseDirectory)
            : this(baseDirectory, new Random())
        {
        }

        public AudioManager(string baseDirectory, int seed)
            : this(baseDirectory, new Random(seed))
        {
        }

        private AudioManager(string baseDirectory, Random randomSource)
        {
            random = randomSource;
            audioDirectory = Path.Combine(Path.GetFullPath(baseDirectory), "assets", "audio");
            cacheDirectory = Path.Combine(audioDirectory, "cache");
            LoadSoundEffects();
            LoadMusicPlaylists();
        }

        private void LoadSoundEffects()
        {
            string[] names = { "click", "move", "merge", "target", "item", "buy", "select", "error", "tick", "submit", "victory", "defeat" };
            for (int i = 0; i < names.Length; i++)
            {
                string path = Path.Combine(audioDirectory, "sfx_" + names[i] + ".wav");
                if (!File.Exists(path)) continue;
                WaveData data;
                try { data = WaveData.Load(path); }
                catch { continue; }
                int voiceCount = (names[i] == "click" || names[i] == "move" || names[i] == "merge" || names[i] == "tick") ? 2 : 1;
                List<SfxVoice> pool = new List<SfxVoice>();
                for (int v = 0; v < voiceCount; v++)
                {
                    SfxVoice voice = new SfxVoice(data);
                    if (voice.IsOpen) pool.Add(voice);
                }
                if (pool.Count > 0)
                {
                    sfxPools[names[i]] = pool;
                    sfxCursor[names[i]] = 0;
                }
            }
        }

        private void LoadMusicPlaylists()
        {
            string[] categories = { MenuCategory, GameCategory, DefeatCategory };
            for (int i = 0; i < categories.Length; i++) musicPlaylists[categories[i]] = new List<string>();
            if (!Directory.Exists(audioDirectory)) return;
            string[] files = Directory.GetFiles(audioDirectory, "*.mp3", SearchOption.TopDirectoryOnly);
            Array.Sort(files, delegate(string a, string b)
            {
                return StringComparer.CurrentCultureIgnoreCase.Compare(Path.GetFileName(a), Path.GetFileName(b));
            });
            for (int i = 0; i < files.Length; i++)
            {
                string fileName = Path.GetFileName(files[i]);
                if (fileName.StartsWith(MenuCategory, StringComparison.Ordinal)) musicPlaylists[MenuCategory].Add(files[i]);
                else if (fileName.StartsWith(GameCategory, StringComparison.Ordinal)) musicPlaylists[GameCategory].Add(files[i]);
                else if (fileName.StartsWith(DefeatCategory, StringComparison.Ordinal)) musicPlaylists[DefeatCategory].Add(files[i]);
            }
            foreach (KeyValuePair<string, List<string>> pair in musicPlaylists)
                if (pair.Value.Count > 0) MusicAvailable = true;
        }

        public void SetVolumes(double music01, double sfx01)
        {
            musicVolume = Clamp01(music01);
            sfxVolume = Clamp01(sfx01);
            if (musicStream != null) musicStream.SetVolume((float)musicVolume);
        }

        public void SetMusicState(ScreenState state)
        {
            string wanted;
            if (state == ScreenState.MainMenu) wanted = MenuCategory;
            else if (state == ScreenState.Defeat) wanted = DefeatCategory;
            else wanted = GameCategory;
            SwitchPlaylist(wanted);
        }

        private void SwitchPlaylist(string category)
        {
            List<string> next;
            if (!musicPlaylists.TryGetValue(category, out next)) next = new List<string>();
            if (activeCategory == category && activePlaylist == next && musicStream != null && musicStream.IsOpen) return;
            StopMusic();
            activeCategory = category;
            activePlaylist = next;
            activeTrackIndex = -1;
            shuffleBag.Clear();
            if (activePlaylist.Count > 0)
            {
                activeTrackIndex = DrawNextTrackIndex();
                StartActiveTrack();
            }
        }

        private int DrawNextTrackIndex()
        {
            int count = activePlaylist.Count;
            if (count <= 1) return 0;
            if (shuffleBag.Count == 0)
            {
                for (int i = 0; i < count; i++) shuffleBag.Add(i);
                for (int i = count - 1; i > 0; i--)
                {
                    int j = random.Next(i + 1);
                    int t = shuffleBag[i];
                    shuffleBag[i] = shuffleBag[j];
                    shuffleBag[j] = t;
                }
                // Do not replay the previous song immediately when a new shuffled cycle begins.
                if (activeTrackIndex >= 0 && shuffleBag[0] == activeTrackIndex)
                {
                    int t = shuffleBag[0];
                    shuffleBag[0] = shuffleBag[shuffleBag.Count - 1];
                    shuffleBag[shuffleBag.Count - 1] = t;
                }
            }
            int picked = shuffleBag[0];
            shuffleBag.RemoveAt(0);
            return picked;
        }

        private void StopMusic()
        {
            if (musicStream != null)
            {
                musicStream.Dispose();
                musicStream = null;
            }
        }

        private string CachePathFor(string mp3Path)
        {
            return Path.Combine(cacheDirectory, Path.GetFileNameWithoutExtension(mp3Path) + ".wav");
        }

        private void StartActiveTrack()
        {
            StopMusic();
            if (activePlaylist == null || activePlaylist.Count == 0) return;
            if (activeTrackIndex < 0 || activeTrackIndex >= activePlaylist.Count) return;
            string cachePath = CachePathFor(activePlaylist[activeTrackIndex]);
            WaveData data;
            if (!decodedMusic.TryGetValue(cachePath, out data))
            {
                if (!File.Exists(cachePath)) return;
                try { data = WaveData.Load(cachePath); }
                catch { return; }
                decodedMusic[cachePath] = data;
            }
            musicStream = new WaveOutStream(data, (float)musicVolume);
            if (!musicStream.IsOpen)
            {
                musicStream.Dispose();
                musicStream = null;
            }
        }

        public void UpdateMusic()
        {
            if (musicStream == null || activePlaylist == null || activePlaylist.Count == 0) return;
            if (musicStream.Update())
            {
                activeTrackIndex = DrawNextTrackIndex();
                StartActiveTrack();
            }
        }

        public void PlaySfx(string name)
        {
            if (sfxVolume <= 0.001 || name == null) return;
            List<SfxVoice> pool;
            if (!sfxPools.TryGetValue(name, out pool) || pool.Count == 0) return;
            int index = sfxCursor[name];
            sfxCursor[name] = (index + 1) % pool.Count;
            pool[index].Play((float)sfxVolume);
        }

        private static double Clamp01(double value)
        {
            if (value < 0.0) return 0.0;
            if (value > 1.0) return 1.0;
            return value;
        }

        public void Dispose()
        {
            StopMusic();
            foreach (KeyValuePair<string, List<SfxVoice>> pair in sfxPools)
                for (int i = 0; i < pair.Value.Count; i++) pair.Value[i].Dispose();
            sfxPools.Clear();
            decodedMusic.Clear();
        }
    }
}
