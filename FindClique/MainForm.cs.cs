using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CliqueFinder
{
    public class CanvasPanel : Panel
    {
        public CanvasPanel()
        {
            this.DoubleBuffered = true;
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        }
    }

    public class MainForm : Form
    {
        private Graph? currentGraph;
        private TextBox txtVerticesCount, txtV1, txtV2;
        private Label lblResultSize, lblResultTime, lblStatus;
        private CanvasPanel canvas; 
        private Panel sidebar;
        private List<int>? _lastClique;
        private string _lastAlgoName = "";
        private double _lastTime = 0;

        public MainForm()
        {
            this.Text = "Graph Analytics Professional";
            this.Size = new Size(1150, 920);
            this.BackColor = Color.White;
            this.Font = new Font("Segoe UI Variable Text", 10);
            this.StartPosition = FormStartPosition.CenterScreen;

            sidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 280,
                BackColor = Color.FromArgb(252, 252, 252),
                Padding = new Padding(25)
            };
            sidebar.Paint += (s, e) =>
                e.Graphics.DrawLine(new Pen(Color.FromArgb(225, 225, 225)), 279, 0, 279, sidebar.Height);

            int y = 30;

            sidebar.Controls.Add(new Label
            {
                Text = "КЕРУВАННЯ",
                Font = new Font("Segoe UI Variable Display", 12, FontStyle.Bold),
                Top = y,
                Width = 230
            });
            y += 50;

            AddInputGroup(sidebar, "Кількість вершин (2-100):", txtVerticesCount = new TextBox(), ref y);
            txtVerticesCount.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; BtnCreate_Click(s, e); }
            };
            y += 5;

            AddButton(sidebar, "СТВОРИТИ ПУСТИЙ ГРАФ", ref y, Color.Black, BtnCreate_Click);
            AddButton(sidebar, "ГЕНЕРУВАТИ ВИПАДКОВИЙ", ref y, Color.FromArgb(55, 55, 55), BtnRandom_Click);
            AddButton(sidebar, "ОЧИСТИТИ ГРАФ", ref y, Color.FromArgb(100, 100, 100), BtnClear_Click);
            AddButton(sidebar, "ЗАВАНТАЖИТИ З ФАЙЛУ", ref y, Color.FromArgb(70, 70, 70), BtnLoad_Click);
            y += 20;

            sidebar.Controls.Add(new Label
            {
                Text = "ДОДАТИ РЕБРО",
                Font = new Font("Segoe UI Variable Display", 9, FontStyle.Bold),
                Top = y,
                Width = 230
            });
            y += 25;

            txtV1 = new TextBox { Top = y, Left = 25, Width = 95, PlaceholderText = "Від" };
            txtV2 = new TextBox { Top = y, Left = 130, Width = 95, PlaceholderText = "До" };
            txtV1.KeyDown += HandleEdgeEnter;
            txtV2.KeyDown += HandleEdgeEnter;
            sidebar.Controls.Add(txtV1);
            sidebar.Controls.Add(txtV2);
            y += 35;

            AddButton(sidebar, "ДОДАТИ РЕБРО", ref y, Color.FromArgb(80, 80, 80), BtnAddEdge_Click);
            y += 20;

            AddButton(sidebar, "БРОН-КЕРБОШ", ref y, Color.Black,
                (s, e) => _ = RunAlgorithmAsync("BK"));
            AddButton(sidebar, "ЖАДІБНИЙ ПОШУК", ref y, Color.Black,
                (s, e) => _ = RunAlgorithmAsync("Greedy"));
            AddButton(sidebar, "ЗБЕРЕГТИ ЗВІТ", ref y, Color.FromArgb(40, 40, 40), BtnSave_Click);
            AddButton(sidebar, "АНАЛІЗ ПРОДУКТИВНОСТІ", ref y, Color.FromArgb(30, 30, 30),
                (s, e) => _ = RunBenchmarkAsync());
            y += 20;

            sidebar.Controls.Add(new Label
            {
                Text = "РЕЗУЛЬТАТИ АНАЛІЗУ",
                Font = new Font("Segoe UI Variable Display", 9, FontStyle.Bold),
                Top = y,
                Width = 230
            });
            y += 30;

            lblResultSize = new Label { Text = "Розмір кліки: —", Top = y, Width = 230, ForeColor = Color.Gray };
            sidebar.Controls.Add(lblResultSize);
            y += 25;

            lblResultTime = new Label { Text = "Час: — мс", Top = y, Width = 230, ForeColor = Color.Gray };
            sidebar.Controls.Add(lblResultTime);
            y += 28;

            lblStatus = new Label
            {
                Text = "",
                Top = y,
                Width = 230,
                ForeColor = Color.FromArgb(100, 100, 100),
                Font = new Font("Segoe UI Variable Text", 8)
            };
            sidebar.Controls.Add(lblStatus);

            canvas = new CanvasPanel { Dock = DockStyle.Fill, BackColor = Color.White };
            canvas.Paint += Canvas_Paint;

            this.Controls.Add(canvas);
            this.Controls.Add(sidebar);
        }

        private void AddInputGroup(Panel p, string label, TextBox tb, ref int y)
        {
            p.Controls.Add(new Label { Text = label, Top = y, Width = 230 });
            y += 25;
            tb.Top = y; tb.Left = 25; tb.Width = 210; tb.BorderStyle = BorderStyle.FixedSingle;
            p.Controls.Add(tb);
            y += 35;
        }

        private void AddButton(Panel p, string text, ref int y, Color color, EventHandler handler)
        {
            var b = new Button
            {
                Text = text,
                Top = y,
                Left = 25,
                Width = 210,
                Height = 38,
                FlatStyle = FlatStyle.Flat,
                BackColor = color,
                ForeColor = Color.White,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Variable Display", 8, FontStyle.Bold)
            };
            b.FlatAppearance.BorderSize = 0;
            b.Click += handler;
            p.Controls.Add(b);
            y += 43;
        }

        private void HandleEdgeEnter(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; BtnAddEdge_Click(sender, e); }
        }

        private void ShowError(string message) =>
            MessageBox.Show(message, "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        private void SetRunningState(bool running)
        {
            foreach (Control c in sidebar.Controls)
                if (c is Button b) b.Enabled = !running;

            lblStatus.Text = running ? "⏳ Виконується..." : "";

            if (running)
            {
                lblResultSize.Text = "Обчислення...";
                lblResultTime.Text = "Зачекайте...";
                lblResultSize.ForeColor = Color.Gray;
                lblResultTime.ForeColor = Color.Gray;
            }
        }

        private void ResetCanvas()
        {
            _lastClique = null;
            canvas.Tag = null;
            lblResultSize.Text = "Розмір кліки: —";
            lblResultSize.ForeColor = Color.Gray;
            lblResultTime.Text = "Час: — мс";
            lblResultTime.ForeColor = Color.Gray;
            lblStatus.Text = "";
            canvas.Invalidate();
        }

        private void BtnCreate_Click(object? sender, EventArgs e)
        {
            if (!InputValidator.TryParseGraphSize(txtVerticesCount.Text.Trim(), out int val, out string errMsg))
            {
                ShowError(errMsg);
                return;
            }
            currentGraph = new Graph(val);
            ResetCanvas();
            txtV1.Focus();
        }

        private void BtnRandom_Click(object? sender, EventArgs e)
        {
            if (!InputValidator.TryParseGraphSize(txtVerticesCount.Text.Trim(), out int val, out string errMsg))
            {
                ShowError(errMsg);
                return;
            }
            currentGraph = Graph.GenerateRandom(val, 0.35, new Random());
            ResetCanvas();
        }

        private void BtnClear_Click(object? sender, EventArgs e)
        {
            if (currentGraph == null) { ShowError("Граф не створений."); return; }
            currentGraph = new Graph(currentGraph.VerticesCount);
            ResetCanvas();
        }

        private void BtnAddEdge_Click(object? sender, EventArgs e)
        {
            if (!InputValidator.TryParseEdge(txtV1.Text.Trim(), txtV2.Text.Trim(), currentGraph, out int v1, out int v2, out string errMsg))
            {
                ShowError(errMsg);
                return;
            }

            try
            {
                if (currentGraph!.AddEdge(v1, v2))
                { txtV1.Clear(); txtV2.Clear(); txtV1.Focus(); canvas.Invalidate(); }
                else
                    ShowError("Це ребро вже існує!");
            }
            catch (ArgumentException ex) { ShowError(ex.Message); }
        }

        private void BtnLoad_Click(object? sender, EventArgs e)
        {
            using var dlg = new OpenFileDialog { Title = "Завантажити граф", Filter = "Текст|*.txt" };
            if (dlg.ShowDialog() != DialogResult.OK) return;

            Graph? loaded = Graph.LoadFromFile(dlg.FileName, out string message);
            if (loaded == null) { ShowError(message); return; }

            currentGraph = loaded;
            ResetCanvas();
            string info = $"Граф завантажено!\n{currentGraph.VerticesCount} вершин, {currentGraph.EdgesCount} ребер.";
            if (!string.IsNullOrEmpty(message)) info += $"\n\n⚠ {message}";
            MessageBox.Show(info, "Завантажено", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            if (!InputValidator.ValidateForSave(currentGraph, _lastClique, out string errMsg))
            {
                ShowError(errMsg); return;
            }

            try
            {
                string path = ReportGenerator.SaveReport(currentGraph!, _lastClique!, _lastAlgoName, _lastTime);
                var result = MessageBox.Show($"Звіт збережено:\n{path}\n\nВідкрити файл?", "Збережено", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (result == DialogResult.Yes) Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (Exception ex) { ShowError($"Помилка збереження: {ex.Message}"); }
        }

        private async Task RunAlgorithmAsync(string type)
        {
            if (!InputValidator.ValidateGraphReady(currentGraph, out string errMsg))
            {
                ShowError(errMsg); return;
            }

            if (type == "BK" && currentGraph!.VerticesCount > 35)
            {
                var answer = MessageBox.Show($"Брон-Кербош на {currentGraph.VerticesCount} вершинах може виконуватись дуже довго.\n\nПерейти до жадібного алгоритму?", "Попередження", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (answer == DialogResult.Yes) type = "Greedy";
            }

            SetRunningState(true);
            string algoName = type == "BK" ? "Брон-Кербош" : "Жадібний";
            Graph snapshot = currentGraph!;
            List<int> clique; double time;

            try
            {
                if (type == "BK")
                    (clique, time) = await Task.Run(() => { var c = CliqueAlgorithms.FindBronKerbosch(snapshot, out double t); return (c, t); });
                else
                    (clique, time) = await Task.Run(() => { var c = CliqueAlgorithms.FindGreedy(snapshot, out double t); return (c, t); });
            }
            catch (InsufficientExecutionStackException)
            {
                SetRunningState(false); ShowError("Переповнення стеку!\nГраф занадто великий для точного алгоритму."); return;
            }
            catch (Exception ex)
            {
                SetRunningState(false); ShowError($"Непередбачена помилка: {ex.Message}"); return;
            }

            _lastClique = clique; _lastAlgoName = algoName; _lastTime = time;
            lblResultSize.Text = $"Розмір кліки: {clique.Count}"; lblResultSize.ForeColor = Color.Black;
            lblResultTime.Text = $"Час: {time:F3} мс"; lblResultTime.ForeColor = Color.Black;
            lblStatus.Text = $"Алгоритм: {algoName}";
            canvas.Tag = clique; canvas.Invalidate(); SetRunningState(false);
        }

        private async Task RunBenchmarkAsync()
        {
            SetRunningState(true);
            lblStatus.Text = "⏳ Аналіз продуктивності...";

            string reportPath;
            try { reportPath = await Task.Run(() => CliqueAlgorithms.RunBenchmark()); }
            catch (Exception ex) { SetRunningState(false); ShowError($"Помилка під час аналізу: {ex.Message}"); return; }

            SetRunningState(false); lblStatus.Text = "";
            var result = MessageBox.Show($"Аналіз завершено!\nЗвіт збережено:\n{reportPath}\n\nВідкрити файл?", "Аналіз", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (result == DialogResult.Yes) Process.Start(new ProcessStartInfo(reportPath) { UseShellExecute = true });
        }

        private void Canvas_Paint(object? sender, PaintEventArgs e)
        {
            if (currentGraph == null) return;
            Graphics g = e.Graphics;

            g.SmoothingMode = currentGraph.VerticesCount > 40 ? SmoothingMode.HighSpeed : SmoothingMode.HighQuality;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            int n = currentGraph.VerticesCount;
            var pos = new PointF[n + 1];
            float radius = Math.Min(canvas.Width, canvas.Height) / 2.8f;
            PointF center = new PointF(canvas.Width / 2f, canvas.Height / 2f);

            for (int i = 1; i <= n; i++)
            {
                double angle = 2 * Math.PI * i / n - Math.PI / 2;
                pos[i] = new PointF(center.X + (float)(radius * Math.Cos(angle)), center.Y + (float)(radius * Math.Sin(angle)));
            }

            var clique = canvas.Tag is List<int> list ? new HashSet<int>(list) : null;
            int nodeSize = n <= 15 ? 36 : n <= 30 ? 28 : n <= 50 ? 18 : n <= 75 ? 13 : 9;
            bool showLabels = n <= 50;
            float edgeNormal = n > 50 ? 0.7f : 1.5f;
            float edgeClique = n > 50 ? 2.0f : 4.0f;

            using var penNormal = new Pen(Color.FromArgb(185, 185, 185), edgeNormal);
            using var penClique = new Pen(Color.Black, edgeClique);

            for (int i = 1; i <= n; i++)
                for (int j = i + 1; j <= n; j++)
                    if (currentGraph.IsAdjacent(i, j))
                        g.DrawLine(clique != null && clique.Contains(i) && clique.Contains(j) ? penClique : penNormal, pos[i], pos[j]);

            g.SmoothingMode = SmoothingMode.HighQuality;

            float fontSize = Math.Max(6f, nodeSize / 3.2f);
            using var labelFont = new Font("Segoe UI Variable Text", fontSize, FontStyle.Bold);
            using var sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using var penBorder = new Pen(Color.Black, 1.5f);

            for (int i = 1; i <= n; i++)
            {
                bool inClique = clique != null && clique.Contains(i);
                float half = nodeSize / 2f;
                var rect = new RectangleF(pos[i].X - half, pos[i].Y - half, nodeSize, nodeSize);

                g.FillEllipse(inClique ? Brushes.Black : Brushes.White, rect);
                g.DrawEllipse(penBorder, rect);

                if (showLabels || inClique)
                    g.DrawString(i.ToString(), labelFont, inClique ? Brushes.White : Brushes.Black, rect, sfCenter);
            }

            if (!showLabels && clique != null && clique.Count > 0)
            {
                using var legendFont = new Font("Segoe UI Variable Text", 9);
                g.DrawString($"Кліка: {{ {string.Join(", ", clique)} }}", legendFont, Brushes.Black, 10, 10);
            }
        }
    }
}