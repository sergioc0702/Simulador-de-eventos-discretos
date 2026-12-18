using Microsoft.Win32;
using System;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: AssemblyTitle("Instalador de SIMETRA Education RC1.5.2")]
[assembly: AssemblyVersion("1.0.0.152")]

internal static class Setup
{
    const string Product = "SIMETRA Education RC1.5.2";
    const string Binary = "Simulador.Desktop.exe";
    static Stream Resource(string name) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(name); }
    static string Target(string root) { return Path.Combine(root, Binary); }

    const string Apps = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Simetra.Education.152";
    const string Extension = @"Software\Classes\.simetra";
    const string Id = "Simetra.Education.Project.152";
    const string TypeKey = @"Software\Classes\" + Id;
    const string Command = TypeKey + @"\shell\open\command";
    const string Choices = Extension + @"\OpenWithProgids";
    static string Quote(string value) { return "\"" + value + "\""; }
    static string Opener(string root) { return Quote(Target(root)) + " \"%1\""; }
    static string Cleaner(string root) { return Path.Combine(root, "Desinstalar.exe"); }

    [System.Runtime.InteropServices.DllImport("shell32.dll")]
    static extern void SHChangeNotify(int eventId, int flags, IntPtr first, IntPtr second);

    static string Read(RegistryKey hive, string path, string name = "")
    {
        using (var key = hive.OpenSubKey(path))
            return key == null ? null : key.GetValue(name) as string;
    }

    static void Register(RegistryKey hive, string root)
    {
        using (var app = hive.CreateSubKey(Apps))
        {
            app.SetValue("InstallLocation", root);
            app.SetValue("DisplayName", Product);
            app.SetValue("DisplayVersion", "1.0.0-RC1.5.2");
            app.SetValue("DisplayIcon", Quote(Target(root)) + ",0");
            app.SetValue("UninstallString", Quote(Cleaner(root)));
            app.SetValue("NoModify", 1);
            app.SetValue("NoRepair", 1);
        }
        using (var key = hive.CreateSubKey(Command)) key.SetValue("", Opener(root));
        using (var key = hive.CreateSubKey(TypeKey)) key.SetValue("", "Proyecto de SIMETRA");
        using (var key = hive.CreateSubKey(TypeKey + @"\DefaultIcon")) key.SetValue("", Quote(Target(root)) + ",0");
        using (var key = hive.CreateSubKey(Choices)) key.SetValue(Id, "");
        using (var key = hive.CreateSubKey(Extension))
            if (key.GetValue("") == null) key.SetValue("", Id);
        if (hive == Registry.CurrentUser) SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
    }

    static void Unregister(RegistryKey hive, string root)
    {
        if (Read(hive, Apps, "InstallLocation") == root) hive.DeleteSubKeyTree(Apps);
        if (Read(hive, Command) != Opener(root)) return;
        using (var key = hive.OpenSubKey(Choices, true))
            if (key != null) key.DeleteValue(Id, false);
        using (var key = hive.OpenSubKey(Extension, true))
            if (key != null && Equals(key.GetValue(""), Id)) key.DeleteValue("");
        foreach (var path in new[] { Choices, Extension })
        {
            using (var key = hive.OpenSubKey(path))
                if (key == null || key.ValueCount + key.SubKeyCount != 0) continue;
            hive.DeleteSubKey(path, false);
        }
        hive.DeleteSubKeyTree(TypeKey);
        if (hive == Registry.CurrentUser) SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
    }

    static void Install(string root, string link, string desktop, RegistryKey hive)
    {
        if (Directory.Exists(root) || File.Exists(link))
            throw new IOException("La carpeta o el acceso directo ya existe. Revisa la instalación anterior.");
        var temp = root + "-" + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(temp);
        try
        {
            using (var zip = new ZipArchive(Resource("Payload"), ZipArchiveMode.Read))
                zip.ExtractToDirectory(temp);
            if (!File.Exists(Target(temp))) throw new IOException("Falta el ejecutable de SIMETRA.");
            File.Copy(Application.ExecutablePath, Cleaner(temp));
            Directory.Move(temp, root);
        }
        finally
        {
            if (Directory.Exists(temp)) Directory.Delete(temp, true);
        }
        try
        {
            Shortcut(root, link);
            if (!File.Exists(desktop)) Shortcut(root, desktop);
            Register(hive, root);
        }
        catch
        {
            Remove(root, link, desktop, hive);
            throw;
        }
    }

    static void Shortcut(string root, string link)
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic shortcut = shell.CreateShortcut(link);
        shortcut.TargetPath = Target(root);
        shortcut.WorkingDirectory = root;
        shortcut.Save();
    }

    static bool Unchanged(ZipArchiveEntry entry, string file)
    {
        if (!File.Exists(file) || new FileInfo(file).Length != entry.Length) return false;
        using (var original = entry.Open())
        using (var current = File.OpenRead(file))
        using (var hash = System.Security.Cryptography.SHA256.Create())
            return hash.ComputeHash(original).SequenceEqual(hash.ComputeHash(current));
    }

    static void Remove(string root, string link, string desktop, RegistryKey hive)
    {
        if (!File.Exists(Target(root))) throw new IOException("No se encontró SIMETRA en esta carpeta.");
        using (var zip = new ZipArchive(Resource("Payload"), ZipArchiveMode.Read))
        {
            var files = zip.Entries.Where(e => e.Name.Length != 0).ToArray();
            if (!Unchanged(files.Single(e => e.FullName == Binary), Target(root)))
                throw new IOException("El ejecutable corresponde a otra compilación. Usa su instalador.");
            foreach (var entry in files.OrderBy(e => e.FullName == Binary))
            {
                var file = Path.GetFullPath(Path.Combine(root, entry.FullName));
                if (!file.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    throw new IOException("Ruta de instalación no válida.");
                for (var parent = new DirectoryInfo(Path.GetDirectoryName(file)); parent != null; parent = parent.Parent)
                {
                    if (parent.Exists && (parent.Attributes & FileAttributes.ReparsePoint) != 0)
                        throw new IOException("La carpeta contiene un enlace. Revisa la instalación.");
                    if (parent.FullName == root) break;
                }
                if (!Unchanged(entry, file)) continue;
                File.Delete(file);
                var dir = Path.GetDirectoryName(file);
                while (dir != root && !Directory.EnumerateFileSystemEntries(dir).Any())
                {
                    Directory.Delete(dir);
                    dir = Path.GetDirectoryName(dir);
                }
            }
        }
        Unregister(hive, root);
        RemoveShortcut(root, link);
        RemoveShortcut(root, desktop);
        var cleaner = Cleaner(root);
        if (String.Equals(cleaner, Application.ExecutablePath, StringComparison.OrdinalIgnoreCase))
        {
            // Windows locks the image until the process exits.
            var pending = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".tmp");
            File.Move(cleaner, pending);
            try { File.Delete(pending); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        else if (File.Exists(cleaner))
        {
            bool original;
            using (var hash = System.Security.Cryptography.SHA256.Create())
            using (var source = File.OpenRead(Application.ExecutablePath))
            using (var copy = File.OpenRead(cleaner))
                original = hash.ComputeHash(source).SequenceEqual(hash.ComputeHash(copy));
            if (original) File.Delete(cleaner);
        }
        if (!Directory.EnumerateFileSystemEntries(root).Any()) Directory.Delete(root);
    }

    static void RemoveShortcut(string root, string link)
    {
        if (File.Exists(link))
        {
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            if (String.Equals((string)shell.CreateShortcut(link).TargetPath, Target(root), StringComparison.OrdinalIgnoreCase))
                File.Delete(link);
        }
    }

    static int Test()
    {
        var test = Path.Combine(Path.GetTempPath(), "Simetra-" + Guid.NewGuid().ToString("N"));
        var root = Path.Combine(test, "Simulación educativa");
        var desktop = Path.Combine(test, "desktop.lnk");
        var branch = @"Software\Simetra.Test." + Guid.NewGuid().ToString("N");
        var link = Path.Combine(test, "test.lnk");
        using (var hive = Registry.CurrentUser.CreateSubKey(branch))
        try
        {
            Install(root, link, desktop, hive);
            if (!File.Exists(Path.Combine(root, "Desinstalar.exe"))) return 5;
            if (!File.Exists(link) || !File.Exists(Target(root))) return 2;
            try { Install(root, link, desktop, hive); return 3; } catch (IOException) { }
            if (!File.Exists(desktop) || Read(hive, Apps, "UninstallString") != Quote(Cleaner(root))
                || Read(hive, Extension) != Id || Read(hive, Command) != "\"" + Target(root) + "\" \"%1\""
                || Read(hive, Choices, Id) == null || Read(hive, @"Software\Classes\.json") != null) return 6;
            using (var key = hive.CreateSubKey(Extension)) key.SetValue("", "Other.App");
            var project = Path.Combine(root, "clase.sim.json");
            File.WriteAllText(project, "prueba");
            Remove(root, link, desktop, hive);
            if (File.Exists(Target(root)) || File.Exists(link) || File.ReadAllText(project) != "prueba") return 4;
            if (File.Exists(desktop) || Read(hive, Extension) != "Other.App" || Read(hive, Command) != null
                || Read(hive, Apps, "UninstallString") != null || Read(hive, Choices, Id) != null) return 7;
            Register(hive, root);
            if (Read(hive, Extension) != "Other.App") return 8;
            Unregister(hive, root);
            File.Delete(project);
            Directory.Delete(root);
            Directory.Delete(test);
            return 0;
        }
        catch (Exception ex) { File.WriteAllText(test + ".log", ex.ToString()); return 1; }
        finally { Registry.CurrentUser.DeleteSubKeyTree(branch); }
    }

    [STAThread]
    static int Main(string[] args)
    {
        if (args.SequenceEqual(new[] { "--self-test" })) return Test();
        Application.EnableVisualStyles();
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", Product);
        var link = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Product + ".lnk");
        var desktop = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Product + ".lnk");
        var hive = Registry.CurrentUser;
        bool installed = File.Exists(Target(root));
        using (var form = new Form { Text = Product, ClientSize = new Size(680, 360),
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath), BackColor = Color.White,
            Font = new Font("Segoe UI", 10), StartPosition = FormStartPosition.CenterScreen,
            MaximizeBox = false, FormBorderStyle = FormBorderStyle.FixedDialog })
        using (var stream = Resource("Artwork"))
        using (var art = Image.FromStream(stream))
        {
            var navy = Color.FromArgb(16, 42, 67);
            var side = new Panel { Width = 260, Dock = DockStyle.Left };
            side.Paint += (sender, e) => e.Graphics.DrawImage(art, 0, 0, side.Width, side.Width * 3 / 2);
            var title = new Label { Text = installed ? "Desinstalar SIMETRA" : "Instalar SIMETRA",
                ForeColor = navy, Font = new Font("Segoe UI", 18, FontStyle.Bold), Bounds = new Rectangle(286, 32, 380, 46) };
            var detail = new Label { Text = "Education   ·   1.0.0-RC1.5.2   ·   Windows x64\r\n\r\n" +
                (installed ? "Cierra SIMETRA antes de continuar. Se conservarán tus proyectos y preferencias."
                 : "Solo para tu usuario. Accesos en Inicio y escritorio. Abre proyectos .simetra con doble clic.") +
                "\r\n\r\n" + root, ForeColor = navy, Bounds = new Rectangle(290, 88, 360, 182) };
            var go = new Button { Text = installed ? "Desinstalar" : "Instalar", BackColor = navy, ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat, Bounds = new Rectangle(515, 286, 134, 40) };
            var cancel = new Button { Text = "Cancelar", Bounds = new Rectangle(385, 286, 120, 40), DialogResult = DialogResult.Cancel };
            form.Controls.AddRange(new Control[] { side, title, detail, go, cancel });
            form.CancelButton = cancel;
            form.FormClosing += (sender, e) => { if (!go.Enabled) e.Cancel = true; };
            go.Click += async (sender, e) =>
            {
                cancel.Enabled = go.Enabled = false;
                go.Text = "Espera…";
                try
                {
                    await Task.Run(() => { if (installed) Remove(root, link, desktop, hive); else Install(root, link, desktop, hive); });
                    MessageBox.Show(form, installed ? "Se retiró SIMETRA." : "Abre SIMETRA Education RC1.5.2 desde Inicio.", Product);
                }
                catch (Exception ex) { MessageBox.Show(form, ex.Message, Product, MessageBoxButtons.OK, MessageBoxIcon.Error); }
                go.Enabled = true;
                form.Close();
            };
            Application.Run(form);
        }
        return 0;
    }
}
