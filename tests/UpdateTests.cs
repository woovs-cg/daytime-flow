using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using GradientWallpaper;

#if CANDIDATE
[assembly:System.Reflection.AssemblyVersion("1.10.0.0")]
#else
[assembly:System.Reflection.AssemblyVersion("1.9.0.0")]
#endif

internal static class UpdateTests
{
    private static AppUpdate Parse(string json)
    {
        using (var data = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            return AppUpdate.Parse(data, AppUpdate.Current);
    }

    private static void Reject(Action action)
    {
        try { action(); }
        catch (InvalidDataException) { return; }
        throw new Exception("Invalid update accepted");
    }

    private static int Main(string[] args)
    {
#if CANDIDATE
        if (args.Length != 3 || args[2] != "--tray") return 1;
        return AppUpdate.Acknowledge(args) ? 0 : 1;
#else
        var bytes = File.ReadAllBytes("candidate.exe");
        string digest;
        using (var sha = SHA256.Create())
            digest = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        string json = @"{""tag_name"":""v1.10.0"",""draft"":false,""prerelease"":false,
            ""assets"":[{""name"":""DaytimeFlow.exe"",""browser_download_url"":
            ""https://github.com/woovs-cg/daytime-flow/releases/download/v1.10.0/DaytimeFlow.exe"",
            ""size"":SIZE,""digest"":""sha256:HASH""}]}".Replace("SIZE", bytes.Length.ToString()).Replace("HASH", digest);
        if (Parse(json.Replace("false", "true")) != null || Parse(json.Replace("1.10.0", "1.9.0")) != null ||
            Parse(json.Replace("1.10.0", "1.8")) != null) throw new Exception("Version comparison failed");
        Reject(() => Parse(json.Replace("github.com", "example.org")));
        Reject(() => Parse(json.Replace("sha256:", "")));
        var update = Parse(json);
        if (update.Notes(false) != "") throw new Exception("Missing notes");
        var bilingual = Parse(json.Insert(1, @"""body"":""## Русский\n- **Новое**\n## English\n- [New](https://example.org)"","));
        if (bilingual.Notes(true) != "• Новое" || bilingual.Notes(false) != "• New")
            throw new Exception("Release note selection failed");
        if (AppUpdate.PlainText("![image](https://example.org)Test") != "Test")
            throw new Exception("Embedded image handling failed");
        var damaged = (byte[])bytes.Clone();
        damaged[0] ^= 1;
        Reject(() => update.Install(damaged, true));
        Reject(() => Parse(json.Replace("1.10.0", "1.11.0")).Install(bytes, true));
        var path = System.Reflection.Assembly.GetExecutingAssembly().Location;
        var old = File.ReadAllBytes(path);
        try { update.Install(bytes, false); throw new Exception("Unconfirmed startup accepted"); }
        catch (TimeoutException) { }
        if (!Convert.ToBase64String(old).Equals(Convert.ToBase64String(File.ReadAllBytes(path))))
            throw new Exception("Rollback failed");
        update.Install(bytes, true);
        if (!Convert.ToBase64String(bytes).Equals(Convert.ToBase64String(File.ReadAllBytes(path))))
            throw new Exception("Replacement failed");
        Console.WriteLine("Version, origin, digest, rollback and restart checks passed.");
        return 0;
#endif
    }
}
