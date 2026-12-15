using System.Runtime.InteropServices;

namespace DesktopPet;

// Manage only our own per-user shortcut. Reading settings never creates a shortcut.
internal sealed class LoginStart
{
    readonly string folder;
    readonly string target;
    string Shortcut => Path.Combine(folder, "desktoppet.lnk");
    public bool Enabled { get; private set; }
    public string? Error { get; private set; }

    public LoginStart(string? folder = null, string? executable = null)
    {
        this.folder = folder ?? Environment.GetFolderPath(Environment.SpecialFolder.Startup);
        target = executable ?? Application.ExecutablePath;
        Refresh();
    }

    void WithLink(Action<dynamic> action)
    {
        var type = Type.GetTypeFromProgID("WScript.Shell", throwOnError: true)!;
        object shell = Activator.CreateInstance(type)!;
        try
        {
            object link = ((dynamic)shell).CreateShortcut(Shortcut);
            try { action(link); }
            finally { Marshal.FinalReleaseComObject(link); }
        }
        finally { Marshal.FinalReleaseComObject(shell); }
    }

    public void Refresh()
    {
        Enabled = false;
        Error = null;
        try
        {
            if (string.IsNullOrWhiteSpace(folder)) throw new IOException(T("err.bootFolder"));
            if (!File.Exists(Shortcut)) return;
            WithLink(link =>
            {
                string saved = link.TargetPath;
                if (!string.Equals(Path.GetFileName(saved), "desktoppet.exe", StringComparison.OrdinalIgnoreCase)
                    || !string.IsNullOrEmpty((string)link.Arguments))
                    throw new IOException(T("err.bootOther"));
                Enabled = string.Equals(saved, target, StringComparison.OrdinalIgnoreCase);
            });
        }
        catch (Exception ex) { Error = ex.Message; }
    }

    public void Toggle()
    {
        Refresh();
        if (Error != null) return;
        bool enable = !Enabled;
        try
        {
            if (enable)
            {
                if (!string.Equals(Path.GetFileName(target), "desktoppet.exe", StringComparison.OrdinalIgnoreCase))
                    throw new IOException(T("err.bootExe"));
                Directory.CreateDirectory(folder);
                WithLink(link =>
                {
                    link.TargetPath = target;
                    link.WorkingDirectory = Path.GetDirectoryName(target);
                    link.Description = "desktoppet";
                    link.Save();
                });
            }
            else File.Delete(Shortcut);
            Refresh();
            if (Enabled != enable) Error ??= T("err.bootAccess");
        }
        catch (Exception ex) { Error = ex.Message; }
    }
}
