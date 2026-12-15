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
            if (string.IsNullOrWhiteSpace(folder)) throw new IOException("无法定位当前用户的启动目录");
            if (!File.Exists(Shortcut)) return;
            WithLink(link =>
            {
                string saved = link.TargetPath;
                if (!string.Equals(Path.GetFileName(saved), "desktoppet.exe", StringComparison.OrdinalIgnoreCase)
                    || !string.IsNullOrEmpty((string)link.Arguments))
                    throw new IOException("启动目录已有同名快捷方式，请先检查它的目标");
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
                    throw new IOException("请从 desktoppet.exe 设置开机启动");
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
            if (Enabled != enable) Error ??= "未能保存启动设置，请检查目录权限";
        }
        catch (Exception ex) { Error = ex.Message; }
    }
}
