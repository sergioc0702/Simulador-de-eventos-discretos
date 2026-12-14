using System;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: AssemblyTitle("Instalador de SIMETRA Education RC1.5.1")]
[assembly: AssemblyVersion("1.0.0.151")]

internal static class Setup
{
    const string Product = "SIMETRA Education RC1.5.1";
    const string Binary = "Simulador.Desktop.exe";
    static Stream Resource(string name) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(name); }
    static string Target(string root) { return Path.Combine(root, Binary); }

    static void Install(string root, string link)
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
            Directory.Move(temp, root);
        }
        finally
        {
            if (Directory.Exists(temp)) Directory.Delete(temp, true);
        }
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

    static void Remove(string root, string link)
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
        if (!Directory.EnumerateFileSystemEntries(root).Any()) Directory.Delete(root);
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
        var root = Path.Combine(test, "app");
        var link = Path.Combine(test, "test.lnk");
        try
        {
            Install(root, link);
            if (!File.Exists(link) || !File.Exists(Target(root))) return 2;
            try { Install(root, link); return 3; } catch (IOException) { }
            var project = Path.Combine(root, "clase.sim.json");
            File.WriteAllText(project, "prueba");
            Remove(root, link);
            if (File.Exists(Target(root)) || File.Exists(link) || File.ReadAllText(project) != "prueba") return 4;
            File.Delete(project);
            Directory.Delete(root);
            Directory.Delete(test);
            return 0;
        }
        catch (Exception ex) { File.WriteAllText(test + ".log", ex.ToString()); return 1; }
    }

    [STAThread]
    static int Main(string[] args)
    {
        if (args.SequenceEqual(new[] { "--self-test" })) return Test();
        Application.EnableVisualStyles();
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", Product);
        var link = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Product + ".lnk");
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
            var detail = new Label { Text = "Education   ·   1.0.0-RC1.5.1   ·   Windows x64\r\n\r\n" +
                (installed ? "Cierra SIMETRA antes de continuar. Se conservarán tus proyectos y preferencias."
                 : "Solo para tu usuario. Encontrarás SIMETRA en el menú Inicio. Guarda este instalador para desinstalar.") +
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
                    await Task.Run(() => { if (installed) Remove(root, link); else Install(root, link); });
                    MessageBox.Show(form, installed ? "Se retiró SIMETRA." : "Abre SIMETRA Education RC1.5.1 desde Inicio.", Product);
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
