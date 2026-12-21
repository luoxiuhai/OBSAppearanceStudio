using System;
using System.IO;
using System.Security.Principal;
using System.Text;

class TokenInfo
{
    static void Main(string[] args)
    {
        string outp = args.Length > 0 ? args[0] : null;
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("Exe=" + System.Reflection.Assembly.GetExecutingAssembly().Location);
        sb.AppendLine("User=" + WindowsIdentity.GetCurrent().Name);
        sb.AppendLine("IsAdmin=" + new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator));
        foreach (IdentityReference r in WindowsIdentity.GetCurrent().Groups)
        {
            try { sb.AppendLine("  group " + r.Translate(typeof(NTAccount)).Value); } catch { sb.AppendLine("  group " + r.Value); }
        }
        try
        {
            WindowsIdentity wi = WindowsIdentity.GetCurrent(true);
            sb.AppendLine("RestrictedToken owner=" + (wi == null ? "null(tok is restricted?)" : wi.Name));
            if (wi != null) sb.AppendLine("  restricted token type: " + wi.Token);
        }
        catch (Exception ex) { sb.AppendLine("restricted check: " + ex.Message); }
        if (outp != null) { try { File.WriteAllText(outp, sb.ToString()); } catch (Exception ex) { sb.AppendLine("write target failed: " + ex.Message); } }
        Console.OutputEncoding = Encoding.UTF8;
        Console.WriteLine(sb.ToString());
    }
}
