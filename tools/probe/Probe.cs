using System;
using System.IO;
using System.Text;

class Probe
{
    static void Try(string label, Action act)
    {
        try { act(); Console.WriteLine("OK   " + label); }
        catch (Exception ex) { Console.WriteLine("FAIL " + label + " -> " + ex.GetType().Name + ": " + ex.Message); }
    }
    static void Main()
    {
        Console.WriteLine("User=" + Environment.UserName + " Temp=" + Path.GetTempPath());
        string local = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OBSAppearanceStudio");
        string roami = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "obs-studio");
        Console.WriteLine("local=" + local);
        Try("create local data dir", delegate { Directory.CreateDirectory(local); });
        Try("write local probe.txt", delegate { File.WriteAllText(Path.Combine(local, "probe.txt"), "hi"); });
        Try("create local subdir downloads", delegate { Directory.CreateDirectory(Path.Combine(local, "downloads")); });
        string themes = Path.Combine(roami, "themes");
        Try("write themes probe.tmp", delegate { File.WriteAllBytes(Path.Combine(themes, "ObsStudio_probe.tmp"), new byte[] { 1, 2, 3 }); });
        Try("write themes .ovt", delegate { File.WriteAllText(Path.Combine(themes, "OBSAppearanceStudio_Font_Probe.ovt"), "test"); });
        Try("write themes .ovt.tmp", delegate { File.WriteAllText(Path.Combine(themes, "OBSAppearanceStudio_Font_Probe.ovt.tmp"), "test"); });
        Try("write roami probe.txt", delegate { File.WriteAllText(Path.Combine(roami, "ObsStudio_probe.txt"), "hi"); });
        Try("delete themes probe.tmp", delegate { File.Delete(Path.Combine(themes, "ObsStudio_probe.tmp")); });
        Try("delete themes .ovt", delegate { File.Delete(Path.Combine(themes, "OBSAppearanceStudio_Font_Probe.ovt")); });
        Try("delete themes .ovt.tmp", delegate { File.Delete(Path.Combine(themes, "OBSAppearanceStudio_Font_Probe.ovt.tmp")); });
        Try("write localappdata new dir other name", delegate { Directory.CreateDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ObsStudioProbeX")); });
        Try("write temp probe.bin", delegate { File.WriteAllBytes(Path.Combine(Path.GetTempPath(), "obs_probe.bin"), new byte[] { 1 }); });
    }
}
