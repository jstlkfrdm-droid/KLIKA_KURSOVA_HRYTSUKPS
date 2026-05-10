using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace CliqueFinder
{
    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    public static class InputValidator
    {
        public static bool TryParseGraphSize(string input, out int size, out string errorMessage)
        {
            size = 0;
            errorMessage = "";

            if (string.IsNullOrWhiteSpace(input))
            {
                errorMessage = "Помилка! Поле не може бути порожнім.";
                return false;
            }
            if (!int.TryParse(input, out size))
            {
                errorMessage = "Помилка! Введіть коректне число (тільки цифри).";
                return false;
            }
            if (size < 2 || size > 100)
            {
                errorMessage = "Помилка! Число має бути від 2 до 100 включно.";
                return false;
            }
            return true;
        }

        public static bool TryParseEdge(string input1, string input2, Graph? currentGraph, out int v1, out int v2, out string errorMessage)
        {
            v1 = 0; v2 = 0;
            errorMessage = "";

            if (currentGraph == null)
            {
                errorMessage = "Помилка! Спочатку створіть граф.";
                return false;
            }

            bool f1 = !string.IsNullOrWhiteSpace(input1);
            bool f2 = !string.IsNullOrWhiteSpace(input2);

            if ((f1 && !int.TryParse(input1, out _)) || (f2 && !int.TryParse(input2, out _)))
            {
                errorMessage = "Помилка! Введіть коректне число (тільки цифри).";
                return false;
            }
            if (!f1 || !f2)
            {
                errorMessage = "Помилка! Заповніть обидві вершини.";
                return false;
            }

            v1 = int.Parse(input1);
            v2 = int.Parse(input2);

            if (v1 < 1 || v1 > currentGraph.VerticesCount || v2 < 1 || v2 > currentGraph.VerticesCount)
            {
                errorMessage = $"Помилка! Вершини мають бути від 1 до {currentGraph.VerticesCount}.";
                return false;
            }

            return true;
        }

        public static bool ValidateGraphReady(Graph? graph, out string errorMessage)
        {
            errorMessage = "";
            if (graph == null || !graph.HasEdges())
            {
                errorMessage = "Помилка! Граф порожній або не створений.";
                return false;
            }
            return true;
        }

        public static bool ValidateForSave(Graph? graph, List<int>? clique, out string errorMessage)
        {
            errorMessage = "";
            if (clique == null || graph == null)
            {
                errorMessage = "Помилка! Спочатку виконайте пошук кліки.";
                return false;
            }
            return true;
        }
    }
    public class Graph
    {
        public int VerticesCount { get; private set; }
        public int EdgesCount { get; private set; }
        private bool[,] adjacencyMatrix;

        public Graph(int verticesCount)
        {
            VerticesCount = verticesCount;
            EdgesCount = 0;
            adjacencyMatrix = new bool[verticesCount + 1, verticesCount + 1];
        }

        public bool AddEdge(int v1, int v2)
        {
            if (v1 < 1 || v1 > VerticesCount || v2 < 1 || v2 > VerticesCount)
                throw new ArgumentException($"Вершини мають бути в діапазоні від 1 до {VerticesCount}.");
            if (v1 == v2)
                throw new ArgumentException("У простому графі не може бути петель.");
            if (adjacencyMatrix[v1, v2])
                return false;
            adjacencyMatrix[v1, v2] = true;
            adjacencyMatrix[v2, v1] = true;
            EdgesCount++;
            return true;
        }

        public bool HasEdges() => EdgesCount > 0;

        public bool IsAdjacent(int v1, int v2)
        {
            if (v1 < 1 || v1 > VerticesCount || v2 < 1 || v2 > VerticesCount)
                return false;
            return adjacencyMatrix[v1, v2];
        }

        public List<int> GetNeighbors(int v)
        {
            var neighbors = new List<int>();
            for (int i = 1; i <= VerticesCount; i++)
                if (adjacencyMatrix[v, i])
                    neighbors.Add(i);
            return neighbors;
        }

        public List<int> GetAllVertices()
        {
            var vertices = new List<int>();
            for (int i = 1; i <= VerticesCount; i++)
                vertices.Add(i);
            return vertices;
        }

        public static Graph GenerateRandom(int verticesCount, double edgeProbability, Random rng)
        {
            Graph g = new Graph(verticesCount);
            for (int i = 1; i <= verticesCount; i++)
                for (int j = i + 1; j <= verticesCount; j++)
                    if (rng.NextDouble() < edgeProbability)
                        g.AddEdge(i, j);
            return g;
        }

        public static Graph? LoadFromFile(string path, out string warningMessage)
        {
            warningMessage = "";
            try
            {
                string[] lines = File.ReadAllLines(path, System.Text.Encoding.UTF8);

                if (lines.Length == 0)
                {
                    warningMessage = "Помилка читання файлу: файл порожній.";
                    return null;
                }

                if (!int.TryParse(lines[0].Trim(), out int n) || n < 2 || n > 100)
                {
                    warningMessage = "Помилка читання файлу: перший рядок має містити кількість вершин (2-100).";
                    return null;
                }

                Graph g = new Graph(n);
                int duplicateCount = 0;

                for (int i = 1; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    string[] parts = line.Split(new char[] { ' ', '\t', ',' }, StringSplitOptions.RemoveEmptyEntries);

                    if (parts.Length != 2)
                    {
                        warningMessage = $"Помилка читання файлу: некоректний формат у рядку {i + 1}: \"{line}\".";
                        return null;
                    }

                    if (!int.TryParse(parts[0], out int v1) || !int.TryParse(parts[1], out int v2))
                    {
                        warningMessage = $"Помилка читання файлу: нечислові значення у рядку {i + 1}.";
                        return null;
                    }

                    try
                    {
                        if (!g.AddEdge(v1, v2))
                            duplicateCount++;
                    }
                    catch (ArgumentException ex)
                    {
                        warningMessage = $"Помилка читання файлу: рядок {i + 1} — {ex.Message}";
                        return null;
                    }
                }

                if (duplicateCount > 0)
                    warningMessage = $"Увага: {duplicateCount} дублікат(ів) ребер було проігноровано.";

                return g;
            }
            catch (Exception ex)
            {
                warningMessage = $"Помилка читання файлу: {ex.Message}";
                return null;
            }
        }
    }

    public static class CliqueAlgorithms
    {
        public static List<int> FindBronKerbosch(Graph graph, out double timeMs)
        {
            Stopwatch sw = Stopwatch.StartNew();
            var maxClique = new List<int>();
            var R = new List<int>();
            var P = graph.GetAllVertices();
            var X = new List<int>();
            BronKerboschRecursive(graph, R, P, X, ref maxClique);
            sw.Stop();
            timeMs = sw.Elapsed.TotalMilliseconds;
            return maxClique;
        }

        private static void BronKerboschRecursive(Graph graph, List<int> R, List<int> P, List<int> X, ref List<int> maxClique)
        {
            System.Runtime.CompilerServices.RuntimeHelpers.EnsureSufficientExecutionStack();

            if (P.Count == 0 && X.Count == 0)
            {
                if (R.Count > maxClique.Count)
                    maxClique = new List<int>(R);
                return;
            }

            if (R.Count + P.Count <= maxClique.Count)
                return;

            var P_copy = new List<int>(P);
            foreach (int v in P_copy)
            {
                var newR = new List<int>(R) { v };
                var neighbors = graph.GetNeighbors(v);
                var newP = P.Intersect(neighbors).ToList();
                var newX = X.Intersect(neighbors).ToList();
                BronKerboschRecursive(graph, newR, newP, newX, ref maxClique);
                P.Remove(v);
                X.Add(v);
            }
        }

        public static List<int> FindGreedy(Graph graph, out double timeMs)
        {
            Stopwatch sw = Stopwatch.StartNew();
            var clique = new List<int>();
            var candidates = graph.GetAllVertices();

            while (candidates.Count > 0)
            {
                var candidateSet = new HashSet<int>(candidates);
                candidates = candidates
                    .OrderByDescending(v => graph.GetNeighbors(v).Count(n => candidateSet.Contains(n)))
                    .ToList();

                int currentVertex = candidates[0];
                clique.Add(currentVertex);
                var neighbors = graph.GetNeighbors(currentVertex);
                candidates = candidates.Intersect(neighbors).ToList();
            }

            sw.Stop();
            timeMs = sw.Elapsed.TotalMilliseconds;
            return clique;
        }

        public static string RunBenchmark()
        {
            int[] sizes = { 5, 10, 20, 30, 50 };
            double edgeProbability = 0.5;
            Random rng = new Random(42);

            string report = "====== АНАЛІЗ ЧАСОВИХ ХАРАКТЕРИСТИК ======\n";
            report += $"Дата: {DateTime.Now}\n";
            report += $"Ймовірність ребра: {edgeProbability * 100}%\n\n";
            report += $"{"Вершин",-10} {"Ребер",-10} {"Брон-Кербош (мс)",-22} {"Жадібний (мс)",-18} {"Кліка БК",-12} {"Кліка Жадібний",-15}\n";
            report += new string('-', 87) + "\n";

            foreach (int size in sizes)
            {
                Graph g = Graph.GenerateRandom(size, edgeProbability, rng);
                double timeBK = 0;
                int cliqueBK = 0;

                try
                {
                    var resultBK = FindBronKerbosch(g, out timeBK);
                    cliqueBK = resultBK.Count;
                }
                catch (InsufficientExecutionStackException)
                {
                    timeBK = -1;
                }

                var resultGreedy = FindGreedy(g, out double timeGreedy);
                string bkTime = timeBK < 0 ? "СТЕК!" : $"{timeBK:F4}";
                report += $"{size,-10} {g.EdgesCount,-10} {bkTime,-22} {timeGreedy,-18:F4} {cliqueBK,-12} {resultGreedy.Count,-15}\n";
            }

            report += new string('-', 87) + "\n\n";
            report += "Примітка: При збільшенні розміру графа точний алгоритм суттєво\n";
            report += "уповільнюється, тоді як жадібний залишається швидким (але не гарантує максимум).\n";

            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string filename = $"BenchmarkReport_{timestamp}.txt";
            File.WriteAllText(filename, report, System.Text.Encoding.UTF8);
            return Path.GetFullPath(filename);
        }
    }

    public static class ReportGenerator
    {
        public static string SaveReport(Graph graph, List<int> clique, string algoName, double timeMs)
        {
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string filename = $"CliqueReport_{timestamp}.txt";

            using (var writer = new StreamWriter(filename, false, System.Text.Encoding.UTF8))
            {
                writer.WriteLine("ЗВІТ  ПОШУК КЛІКИ");
                writer.WriteLine($"Дата: {DateTime.Now}");
                writer.WriteLine($"Алгоритм: {algoName}");
                writer.WriteLine($"Параметри графа: {graph.VerticesCount} вершин, {graph.EdgesCount} ребер.");
                writer.WriteLine($"Час виконання: {timeMs:F4} мілісекунд.");
                writer.WriteLine($"Розмір знайденої кліки: {clique.Count}");
                writer.WriteLine($"Вершини кліки: {string.Join(", ", clique)}");
            }
            return Path.GetFullPath(filename);
        }

        public static string GenerateImageVisualization(Graph graph, List<int> clique)
        {
            int width = 800, height = 800;
            var cliqueSet = new HashSet<int>(clique);

            using var bmp = new Bitmap(width, height);
            using var g = Graphics.FromImage(bmp);

            g.Clear(Color.White);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            int radius = 300;
            PointF center = new PointF(width / 2f, height / 2f);
            var pos = new PointF[graph.VerticesCount + 1];

            for (int i = 1; i <= graph.VerticesCount; i++)
            {
                double angle = 2 * Math.PI * i / graph.VerticesCount;
                pos[i] = new PointF(
                    center.X + (float)(radius * Math.Cos(angle)),
                    center.Y + (float)(radius * Math.Sin(angle)));
            }

            using var normalEdge = new Pen(Color.LightGray, 1);
            using var cliqueEdge = new Pen(Color.Red, 3);

            for (int i = 1; i <= graph.VerticesCount; i++)
                for (int j = i + 1; j <= graph.VerticesCount; j++)
                    if (graph.IsAdjacent(i, j))
                        g.DrawLine(
                            cliqueSet.Contains(i) && cliqueSet.Contains(j) ? cliqueEdge : normalEdge,
                            pos[i], pos[j]);

            using var font = new Font("Arial", 12, FontStyle.Bold);
            var sf = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };

            for (int i = 1; i <= graph.VerticesCount; i++)
            {
                bool inClique = cliqueSet.Contains(i);
                int nodeSize = inClique ? 50 : 30;
                var rect = new RectangleF(
                    pos[i].X - nodeSize / 2f, pos[i].Y - nodeSize / 2f, nodeSize, nodeSize);

                using var brush = new SolidBrush(inClique ? Color.Red : Color.LightBlue);
                g.FillEllipse(brush, rect);
                g.DrawEllipse(Pens.Black, rect);
                g.DrawString(i.ToString(), font, Brushes.Black, pos[i], sf);
            }

            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string filename = $"GraphVisualization_{timestamp}.png";
            bmp.Save(filename, ImageFormat.Png);

            return Path.GetFullPath(filename);
        }
    }
}