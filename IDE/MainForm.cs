/*
 * BazzBasic IDE - Main Form
 * MIT License - Copyright (c) 2025 Kristian Virtanen
 */

using ScintillaNET;
using System.Diagnostics;
using System.Text.RegularExpressions;
using IOFile = System.IO.File;
using IOPath = System.IO.Path;

namespace BazzBasic.IDE;

public partial class MainForm : Form
{
    private readonly Dictionary<TabPage, EditorTab> _tabs = new();
    private int _untitledCount = 0;
    
    // Find/Replace state
    private string _lastSearchText = "";
    private FindReplaceDialog? _findReplaceDialog;

    // Theme
    private readonly IdeSettings _settings = IdeSettings.Load();
    private EditorTheme _theme = EditorTheme.Light;

    public MainForm()
    {
        BuildUi();

        _theme = EditorTheme.FromName(_settings.Theme);
        ApplyChromeTheme();
        RestoreWindowPlacement();
        
        // Window icon: the ApplicationIcon (icon.ico) embedded in BazzBasic-IDE.exe
        try { this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        
        // Session restore option
        restoreSessionMenuItem.Checked = _settings.RestoreSession;
        restoreSessionMenuItem.CheckedChanged += (s, e) =>
        {
            _settings.RestoreSession = restoreSessionMenuItem.Checked;
            _settings.Save();
        };

        // Tree View on/off, remembered between sessions
        // Width is clamped so a broken or extreme ide.json value cannot hide the panel or the editor
        codeTree.Width = Math.Clamp(_settings.TreeViewWidth, 80, 800);
        treeViewMenuItem.Checked = _settings.ShowTreeView;
        SetTreeViewVisible(_settings.ShowTreeView);
        treeViewMenuItem.CheckedChanged += (s, e) =>
        {
            _settings.ShowTreeView = treeViewMenuItem.Checked;
            _settings.Save();
            SetTreeViewVisible(treeViewMenuItem.Checked);
        };

        // Predictive Mode (reserved-word autocomplete) on/off, remembered between sessions
        predictiveModeMenuItem.Checked = _settings.PredictiveMode;
        predictiveModeMenuItem.CheckedChanged += (s, e) =>
        {
            _settings.PredictiveMode = predictiveModeMenuItem.Checked;
            _settings.Save();

            if (!predictiveModeMenuItem.Checked)
                ActiveEditor?.AutoCCancel();
        };

        // Syntax coloring on/off, remembered between sessions.
        // Read before any editor is created: ApplyEditorColors checks the menu item,
        // so editors opened later (New/Open) pick up the same state.
        syntaxColoringMenuItem.Checked = _settings.SyntaxColoring;
        syntaxColoringMenuItem.CheckedChanged += (s, e) =>
        {
            _settings.SyntaxColoring = syntaxColoringMenuItem.Checked;
            _settings.Save();

            foreach (var tab in _tabs.Values)
                ApplyEditorColors(tab.Editor);
        };

        // Autocheck updates on startup (at most once a day), remembered between sessions
        autoCheckUpdatesMenuItem.Checked = _settings.AutoCheckUpdates;
        autoCheckUpdatesMenuItem.CheckedChanged += (s, e) =>
        {
            _settings.AutoCheckUpdates = autoCheckUpdatesMenuItem.Checked;
            _settings.Save();
        };

        // Reopen last session's files, or start with an empty tab
        if (!(_settings.RestoreSession && RestoreSession()))
            NewFile();
        
        // Setup keyboard shortcuts
        KeyPreview = true;
    }

    #region File Operations

    public void NewFile()
    {
        _untitledCount++;
        var tabPage = new TabPage($"Untitled {_untitledCount}");
        var editor = CreateEditor();
        
        tabPage.Controls.Add(editor);
        editor.Dock = DockStyle.Fill;
        
        // Insert default template before the tab is registered,
        // so an untouched new file does not count as modified
        string template = $"' BazzBasic version {BazzBasic.AppInfo.Version}\n' https://ekbass.github.io/BazzBasic/\n";
        editor.Text = template;
        editor.SelectionStart = editor.TextLength;
        
        var editorTab = new EditorTab(tabPage, editor, null);
        _tabs[tabPage] = editorTab;
        
        tabControl.TabPages.Add(tabPage);
        tabControl.SelectedTab = tabPage;
        
        editor.Focus();
    }

    public void OpenFile(string? path = null)
    {
        if (path == null)
        {
            using var dialog = new OpenFileDialog
            {
                Filter = "All supported (*.bas;*.bb;*.md;*.json)|*.bas;*.bb;*.md;*.json|BazzBasic files (*.bas;*.bb)|*.bas;*.bb|Markdown files (*.md)|*.md|JSON files (*.json)|*.json|All files (*.*)|*.*",
                DefaultExt = "bas",
                InitialDirectory = Application.StartupPath,
                RestoreDirectory = true
            };
            
            this.TopMost = true;
            var result = dialog.ShowDialog(this);
            this.TopMost = false;
            
            if (result != DialogResult.OK) return;
            path = dialog.FileName;
        }
        
        // Check if already open
        foreach (var (tabPage, tab) in _tabs)
        {
            if (tab.FilePath == path)
            {
                tabControl.SelectedTab = tabPage;
                return;
            }
        }
        
        var content = IOFile.ReadAllText(path);
        var newTabPage = new TabPage(IOPath.GetFileName(path));
        var editor = CreateEditor();
        editor.Text = content;
        
        newTabPage.Controls.Add(editor);
        editor.Dock = DockStyle.Fill;
        
        var editorTab = new EditorTab(newTabPage, editor, path);
        _tabs[newTabPage] = editorTab;
        
        tabControl.TabPages.Add(newTabPage);
        tabControl.SelectedTab = newTabPage;
        ConfigureLexerForFile(editor, editorTab, path);
        
        editor.Focus();
    }

    private bool SaveFile(bool saveAs = false)
    {
        if (tabControl.SelectedTab == null) return false;
        
        var tab = _tabs[tabControl.SelectedTab];
        var path = tab.FilePath;

        if (path == null || saveAs)
        {
            using var dialog = new SaveFileDialog
            {
                Filter = "All supported (*.bas;*.bb;*.md;*.json)|*.bas;*.bb;*.md;*.json|BazzBasic files (*.bas;*.bb)|*.bas;*.bb|Markdown files (*.md)|*.md|JSON files (*.json)|*.json|All files (*.*)|*.*",
                DefaultExt = tab.LexerName switch { "json" => "json", "markdown" => "md", _ => "bas" },   // D194: follow the active tab's lexer; Untitled/"vb" -> "bas"
                InitialDirectory = Application.StartupPath,
                RestoreDirectory = true
            };
            
            if (!string.IsNullOrEmpty(path))
            {
                dialog.FileName = IOPath.GetFileName(path);
                dialog.InitialDirectory = IOPath.GetDirectoryName(path);
            }
            
            this.TopMost = true;
            var result = dialog.ShowDialog(this);
            this.TopMost = false;
            
            if (result != DialogResult.OK) return false;
            path = dialog.FileName;
        }
        
        IOFile.WriteAllText(path, tab.Editor.Text);
        tab.FilePath = path;
        ConfigureLexerForFile(tab.Editor, tab, path);
        tab.IsModified = false;
        tabControl.SelectedTab.Text = IOPath.GetFileName(path);
        tabControl.Invalidate(); // Redraw tabs
        return true;
    }

    private bool CloseTab()
    {
        if (tabControl.SelectedTab == null) return false;
        
        var tab = _tabs[tabControl.SelectedTab];

        if (tab.IsModified)
        {
            var result = MessageBox.Show(
                $"Save changes to {tabControl.SelectedTab.Text.TrimEnd(' ', '*')}?",
                "BazzBasic IDE",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);
            
            if (result == DialogResult.Cancel) return false;
            if (result == DialogResult.Yes && !SaveFile()) return false;
        }
        
        _tabs.Remove(tabControl.SelectedTab);
        tabControl.TabPages.Remove(tabControl.SelectedTab);

        if (tabControl.TabPages.Count == 0)
        {
            NewFile();
        }

        // Closing a tab does not always change SelectedIndex, so refresh explicitly
        RefreshCodeTree();
        return true;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SendMessage")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    private const int SCI_FORMATRANGE = 2151;

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct CHARACTERRANGE
    {
        public int cpMin;
        public int cpMax;
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct RANGEFORMAT
    {
        public IntPtr hdc;
        public IntPtr hdcTarget;
        public RECT rc;
        public RECT rcPage;
        public CHARACTERRANGE chrg;
    }

    private const int SCI_GETLENGTH = 2006;           // document length in BYTES (UTF-8)
    private const int SCI_SETPRINTCOLOURMODE = 2148;
    private const int SC_PRINT_COLOURONWHITE = 3;     // keep syntax colours, force white background
    private const int SC_PRINT_BLACKONWHITE = 2;      // plain black text on white paper

    private void PrintTab()
    {
        if (tabControl.SelectedTab == null) return;
        var tab = _tabs[tabControl.SelectedTab];
        var editor = tab.Editor;

        using var printDialog = new PrintDialog();
        using var printDocument = new System.Drawing.Printing.PrintDocument();
        printDocument.DocumentName = tab.FilePath != null ? IOPath.GetFileName(tab.FilePath) : "Untitled";

        int position = 0;      // byte position, Scintilla positions are bytes, not chars
        int length = 0;
        Exception? printError = null;

        printDocument.BeginPrint += (s, e) =>
        {
            position = 0;
            length = SendMessage(editor.Handle, SCI_GETLENGTH, IntPtr.Zero, IntPtr.Zero).ToInt32();
            // Syntax colours on white paper, also in dark mode.
            // With Syntax Coloring off, print plain black text to match the screen.
            int printMode = syntaxColoringMenuItem.Checked ? SC_PRINT_COLOURONWHITE : SC_PRINT_BLACKONWHITE;
            SendMessage(editor.Handle, SCI_SETPRINTCOLOURMODE, (IntPtr)printMode, IntPtr.Zero);
        };

        printDocument.PrintPage += (s, e) =>
        {
            var g = e.Graphics!;

            // MarginBounds/PageBounds are in 1/100 inch. The HDC from GetHdc() is in
            // printer pixels, with its origin at the printable area, not the paper edge.
            float dpiX = g.DpiX, dpiY = g.DpiY;
            float hardX = e.PageSettings.HardMarginX, hardY = e.PageSettings.HardMarginY;
            int ToDevX(float v) => (int)((v - hardX) * dpiX / 100f);
            int ToDevY(float v) => (int)((v - hardY) * dpiY / 100f);

            var rf = new RANGEFORMAT
            {
                rc = new RECT
                {
                    Left = ToDevX(e.MarginBounds.Left),
                    Top = ToDevY(e.MarginBounds.Top),
                    Right = ToDevX(e.MarginBounds.Right),
                    Bottom = ToDevY(e.MarginBounds.Bottom)
                },
                rcPage = new RECT
                {
                    Left = 0,
                    Top = 0,
                    Right = ToDevX(e.PageBounds.Right),
                    Bottom = ToDevY(e.PageBounds.Bottom)
                },
                chrg = new CHARACTERRANGE { cpMin = position, cpMax = length }
            };

            IntPtr hdc = g.GetHdc();
            IntPtr lParam = System.Runtime.InteropServices.Marshal.AllocHGlobal(System.Runtime.InteropServices.Marshal.SizeOf<RANGEFORMAT>());
            try
            {
                rf.hdc = hdc;
                rf.hdcTarget = hdc;
                System.Runtime.InteropServices.Marshal.StructureToPtr(rf, lParam, false);
                int next = SendMessage(editor.Handle, SCI_FORMATRANGE, (IntPtr)1, lParam).ToInt32();

                // Guard against an endless page loop if nothing fits on the page
                if (next <= position)
                {
                    e.HasMorePages = false;
                    return;
                }
                position = next;
                e.HasMorePages = position < length;
            }
            catch (Exception ex)
            {
                printError = ex;
                e.Cancel = true;          // abort the job cleanly instead of leaving a broken file
                e.HasMorePages = false;
            }
            finally
            {
                System.Runtime.InteropServices.Marshal.FreeHGlobal(lParam);
                g.ReleaseHdc(hdc);
            }
        };

        // Note: no "FORMATRANGE with null HDC" cleanup in EndPrint.
        // That is a RichEdit convention; Scintilla does not need it.

        printDialog.Document = printDocument;
        printDialog.UseEXDialog = true;
        if (printDialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            printDocument.Print();
        }
        catch (Exception ex)
        {
            printError ??= ex;
        }

        if (printError != null)
        {
            MessageBox.Show(this, $"Printing failed:\n\n{printError.Message}",
                "BazzBasic IDE", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    #endregion

    #region Session

    // Session files that could not be reopened; reported once the window is visible
    private readonly List<string> _missingSessionFiles = new();

    // Reopen files from the last session. Returns false if nothing was opened.
    private bool RestoreSession()
    {
        foreach (var path in _settings.SessionFiles)
        {
            try
            {
                if (IOFile.Exists(path)) OpenFile(path);
                else _missingSessionFiles.Add(path);
            }
            catch
            {
                _missingSessionFiles.Add(path); // Locked, no permission etc.
            }
        }

        if (tabControl.TabPages.Count == 0) return false;

        int i = _settings.SessionActiveIndex;
        if (i >= 0 && i < tabControl.TabPages.Count)
            tabControl.SelectedIndex = i;
        return true;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (_missingSessionFiles.Count > 0)
        {
            MessageBox.Show(this,
                "These files from the last session no longer exist and were removed from the session:\n\n" +
                string.Join("\n", _missingSessionFiles),
                "BazzBasic IDE", MessageBoxButtons.OK, MessageBoxIcon.Information);
            _missingSessionFiles.Clear();
        }

        // Autocheck updates if enabled: background check, at most once a day
        AutoCheckUpdates();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // Ask about unsaved changes, in tab order
        foreach (TabPage page in tabControl.TabPages)
        {
            var tab = _tabs[page];
            if (!tab.IsModified) continue;

            tabControl.SelectedTab = page;
            var result = MessageBox.Show(this,
                $"Save changes to {page.Text.TrimEnd(' ', '*')}?",
                "BazzBasic IDE", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);

            if (result == DialogResult.Cancel) { e.Cancel = true; return; }
            if (result == DialogResult.Yes)
            {
                SaveFile();
                if (tab.IsModified) { e.Cancel = true; return; } // Save As was cancelled
            }
        }

        // Remember open files (saved ones only) and the active tab.
        // Stored even when restore is off, so turning it on later restores the last session.
        var files = new List<string>();
        int active = 0;
        foreach (TabPage page in tabControl.TabPages)
        {
            var path = _tabs[page].FilePath;
            if (path == null) continue;
            if (page == tabControl.SelectedTab) active = files.Count;
            files.Add(path);
        }
        _settings.SessionFiles = files;
        _settings.SessionActiveIndex = active;
        _settings.TreeViewWidth = codeTree.Width;
        SaveWindowPlacement();
        _settings.Save();

        base.OnFormClosing(e);
    }

    // Window size, position and maximized state from ide.json
    private void RestoreWindowPlacement()
    {
        if (_settings.WindowX is int x && _settings.WindowY is int y &&
            _settings.WindowWidth is int w && _settings.WindowHeight is int h)
        {
            var bounds = new Rectangle(x, y,
                Math.Max(w, MinimumSize.Width),
                Math.Max(h, MinimumSize.Height));

            // Only use the saved position if the title bar is on a screen that exists now.
            // Protects against a disconnected second monitor leaving the window off-screen.
            var titleBar = new Rectangle(bounds.X, bounds.Y, bounds.Width, 30);
            if (Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(titleBar)))
            {
                StartPosition = FormStartPosition.Manual;
                Bounds = bounds;
            }
        }

        // Maximizes on the screen the saved bounds are on
        if (_settings.WindowMaximized)
            WindowState = FormWindowState.Maximized;
    }

    private void SaveWindowPlacement()
    {
        // When maximized or minimized, RestoreBounds holds the normal-size window,
        // so un-maximizing after the next start goes back to the right size.
        var normal = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;

        _settings.WindowX = normal.X;
        _settings.WindowY = normal.Y;
        _settings.WindowWidth = normal.Width;
        _settings.WindowHeight = normal.Height;
        _settings.WindowMaximized = WindowState == FormWindowState.Maximized;
    }

    #endregion

    #region Update Check

    // Help → Check for Updates...: runs the check and always shows the result.
    // Also counts as the day's check, so the autocheck does not repeat it.
    private async void CheckForUpdatesMenu()
    {
        string result = await BazzBasic.UpdateChecker.CheckAsync();
        MarkUpdateChecked();
        if (IsDisposed) return;
        MessageBox.Show(this, result, "BazzBasic Update Check", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    // Autocheck on startup (Help → Autocheck Updates on Startup): checks GitHub for a
    // newer release at most once a day. Stays quiet unless there is a new version.
    private async void AutoCheckUpdates()
    {
        if (!_settings.AutoCheckUpdates) return;
        if (_settings.LastUpdateCheck is DateTime last && last.Date == DateTime.Today) return;

        var (updateAvailable, message) = await BazzBasic.UpdateChecker.CheckForUpdateAsync();
        MarkUpdateChecked();
        if (updateAvailable && !IsDisposed)
            MessageBox.Show(this, message, "BazzBasic Update Check", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    // Remember in ide.json that a check ran today, so it happens only once a day
    private void MarkUpdateChecked()
    {
        _settings.LastUpdateCheck = DateTime.Now;
        _settings.Save();
    }

    #endregion

    #region Find/Replace

    private void ShowFindDialog()
    {
        ShowFindReplaceDialog(false);
    }

    private void ShowReplaceDialog()
    {
        ShowFindReplaceDialog(true);
    }

    private void ShowFindReplaceDialog(bool showReplace)
    {
        if (tabControl.SelectedTab == null || !_tabs.TryGetValue(tabControl.SelectedTab, out var tab))
            return;

        // Get selected text as initial search term
        var selectedText = tab.Editor.SelectedText;
        if (!string.IsNullOrEmpty(selectedText))
            _lastSearchText = selectedText;

        if (_findReplaceDialog == null || _findReplaceDialog.IsDisposed)
        {
            _findReplaceDialog = new FindReplaceDialog();
            _findReplaceDialog.FindNext += FindReplaceDialog_FindNext;
            _findReplaceDialog.Replace += FindReplaceDialog_Replace;
            _findReplaceDialog.ReplaceAll += FindReplaceDialog_ReplaceAll;
        }

        _findReplaceDialog.SearchText = _lastSearchText;
        _findReplaceDialog.ShowReplace = showReplace;
        _findReplaceDialog.Show(this);
        _findReplaceDialog.Focus();
    }

    private void FindReplaceDialog_FindNext(object? sender, FindEventArgs e)
    {
        if (tabControl.SelectedTab == null || !_tabs.TryGetValue(tabControl.SelectedTab, out var tab))
            return;

        _lastSearchText = e.SearchText;
        var editor = tab.Editor;
        
        int startPos = editor.CurrentPosition;
        int foundPos = editor.Text.IndexOf(e.SearchText, startPos, 
            e.MatchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
        
        // Wrap around
        if (foundPos < 0)
        {
            foundPos = editor.Text.IndexOf(e.SearchText, 0,
                e.MatchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
        }
        
        if (foundPos >= 0)
        {
            editor.SetSelection(foundPos, foundPos + e.SearchText.Length);
            editor.ScrollCaret();
            statusLabel.Text = $"Found at position {foundPos}";
        }
        else
        {
            statusLabel.Text = "Text not found";
            MessageBox.Show($"Cannot find \"{e.SearchText}\"", "Find", 
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void FindReplaceDialog_Replace(object? sender, ReplaceEventArgs e)
    {
        if (tabControl.SelectedTab == null || !_tabs.TryGetValue(tabControl.SelectedTab, out var tab))
            return;

        var editor = tab.Editor;
        
        // If current selection matches search text, replace it
        if (string.Equals(editor.SelectedText, e.SearchText, 
            e.MatchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase))
        {
            editor.ReplaceSelection(e.ReplaceText);
        }
        
        // Find next
        FindReplaceDialog_FindNext(sender, new FindEventArgs(e.SearchText, e.MatchCase));
    }

    private void FindReplaceDialog_ReplaceAll(object? sender, ReplaceEventArgs e)
    {
        if (tabControl.SelectedTab == null || !_tabs.TryGetValue(tabControl.SelectedTab, out var tab))
            return;

        var editor = tab.Editor;
        var comparison = e.MatchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        
        int count = 0;
        int pos = 0;
        
        editor.BeginUndoAction();
        try
        {
            while ((pos = editor.Text.IndexOf(e.SearchText, pos, comparison)) >= 0)
            {
                editor.SetSelection(pos, pos + e.SearchText.Length);
                editor.ReplaceSelection(e.ReplaceText);
                pos += e.ReplaceText.Length;
                count++;
            }
        }
        finally
        {
            editor.EndUndoAction();
        }
        
        statusLabel.Text = $"Replaced {count} occurrence(s)";
        MessageBox.Show($"Replaced {count} occurrence(s)", "Replace All",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    #endregion

    #region Run Operations

    // File name of the interpreter (BazzBasic.csproj AssemblyName). The IDE itself is BazzBasic-IDE.exe.
    private const string InterpreterExeName = "BazzBasic.exe";

    /// <summary>
    /// Finds the interpreter: 1) path set by the user, 2) IDE folder, 3) PATH.
    /// A set path that no longer exists is reported, not silently replaced,
    /// so the user never runs a different interpreter than the one they chose.
    /// </summary>
    private (string? Path, string Source) ResolveInterpreterPath(string? setting)
    {
        if (!string.IsNullOrWhiteSpace(setting))
        {
            return IOFile.Exists(setting)
                ? (setting, "set by you")
                : (null, "the path set by you does not exist");
        }

        var local = IOPath.Combine(Application.StartupPath, InterpreterExeName);
        if (IOFile.Exists(local))
            return (local, "IDE folder");

        var pathVar = Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (var dir in pathVar.Split(IOPath.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                var candidate = IOPath.Combine(dir.Trim().Trim('"'), InterpreterExeName);
                if (IOFile.Exists(candidate))
                    return (candidate, "PATH");
            }
            catch (ArgumentException)
            {
                // Broken PATH entry with invalid characters: skip it
            }
        }

        return (null, "not in the IDE folder or in PATH");
    }

    // Returns the interpreter to run, or null after telling the user (and offering to set it)
    private string? GetInterpreterPathOrAsk()
    {
        var (path, _) = ResolveInterpreterPath(_settings.InterpreterPath);
        if (path != null) return path;

        string message = string.IsNullOrWhiteSpace(_settings.InterpreterPath)
            ? $"{InterpreterExeName} was not found in the IDE folder or in PATH."
            : $"The {InterpreterExeName} set in Run → Path to BazzBasic.exe was not found:\n{_settings.InterpreterPath}";

        var answer = MessageBox.Show(this, message + "\n\nSet its location now?", "BazzBasic IDE",
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

        if (answer == DialogResult.Yes && ShowInterpreterPathDialog())
            return ResolveInterpreterPath(_settings.InterpreterPath).Path;

        return null;
    }

    // Run → Path to BazzBasic.exe... Returns true if the user pressed OK.
    private bool ShowInterpreterPathDialog()
    {
        using var dialog = new InterpreterPathDialog(_settings.InterpreterPath, ResolveInterpreterPath);
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return false;

        _settings.InterpreterPath = dialog.SelectedPath;
        _settings.Save();
        return true;
    }

    private void CompileAs(string flag)
    {
        if (tabControl.SelectedTab == null) return;

        var tab = _tabs[tabControl.SelectedTab];

        if (tab.FilePath == null || tab.IsModified)
        {
            SaveFile();
            if (tab.FilePath == null) return;
        }

        var exe = GetInterpreterPathOrAsk();
        if (exe == null) return;

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c \"\"{exe}\" {flag} \"{tab.FilePath}\" && echo Done. & pause\"",
                WorkingDirectory = IOPath.GetDirectoryName(tab.FilePath),
                UseShellExecute = true
            };

            Process.Start(startInfo);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Compile failed: {ex.Message}", "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RunProgram()
    {
        if (tabControl.SelectedTab == null) return;
        
        var tab = _tabs[tabControl.SelectedTab];
        
        // Must save first
        if (tab.FilePath == null || tab.IsModified)
        {
            SaveFile();
            if (tab.FilePath == null) return;
        }

        var exe = GetInterpreterPathOrAsk();
        if (exe == null) return;
        
        try
        {
            // Run in separate console window
            // Window closes on success, stays open on error (|| pause)
            var startInfo = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c \"\"{exe}\" \"{tab.FilePath}\" || pause\"",
                WorkingDirectory = IOPath.GetDirectoryName(tab.FilePath),
                UseShellExecute = true
            };
            
            Process.Start(startInfo);
            statusLabel.Text = "Program started";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to run: {ex.Message}", "Error", 
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    #endregion

    #region Tree View

    // DEF FN Name$(params)  -> "Name$(params)"
    private static readonly Regex FnLineRegex = new(
        @"^\s*DEF\s+FN\s+(\w+[$#]?)\s*(\([^)]*\))?",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // [label] alone on its line, optionally followed by a comment.
    // Same rule as the Lexer: anything between [ and ] is the label name, e.g. [sub:box]
    private static readonly Regex LabelLineRegex = new(
        @"^\s*\[([^\]\r\n]+)\]\s*('.*)?$",
        RegexOptions.Compiled);

    private record CodeTreeEntry(bool IsFunction, string Text, int Line);

    // Tag of the empty node between Functions and Labels; it can't be selected
    private const string SpacerTag = "spacer";

    private void CodeTree_BeforeSelect(object? sender, TreeViewCancelEventArgs e)
    {
        if (e.Node?.Tag is SpacerTag) e.Cancel = true;
    }

    private void SetTreeViewVisible(bool visible)
    {
        codeTree.Visible = visible;
        codeTreeSplitter.Visible = visible;
        if (visible)
            RefreshCodeTree();
    }

    // Use the menu state, not codeTree.Visible: Visible reads false until the form
    // itself is shown, which made the startup (session restore) refresh do nothing.
    private bool IsCodeTreeEnabled => treeViewMenuItem.Checked;

    private void ScheduleCodeTreeRefresh()
    {
        if (!IsCodeTreeEnabled) return;
        treeRefreshTimer.Stop();   // restart the countdown on every edit
        treeRefreshTimer.Start();
    }

    private void RefreshCodeTree()
    {
        if (!IsCodeTreeEnabled) return;
        if (!IsActiveTabBasic())
        {
            treeRefreshTimer.Stop();
            if (codeTree.Nodes.Count > 0) codeTree.Nodes.Clear();   // no stale labels on md/json/Text tabs
            return;
        }
        treeRefreshTimer.Stop();

        // Scan the active editor. Scintilla line i == index i after splitting on '\n'.
        var entries = new List<CodeTreeEntry>();
        var editor = ActiveEditor;
        if (editor != null)
        {
            string[] lines = editor.Text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].TrimEnd('\r');

                var fn = FnLineRegex.Match(line);
                if (fn.Success)
                {
                    entries.Add(new CodeTreeEntry(true, fn.Groups[1].Value + fn.Groups[2].Value, i));
                    continue;
                }

                var label = LabelLineRegex.Match(line);
                if (label.Success)
                    entries.Add(new CodeTreeEntry(false, "[" + label.Groups[1].Value.Trim() + "]", i));
            }
        }

        var fnEntries = entries.Where(x => x.IsFunction).ToList();
        var labelEntries = entries.Where(x => !x.IsFunction).ToList();

        // Same names as before (typical while typing): only update line numbers.
        // Keeps scroll position and selection instead of rebuilding the tree.
        // Root layout: [0] Functions, [1] empty spacer, [2] Labels
        if (codeTree.Nodes.Count == 3 &&
            NodesMatch(codeTree.Nodes[0], fnEntries) &&
            NodesMatch(codeTree.Nodes[2], labelEntries))
        {
            for (int i = 0; i < fnEntries.Count; i++) codeTree.Nodes[0].Nodes[i].Tag = fnEntries[i].Line;
            for (int i = 0; i < labelEntries.Count; i++) codeTree.Nodes[2].Nodes[i].Tag = labelEntries[i].Line;
            return;
        }

        // Remember the top visible node as (root index, child text): root texts contain counts that change
        var oldTop = codeTree.TopNode;
        int topRoot = oldTop == null ? -1 : (oldTop.Parent?.Index ?? oldTop.Index);
        string? topChild = oldTop?.Parent != null ? oldTop.Text : null;

        codeTree.BeginUpdate();
        try
        {
            codeTree.Nodes.Clear();
            var fnRoot = codeTree.Nodes.Add($"Functions ({fnEntries.Count})");
            codeTree.Nodes.Add(new TreeNode("") { Tag = SpacerTag });   // visual gap between the groups
            var labelRoot = codeTree.Nodes.Add($"Labels ({labelEntries.Count})");

            foreach (var e in fnEntries) fnRoot.Nodes.Add(new TreeNode(e.Text) { Tag = e.Line });
            foreach (var e in labelEntries) labelRoot.Nodes.Add(new TreeNode(e.Text) { Tag = e.Line });

            codeTree.ExpandAll();

            // Try to keep the same part of the list visible
            if (topRoot >= 0 && topRoot < codeTree.Nodes.Count)
            {
                var root = codeTree.Nodes[topRoot];
                var top = topChild == null
                    ? root
                    : root.Nodes.Cast<TreeNode>().FirstOrDefault(n => n.Text == topChild) ?? root;
                codeTree.TopNode = top;
            }
        }
        finally
        {
            codeTree.EndUpdate();
        }
    }

    private static bool NodesMatch(TreeNode root, List<CodeTreeEntry> entries)
    {
        if (root.Nodes.Count != entries.Count) return false;
        for (int i = 0; i < entries.Count; i++)
            if (root.Nodes[i].Text != entries[i].Text) return false;
        return true;
    }

    private void CodeTree_NodeMouseClick(object? sender, TreeNodeMouseClickEventArgs e)
    {
        if (e.Node?.Tag is not int line) return;   // root node clicked
        var editor = ActiveEditor;
        if (editor == null || line >= editor.Lines.Count) return;

        editor.Lines[line].Goto();
        editor.FirstVisibleLine = Math.Max(0, line - 2);   // target near the top, not the bottom edge

        // Give focus back to the editor after the TreeView has finished handling the click
        BeginInvoke(() => editor.Focus());
    }

    #endregion

    #region Editor Creation

    // Editor of the currently selected tab, or null if none
    private Scintilla? ActiveEditor =>
        tabControl.SelectedTab != null && _tabs.TryGetValue(tabControl.SelectedTab, out var tab)
            ? tab.Editor
            : null;

    // D189: the active tab is a BazzBasic tab when its lexer is vb
    private bool IsActiveTabBasic() =>
        tabControl.SelectedTab != null
        && _tabs.TryGetValue(tabControl.SelectedTab, out var tab)
        && tab.LexerName == "vb";

    // D189: extension -> lexer name. Unknown extension = vb (status quo); "Text" is manual-only.
    private static string LexerNameForPath(string? path) =>
        path == null ? "vb"
        : IOPath.GetExtension(path).ToLowerInvariant() switch
        {
            ".md" => "markdown",
            ".json" => "json",
            _ => "vb",
        };

    // D190: the EditorTab.LexerName field of the tab that owns this editor, looked up in
    // _tabs like the TextChanged handler does; "vb" when the editor is not yet registered
    // (CreateEditor path). The wrapper's editor.LexerName getter is not reliable for this
    // (it reports "container" for the Text lexer), so the field is the source of truth.
    private string LexerNameOfEditor(Scintilla editor)
    {
        foreach (var tab in _tabs.Values)
            if (tab.Editor == editor)
                return tab.LexerName;
        return "vb";
    }

    // D189: set one tab's lexer ("" = container/"Text"; LexerName="container" throws, see T33).
    // The single place that keeps EditorTab.LexerName, editor.LexerName, keyword sets,
    // colours, tree and combo in sync.
    private void SetTabLexer(EditorTab tab, string lexerName)
    {
        tab.LexerName = lexerName;
        var editor = tab.Editor;
        if (editor.LexerName != lexerName)
            editor.LexerName = lexerName;   // re-lexes on change; "" = SCI_SETLEXER 0 (container)
        if (lexerName == "vb")
        {
            editor.SetKeywords(0, KeywordsControl);
            editor.SetKeywords(1, KeywordsFunctions);
            editor.SetKeywords(2, KeywordsIO);
            editor.SetKeywords(3, KeywordsGraphics);
        }
        else if (lexerName == "json")
        {
            editor.SetKeywords(0, "true false null");   // D197: Lexilla JSON lexer marks true/false/null Keyword(11) only when in keyword set 0 (else Error(13)) - probe-proven 2026-12-08
            editor.SetKeywords(1, "");
            editor.SetKeywords(2, "");
            editor.SetKeywords(3, "");
        }
        // markdown/text: lexer ignores keyword sets, nothing to do
        ApplyEditorColors(editor);           // per-lexer branch inside (D189/D190)
        RefreshCodeTree();
        UpdateLexerComboBox();
    }

    private void ConfigureLexerForFile(Scintilla editor, EditorTab tab, string? path)
        => SetTabLexer(tab, LexerNameForPath(path));

    // D189: status-bar combo <- active tab's lexer.
    // D190: read the EditorTab.LexerName FIELD (looked up via _tabs), not the wrapper getter.
    private void UpdateLexerComboBox()
    {
        string lexerName = "vb";
        if (tabControl.SelectedTab != null && _tabs.TryGetValue(tabControl.SelectedTab, out var tab))
            lexerName = tab.LexerName;
        int idx = lexerName switch
        {
            "" => 0,            // Text
            "markdown" => 2,
            "json" => 3,
            _ => 1,             // "vb" (BazzBasic) and anything unknown
        };
        if (lexerComboBox.SelectedIndex != idx)
            lexerComboBox.SelectedIndex = idx;   // fires _Changed; the equal-lexer guard there returns
    }

    // D189: user picked a lexer in the status-bar combo
    private void LexerComboBox_Changed()
    {
        if (tabControl.SelectedTab == null || lexerComboBox.SelectedIndex < 0) return;
        if (!_tabs.TryGetValue(tabControl.SelectedTab, out var tab)) return;
        string lexerName = lexerComboBox.SelectedIndex switch { 0 => "", 1 => "vb", 2 => "markdown", _ => "json" };
        if (tab.LexerName == lexerName) return;
        SetTabLexer(tab, lexerName);
    }

    private Scintilla CreateEditor()
    {
        var editor = new Scintilla();
        editor.TextChanged += (s, e) => ScheduleCodeTreeRefresh();
        
        // Line number margin (margin 0)
        editor.Margins[0].Width = 45;
        editor.Margins[0].Type = MarginType.Number;
        
        // Small separator margin (margin 1) - creates gap between line numbers and code
        editor.Margins[1].Width = 8;
        editor.Margins[1].Type = MarginType.Symbol;
        
        // Configure lexer for BASIC-like syntax (also applies theme colors)
        ConfigureBazzBasicSyntax(editor);
        
        // Events
        // Mark the tab that owns THIS editor as modified (not the selected tab:
        // OpenFile sets the text before its tab is selected). Text set before
        // the tab is registered in _tabs (OpenFile, NewFile template) is ignored.
        editor.TextChanged += (s, e) =>
        {
            foreach (var tab in _tabs.Values)
            {
                if (tab.Editor != editor) continue;
                if (!tab.IsModified)
                {
                    tab.IsModified = true;
                    tab.TabPage.Text += " *";
                    tabControl.Invalidate(); // Redraw tabs
                }
                break;
            }
        };
        
        editor.UpdateUI += (s, e) =>
        {
            if (e.Change.HasFlag(UpdateChange.Selection))
            {
                UpdatePositionLabel();
            }
        };

        // Predictive Mode: reserved-word autocomplete list.
        // The list inserts the chosen word as written in AutoCompleteList (upper case),
        // replacing what was typed, so "pri" + Tab becomes "PRINT".
        editor.AutoCIgnoreCase = true;
        editor.AutoCAutoHide = true;              // close when nothing matches any more (e.g. "len$")
        editor.AutoCOrder = Order.PerformSort;
        editor.AutoCMaxHeight = 10;
        editor.CharAdded += Editor_CharAdded;

        // Only Tab accepts. Enter closes the list and is then handled normally (new line):
        // not marking the key handled lets Scintilla insert the line break.
        editor.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter && editor.AutoCActive)
                editor.AutoCCancel();
        };

        return editor;
    }

    #region Predictive Mode

    // Minimum typed letters before the list opens by itself (Ctrl+Space ignores this)
    private const int AutoCompleteMinChars = 3;

    // Opens the list after typing, when Predictive Mode is on and the caret is in code
    private void Editor_CharAdded(object? sender, CharAddedEventArgs e)
    {
        if (!IsActiveTabBasic()) return;
        if (!predictiveModeMenuItem.Checked) return;
        if (sender is not Scintilla editor || editor.AutoCActive) return;

        char c = (char)e.Char;
        if (!(char.IsLetterOrDigit(c) || c == '_')) return;

        ShowAutoComplete(editor, AutoCompleteMinChars);
    }

    // Ctrl+Space: open the list by hand, even with Predictive Mode off or nothing typed
    private void ShowAutoCompleteNow()
    {
        var editor = ActiveEditor;
        if (editor == null) return;
        if (!IsActiveTabBasic()) return;
        ShowAutoComplete(editor, 0);
    }

    private static void ShowAutoComplete(Scintilla editor, int minChars)
    {
        int pos = editor.CurrentPosition;
        int start = editor.WordStartPosition(pos, true);
        int length = pos - start;
        if (length < minChars) return;

        if (IsInCommentOrString(editor, pos)) return;

        editor.AutoCShow(length, AutoCompleteList);
    }

    // Uses the VB lexer's styles, so the rule is the same as the colouring
    // (the lexer runs also when View → Syntax Coloring is off).
    private static bool IsInCommentOrString(Scintilla editor, int pos)
    {
        if (pos == 0) return false;

        // The character just typed may not be styled yet: style the current line up to the caret
        int lineStart = editor.Lines[editor.LineFromPosition(pos)].Position;
        editor.Colorize(lineStart, pos);

        int style = editor.GetStyleAt(pos - 1);
        return style == Style.Vb.Comment            // ' and REM
            || style == Style.Vb.String             // "closed string"
            || style == Style.Vb.StringEol;         // "string still being typed
    }

    #endregion

    private void UpdatePositionLabel()
    {
        if (tabControl.SelectedTab != null && _tabs.TryGetValue(tabControl.SelectedTab, out var tab))
        {
            var editor = tab.Editor;
            int line = editor.CurrentLine + 1;
            int col = editor.GetColumn(editor.CurrentPosition) + 1;
            positionLabel.Text = $"Ln {line}, Col {col}";
        }
    }

    // Keyword lists must match the keyword dictionary in src/Lexer/Lexer.cs.
    // When adding a keyword there, add it here too (and to the syntax files in extras/).
    // Used both for syntax colouring and for the Predictive Mode list (AutoCompleteList).

    // Control flow, declarations, logic
    private const string KeywordsControl =
        "if then else elseif endif end while wend for to step next exit begin " +
        "dim let goto gosub return def fn include rem sleep " +
        "and or not true false on off";

    // Math & string functions, constants
    private const string KeywordsFunctions =
        "abs atan atan2 between inbetween ceil cint clamp cos deg distance exp floor int lerp log max min mod pow rad rnd round sgn sin sqr tan " +
        "grav grav_e phi pi hpi qpi tau euler fasttrig fastsin fastcos fastrad " +
        "au " +
        "bbver bbbuild prg_root " +
        "asc chr instr invert lcase left len ltrim mid repeat replace right rtrim srand split str trim ucase val fstring same " +
        "ticks time rgb";

    // I/O, files, network, arrays, program arguments
    private const string KeywordsIO =
        "print input cls color locate curpos getconsole inkey keydown waitkey " +
        "fileread filewrite fileappend fileexists filedelete filelist shell " +
        "httpget httppost httperror startlisten getrequest sendresponse stoplisten " +
        "openpipe readpipe closepipe " +
        "asjson asarray loadjson savejson asxml loadxml savexml base64encode base64decode sha256 " +
        "isset haskey delkey delarray join rowcount arrkey args argcount";

    // Graphics, mouse & sound
    private const string KeywordsGraphics =
        "screen screenlock fullscreen vsync line circle pset point paint b bf " +
        "loadimage loadshape loadsheet loadfont drawstring savescreen " +
        "moveshape drawshape rotateshape scaleshape showshape hideshape removeshape " +
        "mousex mousey mouseleft mouseright mousemiddle mousewheel mousehide mouseshow " +
        "gamepads padbutton padaxis padname padrumble " +
        "black white red green blue yellow cyan magenta gray orange transparent " +
        "loadsound soundonce soundoncewait soundrepeat soundstop soundstopall";

    // Words in the lists above that are NOT keywords but built-in constants, valid only
    // with the # suffix (BLACK#, PRG_ROOT#...; see InitBuiltinConstants and the system
    // constants in src/Interpreter/Interpreter.cs). The Predictive Mode list offers them
    // WITH the # (BLACK#), because without it they would be a syntax error.
    // Math constants are offered as PI#, TAU#... too: the # form is the documented one
    // (the plain PI, TAU... keywords in src/Lexer/Lexer.cs are leftovers).
    private const string ConstantOnlyWords =
        "pi hpi qpi tau euler phi grav grav_e " +
        "au bbver bbbuild prg_root " +
        "black white red green blue yellow cyan magenta gray orange transparent";

    // All keywords for Predictive Mode: upper case, no duplicates, sorted, space-separated
    private static readonly string AutoCompleteList = BuildAutoCompleteList();

    private static string BuildAutoCompleteList()
    {
        static string[] Words(string s) => s.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        var constantOnly = new HashSet<string>(Words(ConstantOnlyWords));

        return string.Join(" ",
            Words($"{KeywordsControl} {KeywordsFunctions} {KeywordsIO} {KeywordsGraphics}")
                .Select(w => constantOnly.Contains(w) ? w + "#" : w)
                .Select(w => w.ToUpperInvariant())
                .Distinct()
                .OrderBy(w => w, StringComparer.Ordinal));
    }

    private void ConfigureBazzBasicSyntax(Scintilla editor)
    {
        // Use VB lexer (closest to BASIC) - Scintilla 5 uses LexerName
        editor.LexerName = "vb";

        editor.SetKeywords(0, KeywordsControl);
        editor.SetKeywords(1, KeywordsFunctions);
        editor.SetKeywords(2, KeywordsIO);
        editor.SetKeywords(3, KeywordsGraphics);

        ApplyEditorColors(editor);
    }

    // Applies the current theme to one editor. Safe to call again on theme change.
    private void ApplyEditorColors(Scintilla editor)
    {
        var t = _theme;

        // Default style is copied to all styles by StyleClearAll
        editor.StyleResetDefault();
        editor.Styles[Style.Default].Font = "Consolas";
        editor.Styles[Style.Default].Size = 11;
        editor.Styles[Style.Default].BackColor = t.Back;
        editor.Styles[Style.Default].ForeColor = t.Fore;
        editor.StyleClearAll();

        // VB lexer style numbers, from the wrapper's Style.Vb (= Lexilla SCE_B_*).
        // Note: 8 = Date and 9 = StringEol; the keyword lists 2-4 are 10-12.
        const int SCE_B_DEFAULT = Style.Vb.Default;        // 0
        const int SCE_B_COMMENT = Style.Vb.Comment;        // 1
        const int SCE_B_NUMBER = Style.Vb.Number;          // 2
        const int SCE_B_KEYWORD = Style.Vb.Keyword;        // 3  SetKeywords(0)
        const int SCE_B_STRING = Style.Vb.String;          // 4
        const int SCE_B_OPERATOR = Style.Vb.Operator;      // 6
        const int SCE_B_IDENTIFIER = Style.Vb.Identifier;  // 7
        const int SCE_B_STRINGEOL = Style.Vb.StringEol;    // 9  string not closed yet (while typing)
        const int SCE_B_KEYWORD2 = Style.Vb.Keyword2;      // 10 SetKeywords(1)
        const int SCE_B_KEYWORD3 = Style.Vb.Keyword3;      // 11 SetKeywords(2)
        const int SCE_B_KEYWORD4 = Style.Vb.Keyword4;      // 12 SetKeywords(3)

        if (syntaxColoringMenuItem.Checked)
        {
            switch (LexerNameOfEditor(editor))   // D190/D194: per-lexer style mapping
            {
                case "vb":
                editor.Styles[SCE_B_DEFAULT].ForeColor = t.Fore;
                editor.Styles[SCE_B_COMMENT].ForeColor = t.Comment;
                editor.Styles[SCE_B_NUMBER].ForeColor = t.Number;
                editor.Styles[SCE_B_KEYWORD].ForeColor = t.Keyword;
                editor.Styles[SCE_B_KEYWORD].Bold = true;
                editor.Styles[SCE_B_STRING].ForeColor = t.String;
                editor.Styles[SCE_B_STRINGEOL].ForeColor = t.String;
                editor.Styles[SCE_B_OPERATOR].ForeColor = t.Operator;
                editor.Styles[SCE_B_IDENTIFIER].ForeColor = t.Fore;
                editor.Styles[SCE_B_KEYWORD2].ForeColor = t.Keyword2; // Functions
                editor.Styles[SCE_B_KEYWORD3].ForeColor = t.Keyword3; // I/O, files, arrays
                editor.Styles[SCE_B_KEYWORD4].ForeColor = t.Keyword4; // Graphics & sound
                break;
                case "markdown":
                    for (int h = Style.Markdown.Header1; h <= Style.Markdown.Header6; h++)   // 6..11
                    {
                        editor.Styles[h].ForeColor = t.Keyword;
                        editor.Styles[h].Bold = true;
                    }
                    editor.Styles[Style.Markdown.Strong1].Bold = true;
                    editor.Styles[Style.Markdown.Strong1].ForeColor = t.Fore;
                    editor.Styles[Style.Markdown.Strong2].Bold = true;
                    editor.Styles[Style.Markdown.Strong2].ForeColor = t.Fore;
                    editor.Styles[Style.Markdown.Em1].Italic = true;
                    editor.Styles[Style.Markdown.Em1].ForeColor = t.Fore;
                    editor.Styles[Style.Markdown.Em2].Italic = true;
                    editor.Styles[Style.Markdown.Em2].ForeColor = t.Fore;
                    editor.Styles[Style.Markdown.Code].ForeColor = t.String;
                    editor.Styles[Style.Markdown.Code2].ForeColor = t.String;
                    editor.Styles[Style.Markdown.CodeBk].ForeColor = t.String;
                    editor.Styles[Style.Markdown.PreChar].ForeColor = t.String;
                    editor.Styles[Style.Markdown.Link].ForeColor = t.Keyword2;
                    editor.Styles[Style.Markdown.BlockQuote].ForeColor = t.Comment;
                    editor.Styles[Style.Markdown.Strikeout].ForeColor = t.Comment;
                    editor.Styles[Style.Markdown.HRule].ForeColor = t.Operator;
                    editor.Styles[Style.Markdown.UListItem].ForeColor = t.Keyword3;
                    editor.Styles[Style.Markdown.OListItem].ForeColor = t.Keyword3;
                    editor.Styles[Style.Markdown.Default].ForeColor = t.Fore;
                    editor.Styles[Style.Markdown.LineBegin].ForeColor = t.Fore;
                    break;
                case "json":
                    editor.Styles[Style.Json.String].ForeColor = t.String;
                    editor.Styles[Style.Json.StringEol].ForeColor = t.String;
                    editor.Styles[Style.Json.EscapeSequence].ForeColor = t.String;
                    editor.Styles[Style.Json.PropertyName].ForeColor = t.Keyword3;
                    editor.Styles[Style.Json.Number].ForeColor = t.Number;
                    editor.Styles[Style.Json.Keyword].ForeColor = t.Keyword;      // true/false/null
                    editor.Styles[Style.Json.LdKeyword].ForeColor = t.Keyword;    // JSON-LD @keywords
                    editor.Styles[Style.Json.Operator].ForeColor = t.Operator;
                    editor.Styles[Style.Json.LineComment].ForeColor = t.Comment;
                    editor.Styles[Style.Json.BlockComment].ForeColor = t.Comment;
                    editor.Styles[Style.Json.Uri].ForeColor = t.Keyword2;
                    editor.Styles[Style.Json.CompactIRI].ForeColor = t.Keyword2;
                    editor.Styles[Style.Json.Error].ForeColor = t.String;         // see table J note
                    editor.Styles[Style.Json.Default].ForeColor = t.Fore;
                    break;
                // default: "" (Text) or unknown lexer - no mapping; StyleClearAll (:1273)
                // already set every style to Style.Default = theme fore/regular
            }
        }
        else
        {
            // Syntax coloring off (D194): flatten EVERY style of EVERY lexer. Style.Max does
            // not exist in the 5.6.0 wrapper (reflection-verified 2026-12-06), so use
            // Scintilla's STYLE_MAX = 255 (Styles.Count = 256, verified). Style.LineNumber (33)
            // is re-set after this branch; gutter, caret and selection keep their colours.
            for (int s = 0; s <= 255; s++)
            {
                editor.Styles[s].ForeColor = t.Fore;
                editor.Styles[s].Bold = false;
                editor.Styles[s].Italic = false;
            }
        }

        // Line numbers: a Number margin takes its background from Style.LineNumber,
        // Margins[n].BackColor only affects Symbol margins (that is why setting it on margin 0 did nothing).
        editor.Styles[Style.LineNumber].BackColor = t.Gutter;
        editor.Styles[Style.LineNumber].ForeColor = t.GutterFore;
        editor.Margins[1].BackColor = t.Gutter;

        editor.CaretForeColor = t.Caret;
        editor.SelectionBackColor = t.Selection;

        ApplyAutoCompleteColors(editor, t);
    }

    // Predictive Mode list colours. The ScintillaNET wrapper has no property for these,
    // so raw SCI_SETELEMENTCOLOUR / SCI_RESETELEMENTCOLOUR (values checked from the
    // wrapper's NativeMethods). Dark theme recolours the list, light uses Scintilla's defaults.
    private static void ApplyAutoCompleteColors(Scintilla editor, EditorTheme t)
    {
        const int SCI_SETELEMENTCOLOUR = 2753;
        const int SCI_RESETELEMENTCOLOUR = 2755;
        const int SC_ELEMENT_LIST = 0;
        const int SC_ELEMENT_LIST_BACK = 1;
        const int SC_ELEMENT_LIST_SELECTED = 2;
        const int SC_ELEMENT_LIST_SELECTED_BACK = 3;

        // Scintilla ColourAlpha: 0xAABBGGRR, fully opaque
        static IntPtr Rgba(Color c) => (IntPtr)(c.R | (c.G << 8) | (c.B << 16) | (0xFFL << 24));

        if (t.IsDark)
        {
            SendMessage(editor.Handle, SCI_SETELEMENTCOLOUR, (IntPtr)SC_ELEMENT_LIST, Rgba(t.Fore));
            SendMessage(editor.Handle, SCI_SETELEMENTCOLOUR, (IntPtr)SC_ELEMENT_LIST_BACK, Rgba(t.Back));
            SendMessage(editor.Handle, SCI_SETELEMENTCOLOUR, (IntPtr)SC_ELEMENT_LIST_SELECTED, Rgba(t.Fore));
            SendMessage(editor.Handle, SCI_SETELEMENTCOLOUR, (IntPtr)SC_ELEMENT_LIST_SELECTED_BACK, Rgba(t.Selection));
        }
        else
        {
            foreach (int element in new[] { SC_ELEMENT_LIST, SC_ELEMENT_LIST_BACK,
                                            SC_ELEMENT_LIST_SELECTED, SC_ELEMENT_LIST_SELECTED_BACK })
                SendMessage(editor.Handle, SCI_RESETELEMENTCOLOUR, (IntPtr)element, IntPtr.Zero);
        }
    }

    // Switch theme for the whole IDE and remember the choice
    private void SetTheme(EditorTheme theme)
    {
        _theme = theme;
        _settings.Theme = theme.Name;
        _settings.Save();

        foreach (var tab in _tabs.Values)
            ApplyEditorColors(tab.Editor);

        ApplyChromeTheme();
    }

    // Menus, status bar, tabs and title bar
    private void ApplyChromeTheme()
    {
        var t = _theme;

        if (t.IsDark)
        {
            var renderer = new ThemeRenderer(t);
            menuStrip.Renderer = renderer;
            statusStrip.Renderer = renderer;
        }
        else
        {
            menuStrip.RenderMode = ToolStripRenderMode.ManagerRenderMode;
            statusStrip.RenderMode = ToolStripRenderMode.ManagerRenderMode;
        }

        menuStrip.BackColor = t.ChromeBack;
        menuStrip.ForeColor = t.ChromeFore;
        statusStrip.BackColor = t.ChromeBack;
        statusStrip.ForeColor = t.ChromeFore;
        statusLabel.ForeColor = t.ChromeFore;
        positionLabel.ForeColor = t.ChromeFore;
        lexerComboBox.BackColor = t.ChromeBack;
        lexerComboBox.ForeColor = t.ChromeFore;
        lexerComboBox.ComboBox.BackColor = t.DropDownBack;
        lexerComboBox.ComboBox.ForeColor = t.ChromeFore;
        this.BackColor = t.ChromeBack;

        lightModeMenuItem.Checked = !t.IsDark;
        darkModeMenuItem.Checked = t.IsDark;

        tabControl.Invalidate();

        // Tree View uses the editor colours so it looks like part of the editor area
        codeTree.BackColor = t.Back;
        codeTree.ForeColor = t.Fore;
        codeTree.LineColor = t.GutterFore;
        codeTreeSplitter.BackColor = t.ChromeBack;

        if (IsHandleCreated)
            TitleBar.SetDark(Handle, t.IsDark);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        TitleBar.SetDark(Handle, _theme.IsDark);
    }

    #endregion

    #region Event Handlers

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Control)
        {
            switch (e.KeyCode)
            {
                case Keys.Space:
                    // Predictive Mode list by hand. SuppressKeyPress: no space typed into the editor.
                    ShowAutoCompleteNow();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    break;
                case Keys.N:
                    NewFile();
                    e.Handled = true;
                    break;
                case Keys.O:
                    OpenFile();
                    e.Handled = true;
                    break;
                case Keys.S:
                    SaveFile(e.Shift);
                    e.Handled = true;
                    break;
                case Keys.W:
                    CloseTab();
                    e.Handled = true;
                    break;
                case Keys.F:
                    ShowFindDialog();
                    e.Handled = true;
                    break;
                case Keys.H:
                    ShowReplaceDialog();
                    e.Handled = true;
                    break;
            }
        }
        else if (e.KeyCode == Keys.F5)
        {
            RunProgram();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.F3)
        {
            // Find next with last search term
            if (!string.IsNullOrEmpty(_lastSearchText))
            {
                FindReplaceDialog_FindNext(this, new FindEventArgs(_lastSearchText, false));
            }
            e.Handled = true;
        }
    }

    #endregion
}

// Helper class to track tab state
public class EditorTab
{
    public TabPage TabPage { get; }
    public Scintilla Editor { get; }
    public string? FilePath { get; set; }
    public bool IsModified { get; set; }
    public string LexerName { get; set; }   // Scintilla lexer name: "" = Text, "vb", "markdown", "json"

    public EditorTab(TabPage tabPage, Scintilla editor, string? filePath)
    {
        TabPage = tabPage;
        Editor = editor;
        FilePath = filePath;
        IsModified = false;
        LexerName = "vb";
    }
}

// Find/Replace event args
public class FindEventArgs : EventArgs
{
    public string SearchText { get; }
    public bool MatchCase { get; }

    public FindEventArgs(string searchText, bool matchCase)
    {
        SearchText = searchText;
        MatchCase = matchCase;
    }
}

public class ReplaceEventArgs : FindEventArgs
{
    public string ReplaceText { get; }

    public ReplaceEventArgs(string searchText, string replaceText, bool matchCase)
        : base(searchText, matchCase)
    {
        ReplaceText = replaceText;
    }
}
