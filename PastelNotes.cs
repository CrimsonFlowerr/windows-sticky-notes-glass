using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Xml.Serialization;

[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]

public sealed class CheckItem
{
    public string Text { get; set; }
    public bool Done { get; set; }
}

public sealed class Note
{
    public string Title { get; set; }
    public string Text { get; set; }
    public string Kind { get; set; }
    public string Shape { get; set; }
    public string Mode { get; set; }
    public string Today { get; set; }
    public string Later { get; set; }
    public int Number { get; set; }
    public DateTime? DeletedAt { get; set; }

    [XmlIgnore]
    public string DisplayTitle
    {
        get { return string.IsNullOrWhiteSpace(Title) ? "Untitled " + Mode.ToLowerInvariant() + " " + Number : Title.Trim(); }
    }

    public bool ShouldSerializeKind() { return false; }
    public int Tone { get; set; }
    public double Left { get; set; }
    public double Top { get; set; }
    public List<CheckItem> Items { get; set; }

    public Note()
    {
        Items = new List<CheckItem>();
        Left = Top = double.NaN;
    }
}


internal sealed class Notebook : Application
{
    private readonly XmlSerializer serializer = new XmlSerializer(typeof(List<Note>));
    private readonly string directory = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PastelNotes");
    private readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
    private readonly Dictionary<Note, NoteWindow> windows = new Dictionary<Note, NoteWindow>();
    private List<Note> notes;
    private DockWindow dock;
    private System.Windows.Forms.NotifyIcon tray;
    private System.Drawing.Icon symbol;
    private RegisteredWaitHandle activation;

    public ImageSource Icon { get; private set; }

    [STAThread]
    private static void Main()
    {
        bool firstInstance;
        using (var instance = new Mutex(true, @"Local\PastelNotes", out firstInstance))
        using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\PastelNotes.ShowDock"))
        {
            if (!firstInstance)
            {
                show.Set();
                return;
            }
            var application = new Notebook();
            application.activation = ThreadPool.RegisterWaitForSingleObject(show, delegate
            {
                application.Dispatcher.BeginInvoke(new Action(application.ShowDock));
            }, null, Timeout.Infinite, false);
            application.Run();
        }
    }

    private string DataPath { get { return System.IO.Path.Combine(directory, "notes.xml"); } }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        try
        {
            notes = ReadNotes();
        }
        catch (Exception error)
        {
            MessageBox.Show("Could not open the saved notes at " + DataPath + Environment.NewLine +
                error.Message, "Pastel Notes");
            Shutdown(1);
            return;
        }

        int number = 0;
        foreach (var note in notes)
            number = Math.Max(number, note.Number);
        foreach (var note in notes)
        {
            if (note.Number <= 0)
                note.Number = ++number;
            if (string.IsNullOrEmpty(note.Shape))
                note.Shape = note.Kind == "Heart" ? "Heart" : "Rounded";
            if (string.IsNullOrEmpty(note.Mode))
                note.Mode = note.Kind == "Checklist" ? "Checklist" : "Note";
        }

        timer.Tick += delegate { Save(); };
        symbol = System.Drawing.Icon.ExtractAssociatedIcon(typeof(Notebook).Assembly.Location);
        Icon = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(symbol.Handle, Int32Rect.Empty,
            System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
        tray = new System.Windows.Forms.NotifyIcon { Icon = symbol, Text = "Pastel Notes", Visible = true };
        var menu = new System.Windows.Forms.ContextMenuStrip();
        menu.Items.Add("Open notes dock", null, delegate { ShowDock(); });
        menu.Items.Add("New note", null, delegate { ShowDock(); dock.CreateNote(); });
        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        menu.Items.Add("Quit Pastel Notes", null, delegate { Shutdown(); });
        tray.ContextMenuStrip = menu;
        tray.MouseClick += delegate(object sender, System.Windows.Forms.MouseEventArgs args)
        {
            if (args.Button == System.Windows.Forms.MouseButtons.Left)
                ShowDock();
        };
        SessionEnding += delegate { if (timer.IsEnabled) Save(); };
        ShowDock();
    }

    private List<Note> ReadNotes()
    {
        try
        {
            using (var stream = File.OpenRead(DataPath))
                return (List<Note>)serializer.Deserialize(stream);
        }
        catch (FileNotFoundException) { return new List<Note>(); }
        catch (DirectoryNotFoundException) { return new List<Note>(); }
    }

