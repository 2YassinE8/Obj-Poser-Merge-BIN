using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace RE4BinMerge
{
    /// <summary>
    /// "Searcher" tool: searches the All_EMs.txt list (which BIN / TPL belongs to which enemy / part)
    /// and shows the matching lines. The text is loaded from All_EMs.txt next to the exe if present,
    /// otherwise from the copy embedded in the exe. Pure UI, no dependency on the merge code.
    /// </summary>
    public sealed class SearcherPanel : Panel
    {
        private sealed class Section
        {
            public string Header = "";          // e.g. "em15 | Ganado"
            public string Id = "";              // e.g. "em15"
            public List<string> Lines = new List<string>();
        }

        private sealed class Hit
        {
            public Section Sec;
            public int LineIndex;               // index in Sec.Lines, -1 = the header itself
        }

        private static readonly Regex HeaderRx = new Regex(@"^\s*(em[0-9a-z]+)\s*\|", RegexOptions.IgnoreCase);

        private readonly List<Section> sections = new List<Section>();
        private readonly List<Hit> hits = new List<Hit>();
        private string sourceName = "";

        private TextBox txtSearch;
        private Button btnOpen, btnClear;
        private ListView lvResults;
        private RichTextBox rtbSection;
        private Label lblStatus;
        private string[] terms = new string[0];

        public SearcherPanel()
        {
            Dock = DockStyle.Fill;
            BuildUi();
            LoadDefault();
            RunSearch();
        }

        // ------------------------------------------------------------------ UI

        private void BuildUi()
        {
            Panel top = new Panel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(8, 8, 8, 4) };
            Label lbl = new Label { Text = "Search:", AutoSize = true, Location = new Point(10, 16) };
            txtSearch = new TextBox { Location = new Point(70, 13), Width = 360, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            btnClear = new Button { Text = "Clear", AutoSize = true, Location = new Point(440, 11), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            btnOpen = new Button { Text = "Open .txt file...", AutoSize = true, Location = new Point(510, 11), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            txtSearch.TextChanged += delegate { RunSearch(); };
            btnClear.Click += delegate { txtSearch.Text = ""; txtSearch.Focus(); };
            btnOpen.Click += delegate { OpenFileDialogAndLoad(); };
            top.Controls.Add(lbl);
            top.Controls.Add(txtSearch);
            top.Controls.Add(btnClear);
            top.Controls.Add(btnOpen);
            top.Resize += delegate
            {
                btnOpen.Left = top.ClientSize.Width - btnOpen.Width - 10;
                btnClear.Left = btnOpen.Left - btnClear.Width - 6;
                txtSearch.Width = Math.Max(120, btnClear.Left - txtSearch.Left - 8);
            };

            lblStatus = new Label { Dock = DockStyle.Bottom, Height = 24, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 0, 0), ForeColor = SystemColors.GrayText };

            SplitContainer split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical };

            lvResults = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, HideSelection = false, MultiSelect = false, GridLines = true };
            lvResults.Columns.Add("EM", 80);
            lvResults.Columns.Add("Enemy / group", 200);
            lvResults.Columns.Add("Match", 420);
            lvResults.SelectedIndexChanged += delegate { ShowSelected(); };
            lvResults.DoubleClick += delegate { CopySelectedLine(); };
            ContextMenuStrip cms = new ContextMenuStrip();
            cms.Items.Add("Copy line", null, delegate { CopySelectedLine(); });
            cms.Items.Add("Copy EM name", null, delegate { CopySelectedEm(); });
            lvResults.ContextMenuStrip = cms;

            rtbSection = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, BackColor = SystemColors.Window, Font = new Font("Consolas", 10f), WordWrap = false, DetectUrls = false };

            split.Panel1.Controls.Add(lvResults);
            split.Panel2.Controls.Add(rtbSection);
            bool splitDone = false;   // SplitterDistance can only be set once the control is wide enough
            split.SizeChanged += delegate
            {
                if (splitDone || split.Width < 600) return;
                try { split.SplitterDistance = split.Width * 55 / 100; splitDone = true; } catch { }
            };

            Controls.Add(split);          // Fill first, then the edge controls
            Controls.Add(lblStatus);
            Controls.Add(top);
        }

        /// <summary>Called by the host when the tool becomes visible.</summary>
        public void FocusSearch() { txtSearch.Focus(); txtSearch.SelectAll(); }

        // ------------------------------------------------------------------ loading

        private void LoadDefault()
        {
            try
            {
                string beside = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "All_EMs.txt");
                if (File.Exists(beside)) { LoadText(File.ReadAllText(beside), beside); return; }
            }
            catch { /* fall through to the embedded copy */ }

            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("All_EMs.txt"))
                {
                    if (s != null)
                    {
                        using (StreamReader r = new StreamReader(s, Encoding.UTF8))
                            LoadText(r.ReadToEnd(), "All_EMs.txt (built-in)");
                        return;
                    }
                }
            }
            catch { }
            sourceName = "";
        }

        private void OpenFileDialogAndLoad()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "Choose the enemy list (.txt)";
                dlg.Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    LoadText(File.ReadAllText(dlg.FileName), dlg.FileName);
                    RunSearch();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Could not read the file:\n" + ex.Message, "Searcher", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void LoadText(string text, string name)
        {
            sections.Clear();
            sourceName = name;
            Section cur = new Section { Header = "(top of file)", Id = "" };
            sections.Add(cur);
            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            foreach (string raw in lines)
            {
                Match m = HeaderRx.Match(raw);
                if (m.Success)
                {
                    cur = new Section { Header = raw.Trim(), Id = m.Groups[1].Value };
                    sections.Add(cur);
                    cur.Lines.Add(raw.TrimEnd());
                }
                else cur.Lines.Add(raw.TrimEnd());
            }
            // drop the empty "(top of file)" section when the file starts with an enemy header
            if (sections.Count > 1 && !HasContent(sections[0])) sections.RemoveAt(0);
        }

        private static bool HasContent(Section s)
        {
            foreach (string l in s.Lines) if (l.Trim().Length > 0) return true;
            return false;
        }

        // ------------------------------------------------------------------ searching

        private void RunSearch()
        {
            string q = txtSearch.Text.Trim();
            terms = q.Length == 0 ? new string[0] : q.ToLowerInvariant().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

            hits.Clear();
            lvResults.BeginUpdate();
            lvResults.Items.Clear();

            if (sections.Count == 0)
            {
                lvResults.EndUpdate();
                rtbSection.Clear();
                lblStatus.Text = "No list loaded - click \"Open .txt file...\" and choose All_EMs.txt.";
                return;
            }

            foreach (Section sec in sections)
            {
                string title = TitleOf(sec);
                if (terms.Length == 0)
                {
                    // nothing typed: list every enemy once
                    if (sec.Id.Length > 0) AddHit(sec, -1, title);
                    continue;
                }
                for (int i = 0; i < sec.Lines.Count; i++)
                {
                    string line = sec.Lines[i].Trim();
                    if (line.Length == 0 || IsSeparator(line)) continue;
                    bool isHeader = HeaderRx.IsMatch(line);
                    string hay = (sec.Header + " " + (isHeader ? "" : line)).ToLowerInvariant();
                    if (AllTermsIn(hay))
                        AddHit(sec, isHeader ? -1 : i, line);
                }
            }
            lvResults.EndUpdate();

            if (terms.Length == 0)
                lblStatus.Text = sections.Count + " enemies loaded from " + sourceName + ".  Type to search (e.g. \"villager head\", \"em15\", \"dog\", \"003.tpl\").";
            else
                lblStatus.Text = hits.Count + " result(s) for \"" + q + "\"   -   source: " + sourceName;

            if (lvResults.Items.Count > 0) lvResults.Items[0].Selected = true;
            else rtbSection.Clear();
        }

        private void AddHit(Section sec, int lineIndex, string matchText)
        {
            hits.Add(new Hit { Sec = sec, LineIndex = lineIndex });
            string title = TitleOf(sec);
            ListViewItem it = new ListViewItem(sec.Id.Length > 0 ? sec.Id : "-");
            it.SubItems.Add(title);
            it.SubItems.Add(matchText);
            lvResults.Items.Add(it);
        }

        private bool AllTermsIn(string hay)
        {
            foreach (string t in terms) if (hay.IndexOf(t, StringComparison.Ordinal) < 0) return false;
            return true;
        }

        private static bool IsSeparator(string line)
        {
            foreach (char c in line) if (c != '=' && c != '-') return false;
            return true;
        }

        private static string TitleOf(Section sec)
        {
            int p = sec.Header.IndexOf('|');
            return p >= 0 ? sec.Header.Substring(p + 1).Trim() : sec.Header;
        }

        // ------------------------------------------------------------------ result display

        private Hit SelectedHit()
        {
            if (lvResults.SelectedIndices.Count == 0) return null;
            int i = lvResults.SelectedIndices[0];
            return i >= 0 && i < hits.Count ? hits[i] : null;
        }

        private void ShowSelected()
        {
            Hit h = SelectedHit();
            if (h == null) return;

            // show the whole enemy section (blank-line runs collapsed), highlight matching lines
            StringBuilder sb = new StringBuilder();
            int[] starts = new int[h.Sec.Lines.Count];
            bool prevBlank = true;
            for (int i = 0; i < h.Sec.Lines.Count; i++)
            {
                string l = h.Sec.Lines[i];
                bool blank = l.Trim().Length == 0;
                if (blank && prevBlank) { starts[i] = -1; continue; }
                starts[i] = sb.Length;
                sb.Append(l).Append('\n');
                prevBlank = blank;
            }

            rtbSection.SuspendLayout();
            rtbSection.Text = sb.ToString();
            rtbSection.SelectAll();
            rtbSection.SelectionBackColor = SystemColors.Window;
            rtbSection.SelectionColor = SystemColors.WindowText;
            rtbSection.SelectionFont = rtbSection.Font;

            if (starts.Length > 0 && starts[0] >= 0)
            {
                rtbSection.Select(starts[0], h.Sec.Lines[0].Length);
                rtbSection.SelectionFont = new Font(rtbSection.Font, FontStyle.Bold);
            }

            if (terms.Length > 0)
            {
                for (int i = 0; i < h.Sec.Lines.Count; i++)
                {
                    if (starts[i] < 0) continue;
                    string l = h.Sec.Lines[i];
                    string low = l.ToLowerInvariant();
                    bool any = false;
                    foreach (string t in terms)
                    {
                        int from = 0;
                        while (true)
                        {
                            int p = low.IndexOf(t, from, StringComparison.Ordinal);
                            if (p < 0) break;
                            any = true;
                            rtbSection.Select(starts[i] + p, t.Length);
                            rtbSection.SelectionBackColor = Color.Gold;
                            from = p + Math.Max(1, t.Length);
                        }
                    }
                    if (any && i == h.LineIndex)
                    {
                        rtbSection.Select(starts[i], l.Length);
                        rtbSection.SelectionColor = Color.DarkBlue;
                    }
                }
            }

            // scroll to the selected line
            int target = h.LineIndex >= 0 && h.LineIndex < starts.Length && starts[h.LineIndex] >= 0 ? starts[h.LineIndex] : 0;
            rtbSection.Select(target, 0);
            rtbSection.ScrollToCaret();
            rtbSection.ResumeLayout();
        }

        private void CopySelectedLine()
        {
            Hit h = SelectedHit();
            if (h == null) return;
            string s = h.LineIndex >= 0 ? h.Sec.Lines[h.LineIndex].Trim() : h.Sec.Header;
            try { Clipboard.SetText(s); lblStatus.Text = "Copied: " + s; } catch { }
        }

        private void CopySelectedEm()
        {
            Hit h = SelectedHit();
            if (h == null || h.Sec.Id.Length == 0) return;
            try { Clipboard.SetText(h.Sec.Id); lblStatus.Text = "Copied: " + h.Sec.Id; } catch { }
        }
    }
}
