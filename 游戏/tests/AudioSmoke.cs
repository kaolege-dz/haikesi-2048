using System;
using System.Collections;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using Augment2048;

internal static class AudioSmoke
{
    [DllImport("winmm.dll")]
    private static extern uint waveOutReset(IntPtr hwo);

    private static int failures = 0;

    private static void Check(bool ok, string name)
    {
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name);
        if (!ok) failures++;
    }

    private static object PrivateGet(object target, string field)
    {
        return target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    }

    private static bool StreamOpen(AudioManager audio)
    {
        object stream = PrivateGet(audio, "musicStream");
        if (stream == null) return false;
        return (bool)stream.GetType().GetProperty("IsOpen").GetValue(stream, null);
    }

    private static bool FinishCurrentTrackNow(AudioManager audio)
    {
        object stream = PrivateGet(audio, "musicStream");
        if (stream == null) return false;
        object wave = PrivateGet(stream, "wave");
        Array samples = (Array)wave.GetType().GetField("Samples").GetValue(wave);
        stream.GetType().GetField("readOffset", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(stream, samples.Length);
        IntPtr handle = (IntPtr)PrivateGet(stream, "handle");
        waveOutReset(handle);
        Thread.Sleep(80);
        audio.UpdateMusic();
        return true;
    }

    [STAThread]
    public static int Main(string[] args)
    {
        try
        {
            string baseDir = args.Length > 0 ? args[0] : ".";
            using (AudioManager audio = new AudioManager(baseDir, 2026))
            {
                audio.SetVolumes(0.0, 0.0);
                Check(audio.MusicAvailable, "music playlists loaded");
                Check(audio.MusicSummary == "主菜单 3 / 游戏中 8 / 失败 2", "classified playlists contain 3 + 8 + 2 tracks");

                audio.SetMusicState(ScreenState.MainMenu);
                string menuTrack = audio.CurrentTrackName;
                Check(audio.CurrentCategory == "主菜单" && menuTrack.StartsWith("主菜单"), "main menu starts menu playlist");
                Check(StreamOpen(audio), "menu track opened on waveOut device");
                var menuCycle = new System.Collections.Generic.HashSet<string>();
                menuCycle.Add(menuTrack);
                string previousMenu = menuTrack;
                for (int i = 0; i < 2; i++)
                {
                    FinishCurrentTrackNow(audio);
                    Check(audio.CurrentTrackName != previousMenu, "shuffle cycle does not immediately repeat menu track " + (i + 1));
                    menuCycle.Add(audio.CurrentTrackName);
                    previousMenu = audio.CurrentTrackName;
                }
                Check(menuCycle.Count == 3, "first shuffled menu cycle visits all three candidates exactly once");
                FinishCurrentTrackNow(audio);
                Check(audio.CurrentTrackName != previousMenu && audio.CurrentTrackName.StartsWith("主菜单"), "new menu shuffle cycle avoids immediate repeat");

                audio.SetMusicState(ScreenState.Playing);
                string gameTrack = audio.CurrentTrackName;
                Check(audio.CurrentCategory == "游戏中" && gameTrack.StartsWith("游戏中"), "playing switches to game playlist");
                Check(StreamOpen(audio), "game track opened on waveOut device");
                audio.SetMusicState(ScreenState.AugmentChoice);
                audio.SetMusicState(ScreenState.ChoosingCarryCell);
                audio.SetMusicState(ScreenState.Shop);
                audio.SetMusicState(ScreenState.Tutorial);
                audio.SetMusicState(ScreenState.Victory);
                Check(audio.CurrentCategory == "游戏中" && audio.CurrentTrackName == gameTrack, "run, shop, tutorial and victory keep current game track");

                audio.SetMusicState(ScreenState.Defeat);
                string firstFailure = audio.CurrentTrackName;
                Check(audio.CurrentCategory == "失败" && firstFailure.StartsWith("失败音乐"), "defeat immediately switches to failure playlist");
                Check(StreamOpen(audio), "failure track opened on waveOut device");
                Check(FinishCurrentTrackNow(audio), "current failure track can reach end");
                string secondFailure = audio.CurrentTrackName;
                Check(secondFailure.StartsWith("失败音乐") && secondFailure != firstFailure, "track ending advances to next track in playlist");
                Check(StreamOpen(audio), "next failure track opened");
                Check(FinishCurrentTrackNow(audio), "last failure track can reach end");
                Check(audio.CurrentTrackName == firstFailure && StreamOpen(audio), "last track loops back to first and reopens audio");

                audio.SetMusicState(ScreenState.MainMenu);
                Check(audio.CurrentCategory == "主菜单" && audio.CurrentTrackName.StartsWith("主菜单") && StreamOpen(audio), "return to menu stops failure track and randomizes menu playlist start again");
                audio.SetMusicState(ScreenState.Playing);
                Check(audio.CurrentCategory == "游戏中" && audio.CurrentTrackName.StartsWith("游戏中") && StreamOpen(audio), "retry randomizes game playlist start without crossing candidates");

                audio.PlaySfx("merge");
                FieldInfo poolsField = typeof(AudioManager).GetField("sfxPools", BindingFlags.Instance | BindingFlags.NonPublic);
                IDictionary pools = (IDictionary)poolsField.GetValue(audio);
                Check(pools.Count == 12, "all 12 generated WAV effects opened on waveOut");
                bool allOpen = true;
                foreach (DictionaryEntry entry in pools)
                {
                    IList voices = (IList)entry.Value;
                    foreach (object voice in voices)
                        if (!(bool)voice.GetType().GetProperty("IsOpen").GetValue(voice, null)) allOpen = false;
                }
                Check(allOpen, "all independent SFX voices are open");
            }
            Console.WriteLine(failures == 0 ? "AUDIO_TESTS_PASSED" : "AUDIO_TESTS_FAILED");
            return failures == 0 ? 0 : 1;
        }
        catch (Exception ex)
        {
            Console.WriteLine("EXCEPTION " + ex.GetType().FullName + ": " + ex.Message);
            if (ex.InnerException != null) Console.WriteLine("INNER " + ex.InnerException.Message);
            return 2;
        }
    }
}
