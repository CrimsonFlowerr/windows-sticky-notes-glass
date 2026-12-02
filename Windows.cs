using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

internal sealed class DockWindow : Window
{
    private readonly Notebook notebook;
    private readonly StackPanel rows = new StackPanel();
    private readonly Button create;
    private readonly Button recycle;
    private readonly TextBlock listTitle;
    private readonly Grid surface = new Grid();
    private readonly DockPanel layout;
    private Border confirmation;
    private bool showingRecycle;
    private readonly HashSet<Note> selected = new HashSet<Note>();
    private Note[] visibleNotes = new Note[0];
    private readonly Button selectAll;
    private readonly Button selectionAction;
    private readonly Button emptyBin;

    public DockWindow(Notebook notebook)
    {
        this.notebook = notebook;
        Glass.SetWindow(this, notebook, 445, 498);
        Title = "Pastel Notes";
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        layout = new DockPanel { Margin = new Thickness(22) };
        surface.Children.Add(layout);
        Content = new Border
        {
            Child = surface, Background = Glass.Brush("#FFF8F5FC"), CornerRadius = new CornerRadius(25),
            BorderThickness = new Thickness(1), BorderBrush = Glass.Brush("#D9CBE5")
        };
        var banner = new DockPanel { Background = Brushes.Transparent, Margin = new Thickness(0, 0, 0, 18) };
        DockPanel.SetDock(banner, Dock.Top);
        layout.Children.Add(banner);
        Glass.Drag(this, banner);
        var hide = Glass.IconButton("Close dock", Glass.CloseSymbol, 27, 25);
        hide.Background = Glass.Wash;
        hide.Click += delegate { DismissConfirmation(); Hide(); };
        DockPanel.SetDock(hide, Dock.Right);
        banner.Children.Add(hide);
        var icon = new Image { Source = notebook.Icon, Width = 30, Height = 30, Margin = new Thickness(0, 0, 8, 0) };
        DockPanel.SetDock(icon, Dock.Left);
        banner.Children.Add(icon);
        var title = Glass.Text("Pastel Notes", 22, Glass.Ink);
        title.FontWeight = FontWeights.SemiBold;
        banner.Children.Add(title);

        var actions = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        DockPanel.SetDock(actions, Dock.Top);
        layout.Children.Add(actions);
        create = Glass.Button(Glass.IconLabel(Glass.PlusSymbol, "New note"), "New note", 103, 32);
        create.Background = Glass.Selected;
        create.Click += delegate { CreateNote(); };
        DockPanel.SetDock(create, Dock.Right);
        actions.Children.Add(create);
        listTitle = Glass.Text("Your notes", 15, Glass.Ink);
        listTitle.FontWeight = FontWeights.SemiBold;
        actions.Children.Add(listTitle);

        recycle = Glass.Button("Recycle bin", "Recycle bin", double.NaN, 29);
        recycle.HorizontalAlignment = HorizontalAlignment.Left;
        recycle.Margin = new Thickness(0, 10, 0, 0);
        recycle.Click += delegate { selected.Clear(); showingRecycle = !showingRecycle; Refresh(); };
        DockPanel.SetDock(recycle, Dock.Bottom);
        layout.Children.Add(recycle);

        var selectionBar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 9) };
        DockPanel.SetDock(selectionBar, Dock.Top);
        layout.Children.Add(selectionBar);
        selectAll = Glass.Button("Select all", "Select all", 98, 28);
        selectAll.Click += delegate
        {
            if (selected.Count == visibleNotes.Length)
                selected.Clear();
            else
                selected.UnionWith(visibleNotes);
            Refresh();
        };
        selectionBar.Children.Add(selectAll);
        selectionAction = Glass.Button("Move selected to bin", "Move selected to bin", 154, 28);
        selectionAction.Margin = new Thickness(6, 0, 0, 0);
        selectionAction.Click += delegate
        {
            var targets = visibleNotes.Where(selected.Contains).ToArray();
            if (showingRecycle)
                ConfirmPermanentDeletion(targets, false);
            else
                RecycleSelected(targets);
        };
        selectionBar.Children.Add(selectionAction);
        emptyBin = Glass.Button("Delete all", "Delete all", 88, 28);
        emptyBin.Margin = new Thickness(6, 0, 0, 0);
        emptyBin.Click += delegate { ConfirmPermanentDeletion(visibleNotes, true); };
        selectionBar.Children.Add(emptyBin);

        layout.Children.Add(new ScrollViewer { Content = rows, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
    }

    public void CreateNote()
    {
        NotePicker.Show(create, null, delegate(string shape, string mode, int tone)
        {
            if (showingRecycle)
                selected.Clear();
            showingRecycle = false;
            notebook.Create(shape, mode, tone, double.NaN, double.NaN);
        });
    }

    public void Refresh()
    {
        rows.Children.Clear();
        var recycled = notebook.Recycled.ToArray();
        listTitle.Text = showingRecycle ? "Recycle bin" : "Your notes";
        recycle.Content = showingRecycle ? (object)Glass.IconLabel("M 8,2 L 4,6 L 8,10", "Your notes") : "Recycle bin  ·  " + recycled.Length;
        visibleNotes = showingRecycle ? recycled : notebook.Notes.ToArray();
        selected.IntersectWith(visibleNotes);
        UpdateSelectionActions();
        foreach (var note in visibleNotes)
        {
            if (showingRecycle)
            {
                AddRecycledRow(note);
                continue;
            }
            string status = notebook.Status(note);
            var row = new DockPanel { Margin = new Thickness(8, 0, 8, 0) };
            var preview = Glass.Preview(NoteShape.Find(note.Shape), note.Tone, 29);
            preview.Margin = new Thickness(0, 0, 10, 0);
            DockPanel.SetDock(preview, Dock.Left);
            row.Children.Add(preview);
            var state = new Border
            {
                Child = Glass.Text(status, 11, Glass.Muted), CornerRadius = new CornerRadius(8),
                Padding = new Thickness(7, 3, 7, 3), VerticalAlignment = VerticalAlignment.Center,
                Background = status == "Open" ? Glass.Brush("#DCF1EA") : Glass.Brush("#EEE6F4")
            };
            DockPanel.SetDock(state, Dock.Right);
            row.Children.Add(state);
            var description = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
            var heading = Glass.Text(note.DisplayTitle, 14, Glass.Ink);
            heading.FontWeight = FontWeights.SemiBold;
            description.Children.Add(heading);
            description.Children.Add(Glass.Text(note.Shape + " · " + note.Mode, 11, Glass.Muted));
            row.Children.Add(description);
            var open = Glass.Button(row, "Open " + note.DisplayTitle, double.NaN, 55);
            open.Margin = new Thickness(0, 0, 4, 6);
            open.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            open.Click += delegate { notebook.Open(note); };
            open.Margin = new Thickness(0);
            var entry = new DockPanel { Margin = new Thickness(0, 0, 4, 6) };
            AddSelectionToggle(entry, note);
            entry.Children.Add(open);
            rows.Children.Add(entry);
            var menu = new ContextMenu();
            var delete = new MenuItem { Header = "Move to recycle bin" };
            delete.Click += delegate { notebook.Recycle(note); };
            menu.Items.Add(delete);
            open.ContextMenu = menu;
        }
        if (rows.Children.Count == 0)
        {
            var empty = Glass.Text(showingRecycle ? "The recycle bin is empty." : "Create a note to start your collection.", 14, Glass.Muted);
            empty.Margin = new Thickness(2, 22, 0, 0);
            rows.Children.Add(empty);
        }
    }

    private void AddRecycledRow(Note note)
    {
        var row = new DockPanel { Margin = new Thickness(0, 4, 9, 4), MinHeight = 40 };
        AddSelectionToggle(row, note);
        var preview = Glass.Preview(NoteShape.Find(note.Shape), note.Tone, 26);
        preview.Margin = new Thickness(0, 0, 8, 0);
        DockPanel.SetDock(preview, Dock.Left);
        row.Children.Add(preview);
        var remove = Glass.IconButton("Permanently delete " + note.DisplayTitle,
            "M 2,4 L 10,4 M 4,4 L 4,2 L 8,2 L 8,4 M 3,4 L 4,11 L 8,11 L 9,4");
        remove.VerticalAlignment = VerticalAlignment.Center;
        remove.Click += delegate { ConfirmPermanentDeletion(new[] { note }, false); };
        DockPanel.SetDock(remove, Dock.Right);
        row.Children.Add(remove);
        var restore = Glass.Button("Restore", "Restore " + note.DisplayTitle, 60, 26);
        restore.Margin = new Thickness(5, 0, 4, 0);
        restore.Click += delegate { notebook.Restore(note); };
        DockPanel.SetDock(restore, Dock.Right);
        row.Children.Add(restore);
        row.Children.Add(Glass.Text(note.DisplayTitle, 13, Glass.Ink));
        rows.Children.Add(new Border { Child = row, CornerRadius = new CornerRadius(10),
            Background = Glass.Wash, Margin = new Thickness(0, 0, 4, 5) });
    }

    private void AddSelectionToggle(DockPanel row, Note note)
    {
        var check = new CheckBox { IsChecked = selected.Contains(note), Template = Glass.CheckTemplate(note.Tone),
            VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand, Margin = new Thickness(5, 0, 4, 0) };
        AutomationProperties.SetName(check, "Select " + note.DisplayTitle);
        check.Click += delegate
        {
            if (check.IsChecked == true)
                selected.Add(note);
            else
                selected.Remove(note);
            UpdateSelectionActions();
        };
        DockPanel.SetDock(check, Dock.Left);
        row.Children.Add(check);
    }

    private void UpdateSelectionActions()
    {
        string toggleLabel = visibleNotes.Length > 0 && selected.Count == visibleNotes.Length
            ? "Clear selection" : "Select all";
        selectAll.Content = toggleLabel;
        AutomationProperties.SetName(selectAll, toggleLabel);
        selectAll.IsEnabled = visibleNotes.Length > 0;

        string actionLabel = showingRecycle ? "Delete selected" : "Move selected to bin";
        selectionAction.Content = selected.Count == 0 ? actionLabel : actionLabel + " (" + selected.Count + ")";
        AutomationProperties.SetName(selectionAction, actionLabel);
        selectionAction.IsEnabled = selected.Count > 0;
        emptyBin.Visibility = showingRecycle ? Visibility.Visible : Visibility.Collapsed;
        emptyBin.IsEnabled = visibleNotes.Length > 0;
    }

    private void RecycleSelected(Note[] targets)
    {
        if (targets.Length == 0)
            return;
        int overflow = targets.Length + notebook.Recycled.Count() - Notebook.RecycleCapacity;
        if (overflow <= 0)
        {
            notebook.Recycle(targets);
            return;
        }
        ConfirmAction("Move " + targets.Length + " selected notes to the bin?",
            "The bin keeps the 20 most recently recycled notes. This move will permanently remove " +
            overflow + (overflow == 1 ? " note." : " notes."), "Move to bin", delegate { notebook.Recycle(targets); });
    }

    private void ConfirmPermanentDeletion(Note[] targets, bool all)
    {
        if (targets.Length == 0)
            return;

        string count = targets.Length + (targets.Length == 1 ? " note" : " notes");
        string title = all ? "Permanently empty the recycle bin?" :
            targets.Length == 1 ? "Permanently delete this note?" : "Permanently delete " + count + "?";
        ConfirmAction(title, targets.Length == 1 && !all ? targets[0].DisplayTitle :
            count + " will be permanently deleted.", "Delete permanently", delegate { notebook.DeletePermanently(targets); });
    }

    private void ConfirmAction(string heading, string detail, string actionLabel, Action action)
    {
        DismissConfirmation();
        var prompt = new StackPanel { Margin = new Thickness(16) };
        var title = Glass.Text(heading, 15, Glass.Ink);
        title.TextWrapping = TextWrapping.Wrap;
        title.FontWeight = FontWeights.SemiBold;
        prompt.Children.Add(title);
        var description = Glass.Text(detail, 13, Glass.Muted);
        description.TextWrapping = TextWrapping.Wrap;
        description.MaxHeight = 58;
        description.Margin = new Thickness(0, 5, 0, 12);
        prompt.Children.Add(description);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var cancel = Glass.Button("Cancel", "Cancel deletion", 64, 29);
        cancel.Click += delegate { DismissConfirmation(); };
        actions.Children.Add(cancel);
        var delete = Glass.Button(actionLabel, actionLabel, 125, 29);
        delete.Margin = new Thickness(6, 0, 0, 0);
        delete.Background = Glass.Brush("#F5DCE3");
        delete.Click += delegate { DismissConfirmation(); action(); };
        actions.Children.Add(delete);
        prompt.Children.Add(actions);
        var card = new Border { Child = prompt, Width = 306, HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center, Background = Glass.Brush("#FFFCFA"),
            BorderBrush = Glass.Brush("#D7C6D8"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(15) };
        confirmation = new Border { Child = card, Background = Glass.Brush("#42382C45"), CornerRadius = new CornerRadius(24) };
        confirmation.PreviewKeyDown += delegate(object sender, KeyEventArgs args)
        {
            if (args.Key == Key.Escape)
            {
                DismissConfirmation();
                args.Handled = true;
            }
        };
        surface.Children.Add(confirmation);
        layout.IsEnabled = false;
        cancel.Focus();
    }

    private void DismissConfirmation()
    {
        if (confirmation == null)
            return;
        surface.Children.Remove(confirmation);
        confirmation = null;
        layout.IsEnabled = true;
        recycle.Focus();
    }

}

internal sealed class NoteWindow : Window
{
    private readonly Notebook notebook;
    private readonly Note note;

    public NoteWindow(Notebook notebook, Note note)
    {
        this.notebook = notebook;
        this.note = note;
        var shape = NoteShape.Find(note.Shape);
        Glass.SetWindow(this, notebook, shape.Width, shape.Height);
        Topmost = true;
        Title = note.DisplayTitle;
        Place();
        Rebuild();
        LocationChanged += delegate
        {
            if (!IsLoaded || !IsVisible)
                return;
            note.Left = Left;
            note.Top = Top;
            notebook.Changed();
        };
    }

    private void Place()
    {
        var desktop = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        if (!double.IsNaN(note.Left) && !double.IsNaN(note.Top) &&
            desktop.Contains(new Point(note.Left + Width / 2, note.Top + 90)))
        {
            Left = Math.Max(desktop.Left, Math.Min(note.Left, desktop.Right - Width));
            Top = Math.Max(desktop.Top, Math.Min(note.Top, desktop.Bottom - Height));
        }
        else
        {
            var work = SystemParameters.WorkArea;
            Left = work.Right - Width - 32;
            Top = work.Top + 48;
        }
    }

    private void Rebuild()
    {
        var shape = NoteShape.Find(note.Shape);
        if (Math.Abs(Width - shape.Width) > 1 || Math.Abs(Height - shape.Height) > 1)
        {
            Width = shape.Width;
            Height = shape.Height;
            Place();
        }
        var panel = new Grid();
        Content = panel;
        var edge = new Path { Data = shape.Outline, StrokeThickness = 2, Stroke = Glass.Brush("#C9FFFFFF"),
            Fill = Glass.Surface(note.Tone) };
        panel.Children.Add(edge);
        Glass.Drag(this, edge);
        panel.Children.Add(new Path
        {
            Data = shape.Outline, IsHitTestVisible = false,
            Fill = new LinearGradientBrush(Glass.Brush("#88FFFFFF").Color, Colors.Transparent, 58) { Opacity = .55 }
        });

        var layout = new DockPanel { Margin = shape.Inset };
        panel.Children.Add(layout);
        bool centered = shape.Name == "Heart" || shape.Name == "Cloud" || shape.Name == "Flower";
        var banner = new DockPanel { Background = Brushes.Transparent, Margin = new Thickness(0, 0, 0, 5) };
        Glass.Drag(this, banner);
        DockPanel.SetDock(banner, Dock.Top);
        layout.Children.Add(banner);

        var add = Glass.IconButton("New note", Glass.PlusSymbol);
        var settings = Glass.IconButton("Customize note", "M 2,4 L 10,4 M 4,2 L 4,6 M 2,8 L 10,8 M 8,6 L 8,10");
        var minimize = Glass.IconButton("Minimize to dock", "M 2,7 L 10,7");
        var close = Glass.IconButton("Close note", Glass.CloseSymbol);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var button in new[] { add, settings, minimize, close })
            buttons.Children.Add(button);
        var controls = new Border { Child = buttons, CornerRadius = new CornerRadius(12),
            Background = Glass.Brush("#73FFFFFF"), BorderBrush = Glass.Brush("#B0FFFFFF"),
            BorderThickness = new Thickness(1), Padding = new Thickness(2, 0, 2, 0),
            HorizontalAlignment = centered ? HorizontalAlignment.Center : HorizontalAlignment.Right };
        DockPanel.SetDock(controls, Dock.Right);
        banner.Children.Add(controls);

        var label = Glass.Text(note.Mode, 11, Glass.Muted);
        label.IsHitTestVisible = false;
        if (centered)
        {
            DockPanel.SetDock(label, Dock.Top);
            layout.Children.Add(label);
        }
        else
            banner.Children.Add(label);
        add.Click += delegate
        {
            NotePicker.Show(add, null, delegate(string newShape, string mode, int tone)
            {
                notebook.Create(newShape, mode, tone, Left - 28, Top + 28);
            });
        };
        settings.Click += delegate
        {
            NotePicker.Show(settings, note, delegate(string newShape, string mode, int tone)
            {
                note.Shape = newShape;
                note.Mode = mode;
                note.Tone = tone;
                Title = note.DisplayTitle;
                Rebuild();
                notebook.Changed();
                notebook.RefreshDock();
            });
        };
        minimize.Click += delegate { notebook.Minimize(this); };
        close.Click += delegate { Close(); };

        var title = Editor(note.Title, "Note title", false);
        title.FontSize = shape.Name == "Heart" ? 16 : 20;
        title.FontWeight = FontWeights.SemiBold;
        var titleField = Field(title, note.DisplayTitle);
        titleField.Margin = new Thickness(0, 0, 0, 5);
        DockPanel.SetDock(titleField, Dock.Top);
        layout.Children.Add(titleField);
        title.TextChanged += delegate
        {
            note.Title = title.Text;
            Title = note.DisplayTitle;
            ((TextBlock)titleField.Children[1]).Text = note.DisplayTitle;
            notebook.Changed();
            notebook.RefreshDock();
        };

        switch (note.Mode)
        {
            case "Checklist":
                layout.Children.Add(Checklist(shape));
                break;
            case "Daily plan":
                var plan = new Grid();
                plan.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                plan.RowDefinitions.Add(new RowDefinition
                {
                    Height = new GridLength(shape.Name == "Heart" ? 1.25 : 1, GridUnitType.Star)
                });
                plan.Children.Add(PlanField("Today", note.Today, delegate(string text) { note.Today = text; }));
                var later = PlanField("Later", note.Later, delegate(string text) { note.Later = text; });
                Grid.SetRow(later, 1);
                plan.Children.Add(later);
                layout.Children.Add(plan);
                break;
            default:
                var editor = Editor(note.Text, "Note text", true);
                editor.TextChanged += delegate { note.Text = editor.Text; notebook.Changed(); };
                layout.Children.Add(Field(editor, "Write a little something…"));
                break;
        }
    }

    private FrameworkElement PlanField(string label, string value, Action<string> update)
    {
        var panel = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
        var heading = Glass.Text(label, 11, Glass.Muted);
        heading.FontWeight = FontWeights.SemiBold;
        DockPanel.SetDock(heading, Dock.Top);
        panel.Children.Add(heading);
        var editor = Editor(value, label, true);
        editor.TextChanged += delegate { update(editor.Text); notebook.Changed(); };
        panel.Children.Add(Field(editor, label == "Today" ? "What matters today?" : "Save for later…"));
        return panel;
    }

    private UIElement Checklist(NoteShape shape)
    {
        var pane = new DockPanel();
        var composer = new DockPanel();
        var inputSurface = new Border
        {
            Margin = shape.Name == "Pebble" ? new Thickness(12, 8, 32, 22) : new Thickness(12, 8, 12, 16),
            Padding = new Thickness(9, 3, 4, 3),
            CornerRadius = new CornerRadius(11),
            Background = Glass.Wash,
            BorderBrush = Glass.Brush("#80FFFFFF"),
            BorderThickness = new Thickness(1),
            Child = composer
        };
        DockPanel.SetDock(inputSurface, Dock.Bottom);
        pane.Children.Add(inputSurface);

        var add = Glass.IconButton("Add checklist item", Glass.PlusSymbol);
        add.Margin = new Thickness(5, 0, 0, 0);
        add.Background = Glass.Wash;
        DockPanel.SetDock(add, Dock.Right);
        composer.Children.Add(add);

        var input = Editor(null, "New checklist item", false);
        input.MaxLength = 300;
        input.VerticalContentAlignment = VerticalAlignment.Center;
        var taskField = Field(input, "Add a task…");
        ((TextBlock)taskField.Children[1]).VerticalAlignment = VerticalAlignment.Center;
        composer.Children.Add(taskField);
        var rows = new StackPanel();
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = rows };
        pane.Children.Add(scroll);
        foreach (var item in note.Items)
            AddRow(rows, item);
        Action submit = delegate
        {
            var text = input.Text.Trim();
            if (text.Length == 0)
                return;
            var item = new CheckItem { Text = text };
            note.Items.Add(item);
            AddRow(rows, item);
            input.Clear();
            input.Focus();
            scroll.ScrollToEnd();
            notebook.Changed();
        };
        add.Click += delegate { submit(); };
        input.KeyDown += delegate(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                submit();
                e.Handled = true;
            }
        };
        return pane;
    }

    private void AddRow(Panel rows, CheckItem item)
    {
        var row = new DockPanel { Margin = new Thickness(6, 2, 3, 2) };
        var card = new Border { Child = row, CornerRadius = new CornerRadius(8), Background = Glass.Wash,
            Margin = new Thickness(0, 0, 4, 3) };
        rows.Children.Add(card);
        var remove = Glass.IconButton("Remove task " + item.Text, Glass.CloseSymbol, 20, 20);
        remove.Background = Glass.Wash;
        remove.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(remove, Dock.Right);
        row.Children.Add(remove);
        remove.Click += delegate
        {
            note.Items.Remove(item);
            rows.Children.Remove(card);
            notebook.Changed();
        };
        var check = new CheckBox { IsChecked = item.Done, Template = Glass.CheckTemplate(note.Tone), Cursor = Cursors.Hand };
        var text = Glass.Text(item.Text, 13, Glass.Ink);
        text.TextWrapping = TextWrapping.Wrap;
        Action update = delegate
        {
            text.TextDecorations = item.Done ? TextDecorations.Strikethrough : null;
            text.Foreground = item.Done ? Glass.Muted : Glass.Ink;
        };
        update();
        check.Content = text;
        AutomationProperties.SetName(check, item.Text);
        check.Click += delegate { item.Done = check.IsChecked == true; update(); notebook.Changed(); };
        row.Children.Add(check);
    }

    private static TextBox Editor(string text, string label, bool multiline)
    {
        var editor = new TextBox
        {
            Text = text ?? "", AcceptsReturn = multiline, FontSize = 14, BorderThickness = new Thickness(0),
            Padding = new Thickness(0), Background = Brushes.Transparent, Foreground = Glass.Ink,
            TextWrapping = multiline ? TextWrapping.Wrap : TextWrapping.NoWrap,
            VerticalScrollBarVisibility = multiline ? ScrollBarVisibility.Auto : ScrollBarVisibility.Hidden
        };
        AutomationProperties.SetName(editor, label);
        return editor;
    }

    private static Grid Field(TextBox editor, string hint)
    {
        var grid = new Grid();
        var placeholder = Glass.Text(hint, editor.FontSize, Glass.Muted);
        placeholder.VerticalAlignment = VerticalAlignment.Top;
        placeholder.IsHitTestVisible = false;
        Action update = delegate { placeholder.Visibility = editor.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; };
        grid.Children.Add(editor);
        grid.Children.Add(placeholder);
        update();
        editor.TextChanged += delegate { update(); };
        return grid;
    }
}











