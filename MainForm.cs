using System.Diagnostics;
using System.Drawing;
using System.Text.RegularExpressions;

namespace P4Search;

public partial class MainForm : Form
{
    private readonly AppSettings _settings;
    private Panel _searchPanel = null!;
    private Panel _resultsPanel = null!;
    private ComboBox _streamComboBox = null!;
    private TextBox _searchTextBox = null!;
    private Button _searchButton = null!;
    private ProgressBar _loadingSpinner = null!;
    private Label _loadingLabel = null!;
    private Button _backButton = null!;
    private DataGridView _resultsGrid = null!;
    private Label _resultsLabel = null!;

    private static readonly Color DarkBg = Color.FromArgb(30, 30, 30);
    private static readonly Color DarkSurface = Color.FromArgb(45, 45, 48);
    private static readonly Color DarkInput = Color.FromArgb(55, 55, 60);
    private static readonly Color DarkBorder = Color.FromArgb(70, 70, 75);
    private static readonly Color Accent = Color.FromArgb(0, 120, 212);
    private static readonly Color AccentHover = Color.FromArgb(10, 140, 230);
    private static readonly Color TextPrimary = Color.FromArgb(230, 230, 230);
    private static readonly Color TextSecondary = Color.FromArgb(160, 160, 165);
    private static readonly Color GridRowBg = Color.FromArgb(40, 40, 43);
    private static readonly Color GridAltRowBg = Color.FromArgb(48, 48, 52);
    private static readonly Color GridHeaderBg = Color.FromArgb(55, 55, 60);
    private static readonly Color GridSelectedBg = Color.FromArgb(60, 90, 130);

    public MainForm()
    {
        _settings = SettingsManager.Load();

        SuspendLayout();
        InitForm();
        InitSearchPanel();
        InitResultsPanel();
        ResumeLayout(false);

        PerformLayout();
        Resize += (s, e) => { if (_resultsPanel.Visible) ResizeResultsGrid(); };
    }

    private void InitForm()
    {
        Text = "P4 Stream Search";
        Size = new Size(900, 600);
        MinimumSize = new Size(700, 450);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = DarkBg;
        Padding = new Padding(0);
    }

    private void InitSearchPanel()
    {
        _searchPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = DarkBg,
            Padding = new Padding(40, 30, 40, 0)
        };

        var titleLabel = new Label
        {
            Text = "P4 Stream Search",
            Font = new Font("Segoe UI", 20f, FontStyle.Bold),
            ForeColor = TextPrimary,
            AutoSize = true,
            Location = new Point(40, 20)
        };

        var subtitleLabel = new Label
        {
            Text = "Search Perforce changelist history",
            Font = new Font("Segoe UI", 10f),
            ForeColor = TextSecondary,
            AutoSize = true,
            Location = new Point(42, 52)
        };

        var streamLabel = new Label
        {
            Text = "Stream Address",
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            ForeColor = TextSecondary,
            AutoSize = true,
            Location = new Point(40, 110)
        };

        _streamComboBox = new ComboBox
        {
            Location = new Point(40, 135),
            Size = new Size(600, 23),
            DropDownStyle = ComboBoxStyle.DropDown,
            Font = new Font("Segoe UI", 10f),
            BackColor = DarkInput,
            ForeColor = TextPrimary,
            FlatStyle = FlatStyle.Flat
        };
        _streamComboBox.DropDownHeight = 150;
        _streamComboBox.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
        _streamComboBox.AutoCompleteSource = AutoCompleteSource.ListItems;
        foreach (var recent in _settings.RecentStreamAddresses)
        {
            _streamComboBox.Items.Add(recent);
        }
        if (_settings.RecentStreamAddresses.Count > 0)
        {
            _streamComboBox.Text = _settings.RecentStreamAddresses[0];
        }

        var searchLabel = new Label
        {
            Text = "Search Term",
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            ForeColor = TextSecondary,
            AutoSize = true,
            Location = new Point(40, 195)
        };

