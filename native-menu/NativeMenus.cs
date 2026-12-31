using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

// The original WinForms menu remains the source of commands, translations,
// enabled/checked states and shortcuts. Cocoa owns only the presentation.
public static class NativeMenus
{
    private const int Separator = 1, Enabled = 2, Checked = 4, Submenu = 8, Quit = 16, Toggle = 32;
    private static Form editor;
    private static MenuStrip source;
    private static string published;
    private static bool nativeMode, publishedMode;
    private static ToolStripMenuItem menuToggle;
    private static Action relayout;
    private static int nextId = 1;
    private static bool executing, pendingRefresh;
    private static Dictionary<ToolStripItem, int> identities = new Dictionary<ToolStripItem, int>();
    private static Dictionary<int, ToolStripItem> commands = new Dictionary<int, ToolStripItem>();

    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int DaisyMenuUpdate(IntPtr window, [MarshalAs(UnmanagedType.LPWStr)] string records, int useNative);
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern int DaisyMenuTake(IntPtr window);
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern void DaisyMenuClear(IntPtr window);
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern int DaisyMenuGetPreference();
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern void DaisyMenuSetPreference(int useNative);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int DaisyPrintCharts([MarshalAs(UnmanagedType.LPWStr)] string name,
        [MarshalAs(UnmanagedType.LPWStr)] string pages);