    public void ShowDock()
    {
        if (notes == null)
            return;
        if (dock == null)
        {
            dock = new DockWindow(this);
            dock.Closed += delegate { dock = null; };
        }
        dock.Refresh();
        dock.Show();
        dock.Activate();
    }

    public const int RecycleCapacity = 20;

    public IEnumerable<Note> Notes { get { return notes.Where(note => !note.DeletedAt.HasValue); } }

    public IEnumerable<Note> Recycled
    {
        get { return notes.Where(note => note.DeletedAt.HasValue).OrderByDescending(note => note.DeletedAt).ThenByDescending(note => note.Number); }
    }

    public string Status(Note note)
    {
        NoteWindow window;
        if (!windows.TryGetValue(note, out window))
            return "Closed";
        return window.IsVisible ? "Open" : "Minimized";
    }

    public void Open(Note note)
    {
        NoteWindow window;
        if (!windows.TryGetValue(note, out window))
        {
            window = new NoteWindow(this, note);
            windows.Add(note, window);
            window.Closed += delegate
            {
                windows.Remove(note);
                if (!note.DeletedAt.HasValue)
                    RefreshDock();
            };
        }
        window.Show();
        window.Activate();
        RefreshDock();
    }

    public void Create(string shape, string mode, int tone, double left, double top)
    {
        int number = 0;
        foreach (var prior in notes)
            number = Math.Max(number, prior.Number);
        if (double.IsNaN(left) || double.IsNaN(top))
        {
            var work = SystemParameters.WorkArea;
            int offset = (windows.Count % 7) * 24;
            var dimensions = NoteShape.Find(shape);
            left = Math.Max(work.Left, work.Right - dimensions.Width - 32 - offset);
            top = Math.Min(work.Top + 48 + offset, Math.Max(work.Top, work.Bottom - dimensions.Height));
        }
        var note = new Note { Number = number + 1, Shape = shape, Mode = mode, Tone = tone, Left = left, Top = top };
        notes.Add(note);
        Open(note);
        Changed();
    }

    public void Minimize(NoteWindow window)
    {
        window.Hide();
        RefreshDock();
    }

    public void Recycle(Note note)
    {
        Recycle(new[] { note });
    }

    public void Recycle(IEnumerable<Note> selection)
    {
        var batch = selection.Where(note => !note.DeletedAt.HasValue).ToArray();
        if (batch.Length == 0)
            return;

        DateTime deletedAt = DateTime.UtcNow;
        foreach (var note in batch)
        {
            note.DeletedAt = deletedAt;
            NoteWindow window;
            if (windows.TryGetValue(note, out window))
                window.Close();
        }
        var expired = new HashSet<Note>(Recycled.Skip(RecycleCapacity));
        notes.RemoveAll(expired.Contains);
        Changed();
        RefreshDock();
    }
    public void Restore(Note note)
    {
        note.DeletedAt = null;
        Changed();
        RefreshDock();
    }

    public void DeletePermanently(IEnumerable<Note> selection)
    {
        var batch = new HashSet<Note>(selection);
        if (notes.RemoveAll(note => note.DeletedAt.HasValue && batch.Contains(note)) > 0)
        {
            Changed();
            RefreshDock();
        }
    }
    public void RefreshDock()
    {
        if (dock != null && dock.IsVisible)
            dock.Refresh();
    }

    public void Changed()
    {
        timer.Stop();
        timer.Start();
    }

    private void Save()
    {
        timer.Stop();
        try
        {
            Directory.CreateDirectory(directory);
            string temporary = DataPath + ".tmp";
            using (var stream = File.Create(temporary))
            {
                serializer.Serialize(stream, notes);
                stream.Flush(true);
            }
            if (File.Exists(DataPath))
                File.Replace(temporary, DataPath, null);
            else
                File.Move(temporary, DataPath);
        }
        catch (Exception error)
        {
            MessageBox.Show("Could not save your notes." + Environment.NewLine + error.Message, "Pastel Notes");
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (timer.IsEnabled)
            Save();
        if (activation != null)
            activation.Unregister(null);
        if (tray != null)
        {
            tray.Visible = false;
            tray.ContextMenuStrip.Dispose();
            tray.Dispose();
        }
        if (symbol != null)
            symbol.Dispose();
        base.OnExit(e);
    }
}