        _searchTextBox = new TextBox
        {
            Location = new Point(40, 220),
            Size = new Size(600, 23),
            Font = new Font("Segoe UI", 10f),
            BackColor = DarkInput,
            ForeColor = TextPrimary,
            BorderStyle = BorderStyle.FixedSingle
        };
        _searchTextBox.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ExecuteSearch();
            }
        };

        _searchButton = new Button
        {
            Location = new Point(40, 280),
            Size = new Size(140, 38),
            Text = "Search",
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            BackColor = Accent,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
        _searchButton.FlatAppearance.BorderSize = 0;
        _searchButton.Click += (s, e) => ExecuteSearch();
        _searchButton.MouseEnter += (s, e) => _searchButton.BackColor = AccentHover;
        _searchButton.MouseLeave += (s, e) => _searchButton.BackColor = Accent;

        _loadingSpinner = new ProgressBar
        {
            Location = new Point(40, 300),
            Size = new Size(400, 4),
            Style = ProgressBarStyle.Marquee,
            BackColor = DarkInput,
            Visible = false
        };

        _loadingLabel = new Label
        {
            Text = "Searching...",
            Font = new Font("Segoe UI", 11f),
            ForeColor = TextSecondary,
            AutoSize = true,
            Location = new Point(460, 297),
            Visible = false
        };

        _searchPanel.Controls.AddRange(new Control[]
        {
            titleLabel, subtitleLabel, streamLabel, _streamComboBox,
            searchLabel, _searchTextBox, _searchButton,
            _loadingSpinner, _loadingLabel
        });

        Controls.Add(_searchPanel);
    }

    private void InitResultsPanel()
    {
        _resultsPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = DarkBg,
            Visible = false,
            Padding = new Padding(0)
        };

        _backButton = new Button
        {
            Location = new Point(20, 20),
            Size = new Size(36, 36),
            Text = "←",
            Font = new Font("Segoe UI", 16f, FontStyle.Bold),
            BackColor = DarkSurface,
            ForeColor = TextPrimary,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            TextAlign = ContentAlignment.MiddleCenter
        };
        _backButton.FlatAppearance.BorderSize = 0;
        _backButton.Click += (s, e) => ShowSearchScreen();
        _backButton.MouseEnter += (s, e) => _backButton.BackColor = DarkBorder;
        _backButton.MouseLeave += (s, e) => _backButton.BackColor = DarkSurface;

        _resultsLabel = new Label
        {
            Text = "Search Results",
            Font = new Font("Segoe UI", 14f, FontStyle.Bold),
            ForeColor = TextPrimary,
            AutoSize = true,
            Location = new Point(70, 27)
        };

        _resultsGrid = new DataGridView
        {
            Location = new Point(20, 70),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
            BackgroundColor = DarkBg,
            BorderStyle = BorderStyle.None,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            AllowUserToResizeColumns = false,
            AllowUserToOrderColumns = false,
            ReadOnly = true,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.CellSelect,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            Font = new Font("Segoe UI", 9f),
            RowTemplate = { Height = 30, MinimumHeight = 30 },
            ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableAlwaysIncludeHeaderText,
            AlternatingRowsDefaultCellStyle = { BackColor = GridAltRowBg },
            ScrollBars = ScrollBars.Vertical,
            RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.DisableResizing
        };
        _resultsGrid.SizeChanged += (s, e) => AutoResizeRows();
        _resultsGrid.MouseDown += (s, e) =>
        {
            if (e.Button == MouseButtons.Right)
            {
                var hitTest = _resultsGrid.HitTest(e.X, e.Y);
                if (hitTest.RowIndex >= 0 && hitTest.ColumnIndex >= 0)
                {
                    _resultsGrid.CurrentCell = _resultsGrid.Rows[hitTest.RowIndex].Cells[hitTest.ColumnIndex];
                }
            }
        };
        _resultsPanel.Resize += (s, e) => ResizeResultsGrid();
        _resultsGrid.DefaultCellStyle.SelectionBackColor = GridSelectedBg;
        _resultsGrid.DefaultCellStyle.SelectionForeColor = Color.White;
        _resultsGrid.DefaultCellStyle.BackColor = GridRowBg;
        _resultsGrid.DefaultCellStyle.ForeColor = TextPrimary;
        _resultsGrid.DefaultCellStyle.Padding = new Padding(6, 4, 6, 4);
        _resultsGrid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        _resultsGrid.EnableHeadersVisualStyles = false;
        _resultsGrid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        _resultsGrid.RowHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        _resultsGrid.ColumnHeadersHeight = 35;
        _resultsGrid.ColumnHeadersDefaultCellStyle.BackColor = GridHeaderBg;
        _resultsGrid.ColumnHeadersDefaultCellStyle.ForeColor = TextSecondary;
        _resultsGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
        _resultsGrid.ColumnHeadersDefaultCellStyle.SelectionBackColor = GridHeaderBg;
        _resultsGrid.ColumnHeadersDefaultCellStyle.SelectionForeColor = TextSecondary;
        _resultsGrid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
        _resultsGrid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 4, 6, 4);
        _resultsGrid.GridColor = DarkBorder;

        var gridContextMenu = new ContextMenuStrip();
        var copyItem = new ToolStripMenuItem("Copy");
        copyItem.Click += (s, e) =>
        {
            var cell = _resultsGrid.CurrentCell;
            if (cell != null && cell.Value != null)
            {
                Clipboard.SetText(cell.Value.ToString()!);
            }
        };
        gridContextMenu.Items.Add(copyItem);

        var viewInP4VItem = new ToolStripMenuItem("View in P4V");
        viewInP4VItem.Click += (s, e) =>
        {
            var row = _resultsGrid.CurrentCell?.RowIndex;
            if (row == null || row < 0) return;
            var change = _resultsGrid.Rows[row.Value].Cells["Change"].Value?.ToString();
            if (string.IsNullOrEmpty(change)) return;

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "p4v",
                    Arguments = $"-c {change}",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not open P4V: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        };
        gridContextMenu.Items.Add(viewInP4VItem);
        _resultsGrid.ContextMenuStrip = gridContextMenu;

        var colChange = new DataGridViewTextBoxColumn
        {
            HeaderText = "Changelist",
            Name = "Change",
            Width = 100,
            FillWeight = 12
        };
        var colDate = new DataGridViewTextBoxColumn
        {
            HeaderText = "Date",
            Name = "Date",
            Width = 100,
            FillWeight = 12
        };
        var colAuthor = new DataGridViewTextBoxColumn
        {
            HeaderText = "Author",
            Name = "Author",
            Width = 130,
            FillWeight = 16
        };
        var colDesc = new DataGridViewTextBoxColumn
        {
            HeaderText = "Description",
            Name = "Description",
            Width = 500,
            FillWeight = 60
        };
        _resultsGrid.Columns.AddRange(colChange, colDate, colAuthor, colDesc);

        _resultsPanel.Controls.AddRange(new Control[]
        {
            _backButton, _resultsLabel, _resultsGrid
        });

        Controls.Add(_resultsPanel);
    }

    private void ShowSearchScreen()
    {
        _resultsPanel.Visible = false;
        _searchPanel.Visible = true;
        _searchTextBox.Focus();
    }

    private void ShowResultsScreen()
    {
        _searchPanel.Visible = false;
        _resultsPanel.Visible = true;
        ResizeResultsGrid();
    }

    private async void ExecuteSearch()
    {
        var stream = _streamComboBox.Text.Trim();
        var searchTerm = _searchTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(stream))
        {
            _streamComboBox.Focus();
            return;
        }
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            _searchTextBox.Focus();
            return;
        }

        SetLoading(true);

        var (results, error) = await Task.Run(() => RunP4Search(stream, searchTerm));

        SetLoading(false);

        if (!string.IsNullOrEmpty(error))
        {
            MessageBox.Show(error, "Search Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        if (results.Count > 0)
        {
            _resultsGrid.Rows.Clear();
            foreach (var r in results)
            {
                _resultsGrid.Rows.Add(r.Change, r.Date, r.Author, r.Description);
            }
            _resultsLabel.Text = $"Search Results ({results.Count} found)";
        }
        else
        {
            _resultsGrid.Rows.Clear();
            _resultsLabel.Text = "No results found";
        }

        AutoResizeRows();

        SaveRecentStream(stream);
        ShowResultsScreen();
    }

    private void SetLoading(bool loading)
    {
        _streamComboBox.Enabled = !loading;
        _searchTextBox.Enabled = !loading;
        _searchButton.Enabled = !loading;
        _loadingSpinner.Visible = loading;
        _loadingLabel.Visible = loading;
        _searchButton.Visible = !loading;
    }

    private void AutoResizeRows()
    {
        if (_resultsGrid.Columns["Description"] == null) return;

        var descCol = _resultsGrid.Columns["Description"];
        using var g = _resultsGrid.CreateGraphics();
        var font = _resultsGrid.DefaultCellStyle.Font;

        foreach (DataGridViewRow row in _resultsGrid.Rows)
        {
            if (row.Cells["Description"]?.Value == null)
            {
                row.Height = 30;
                continue;
            }

            var desc = row.Cells["Description"].Value.ToString()!;
            var cellPadding = 12;
            var availableWidth = descCol.Width - cellPadding;

            var size = TextRenderer.MeasureText(g, desc, font, new Size(availableWidth, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);

            row.Height = Math.Max(30, size.Height + 8);
        }
    }

    private void ResizeResultsGrid()
    {
        var panel = _resultsPanel;
        _resultsGrid.Size = new Size(
            panel.ClientSize.Width - 40,
            panel.ClientSize.Height - 90);
    }

    private void SaveRecentStream(string stream)
    {
        _settings.RecentStreamAddresses.Remove(stream);
        _settings.RecentStreamAddresses.Insert(0, stream);
        while (_settings.RecentStreamAddresses.Count > 5)
        {
            _settings.RecentStreamAddresses.RemoveAt(5);
        }

        _streamComboBox.Items.Clear();
        foreach (var recent in _settings.RecentStreamAddresses)
        {
            _streamComboBox.Items.Add(recent);
        }

        SettingsManager.Save(_settings);
    }

    private static (List<ChangelistEntry> Results, string? Error) RunP4Search(string stream, string searchTerm)
    {
        var results = new List<ChangelistEntry>();

        try
        {
            var escapedSearchTerm = searchTerm.Replace("'", "''");
            var psi = new ProcessStartInfo
            {
                FileName = "powershell",
                Arguments = $"-NoProfile -Command \"p4 changes -L -s submitted {stream} | Select-String '{escapedSearchTerm}' -Context 3,0\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                WorkingDirectory = Environment.CurrentDirectory
            };

            using var process = Process.Start(psi);
            if (process == null) return (results, null);

            var output = process.StandardOutput.ReadToEnd();
            var stderr = process.StandardError.ReadToEnd();
            process.WaitForExit();

            if (process.ExitCode != 0 && !string.IsNullOrWhiteSpace(output))
                return (results, $"p4 command failed: {stderr.Trim()}");

            if (string.IsNullOrWhiteSpace(output)) return (results, null);

            var headerRegex = new Regex(@"^\s*Change\s+(\d+)\s+on\s+(\S+)\s+by\s+(\S+)", RegexOptions.Multiline);
            var matches = headerRegex.Matches(output);

            for (int i = 0; i < matches.Count; i++)
            {
                var match = matches[i];
                var change = match.Groups[1].Value;
                var date = match.Groups[2].Value;
                var author = match.Groups[3].Value;

                if (DateTime.TryParseExact(date, "yyyy/MM/dd", null, System.Globalization.DateTimeStyles.None, out var parsedDate))
                {
                    date = parsedDate.ToString("dd/MM/yyyy");
                }

                var descStart = match.Index + match.Length;
                var descEnd = (i + 1 < matches.Count) ? matches[i + 1].Index : output.Length;
                var descBlock = output.Substring(descStart, descEnd - descStart);

                var descLines = descBlock.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(l => l.Trim().TrimStart('>').Trim())
                    .Where(l => !string.IsNullOrEmpty(l) && !l.StartsWith("Change "))
                    .ToList();

                var description = string.Join(" ", descLines);

                results.Add(new ChangelistEntry(change, date, author, description));
            }
        }
        catch (Exception ex)
        {
            return (results, ex.Message);
        }

        return (results, null);
    }
}

public record ChangelistEntry(string Change, string Date, string Author, string Description);