    public static bool PrintCharts(string name, string[] pages)
    {
        var documents = new StringBuilder();
        foreach (var page in pages)
        {
            documents.Append(page.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(page);
        }
        int result = DaisyPrintCharts(string.IsNullOrEmpty(name) ? "Flowgorithm" : name, documents.ToString());
        if (result < 0) throw new InvalidOperationException("The macOS print preview could not render the flowchart.");
        return result != 0;
    }

    public static void Install(Form form, MenuStrip strip, Action arrangeControls)
    {
        editor = form;
        source = strip;
        relayout = arrangeControls;
        published = null;
        identities.Clear();
        commands.Clear();
        nativeMode = DaisyMenuGetPreference() != 0;
        menuToggle = new ToolStripMenuItem("Use macOS Menu Bar") {
            Name = "daisyMacMenuToggle", Checked = nativeMode
        };
        menuToggle.Click += SwitchMode;
        var appearance = strip.Items["menuAppearance"] as ToolStripMenuItem;
        if (appearance == null) throw new InvalidOperationException("The editor has no Appearance menu.");
        appearance.DropDownItems.Add(new ToolStripSeparator());
        appearance.DropDownItems.Add(menuToggle);
        if (Publish()) ApplyLayout();
        form.FormClosed += OnClosed;
    }

    public static int MenuBottom(MenuStrip strip)
    {
        return source == strip && published != null && publishedMode ? 0 : strip.Bottom;
    }

    private static void SwitchMode(object sender, EventArgs args)
    {
        nativeMode = !nativeMode;
        menuToggle.Checked = nativeMode;
        if (Publish())
        {
            ApplyLayout();
            DaisyMenuSetPreference(nativeMode ? 1 : 0);
        }
        else
        {
            nativeMode = !nativeMode;
            menuToggle.Checked = nativeMode;
        }
    }

    private static void ApplyLayout()
    {
        source.Visible = !publishedMode;
        editor.PerformLayout();
        relayout();
    }

    private static void OnClosed(object sender, FormClosedEventArgs args)
    {
        if (sender != editor) return;
        if (editor.IsHandleCreated) DaisyMenuClear(editor.Handle);
        editor = null;
        source = null;
        menuToggle = null;
        relayout = null;
        published = null;
        identities.Clear();
        commands.Clear();
    }

    public static void Poll()
    {
        if (source == null || published == null || executing || editor.IsDisposed || !editor.Enabled || !source.Enabled) return;
        int command = DaisyMenuTake(editor.Handle);
        if (command == 0)
        {
            if (pendingRefresh) Refresh();
            return;
        }
        if (!commands.TryGetValue(command, out ToolStripItem item) || !CanClick(item)) return;
        executing = true;
        try { item.PerformClick(); }
        finally { executing = false; Refresh(); }
    }

    private static bool CanClick(ToolStripItem item)
    {
        // An item can still have an ID while a modal window or an intervening
        // editor change makes it unavailable. Recheck the entire menu branch.
        for (ToolStripItem current = item; current != null; current = current.OwnerItem)
            if (!current.Available || !current.Enabled || current.IsDisposed) return false;
        return true;
    }

    public static void Refresh()
    {
        if (source != null && published != null) Publish();
    }

    private static bool Publish()
    {
        if (source == null || editor.IsDisposed || !editor.IsHandleCreated) return false;
        var records = new StringBuilder();
        var currentIds = new Dictionary<ToolStripItem, int>();
        var currentCommands = new Dictionary<int, ToolStripItem>();
        AppendItems(source.Items, 0, source.Enabled, records, currentIds, currentCommands);
        string snapshot = records.ToString();
        if (snapshot == published && nativeMode == publishedMode)
        {
            pendingRefresh = false;
            return true;
        }
        if (DaisyMenuUpdate(editor.Handle, snapshot, nativeMode ? 1 : 0) == 0)
        {
            pendingRefresh = true;
            return false;
        }
        pendingRefresh = false;
        identities = currentIds;
        commands = currentCommands;
        published = snapshot;
        publishedMode = nativeMode;
        return true;
    }

    private static void AppendItems(ToolStripItemCollection items, int parent, bool parentEnabled,
        StringBuilder records, Dictionary<ToolStripItem, int> currentIds, Dictionary<int, ToolStripItem> currentCommands)
    {
        foreach (ToolStripItem item in items)
        {
            // Available is the item's own visibility flag. Visible becomes
            // false when the original MenuStrip is hidden.
            if (!item.Available || item.IsDisposed) continue;
            if (item is ToolStripSeparator)
            {
                AppendRecord(records, parent, 0, Separator, 0, "");
                continue;
            }
            if (!(item is ToolStripMenuItem menuItem)) continue;
            if (!identities.TryGetValue(item, out int id)) id = nextId++;
            currentIds.Add(item, id);
            bool enabled = parentEnabled && item.Enabled;
            bool submenu = menuItem.HasDropDownItems;
            int flags = (enabled ? Enabled : 0) | (menuItem.Checked ? Checked : 0) |
                (submenu ? Submenu : 0) | (item.Name == "menuFileExit" ? Quit : 0) |
                (item == menuToggle ? Toggle : 0);
            int key = menuItem.ShowShortcutKeys ? (int)menuItem.ShortcutKeys : 0;
            AppendRecord(records, parent, id, flags, key, RemoveMnemonic(item.Text));
            if (submenu) AppendItems(menuItem.DropDownItems, id, enabled, records, currentIds, currentCommands);
            else currentCommands.Add(id, item);
        }
    }

    // Length-prefixed UTF-16 labels preserve translations, Unicode and all
    // punctuation without requiring a reflection-based serializer.
    private static void AppendRecord(StringBuilder records, int parent, int id, int flags, int key, string title)
    {
        records.Append(parent.ToString(CultureInfo.InvariantCulture)).Append(',')
            .Append(id.ToString(CultureInfo.InvariantCulture)).Append(',')
            .Append(flags.ToString(CultureInfo.InvariantCulture)).Append(',')
            .Append(key.ToString(CultureInfo.InvariantCulture)).Append(',')
            .Append(title.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(title);
    }

    private static string RemoveMnemonic(string text)
    {
        if (String.IsNullOrEmpty(text) || text.IndexOf('&') < 0) return text ?? "";
        var title = new StringBuilder(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] != '&') title.Append(text[i]);
            else if (i + 1 < text.Length && text[i + 1] == '&') { title.Append('&'); i++; }
        }
        return title.ToString();
    }
}
