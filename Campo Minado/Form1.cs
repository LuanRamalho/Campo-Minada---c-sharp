using System;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.IO;

namespace CampoMinado
{
    public partial class MainForm : Form
    {
        private int rows, cols, mines;
        private Button[,] btnGrid = null!;
        private bool[,] hasMine = null!;
        private bool[,] revealed = null!;
        private bool[,] flagged = null!;
        private int cellsToWin;
        private int flagsPlaced;
        private string currentLevel = "Fácil";

        private Panel pnlBoard = null!;
        private Label lblStatus = null!;
        private Label lblTimer = null!;
        private System.Windows.Forms.Timer gameTimer = null!;
        private Stopwatch stopWatch = null!;

        public MainForm()
        {
            this.Text = "Campo Minado Pro";
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;

            // 1. Configurar o Menu primeiro (ele ocupa o topo automaticamente)
            SetupMenu();

            // 2. Painel de Status (abaixo do menu)
            Panel pnlTopInfo = new Panel { Dock = DockStyle.Top, Height = 40, BackColor = Color.FromArgb(240, 240, 240) };
            this.Controls.Add(pnlTopInfo);

            lblTimer = new Label { Location = new Point(10, 10), AutoSize = true, Font = new Font("Consolas", 12, FontStyle.Bold), Text = "00:00:00", ForeColor = Color.DarkBlue };
            lblStatus = new Label { Location = new Point(120, 10), AutoSize = true, Font = new Font("Arial", 11, FontStyle.Bold), Text = "Minas: 0/0", ForeColor = Color.DarkRed };
            
            pnlTopInfo.Controls.Add(lblTimer);
            pnlTopInfo.Controls.Add(lblStatus);

            // 3. Painel do Tabuleiro
            pnlBoard = new Panel { Location = new Point(10, 80) }; // Espaço para Menu + Info
            this.Controls.Add(pnlBoard);

            gameTimer = new System.Windows.Forms.Timer() { Interval = 1000 };
            gameTimer.Tick += (s, e) => { lblTimer.Text = stopWatch.Elapsed.ToString(@"hh\:mm\:ss"); };
            stopWatch = new Stopwatch();

            StartGame(9, 9, 10, "Fácil");
        }

        private void SetupMenu()
        {
            MenuStrip ms = new MenuStrip();
            ToolStripMenuItem menuNovo = new ToolStripMenuItem("Novo Jogo");
            ToolStripMenuItem menuHighscore = new ToolStripMenuItem("Highscore", null, ShowHighscores);

            menuNovo.DropDownItems.Add("Fácil (9x9)", null, (s, e) => StartGame(9, 9, 10, "Fácil"));
            menuNovo.DropDownItems.Add("Médio (16x16)", null, (s, e) => StartGame(16, 16, 30, "Médio"));
            menuNovo.DropDownItems.Add("Difícil (30x16)", null, (s, e) => StartGame(16, 30, 90, "Difícil"));
            menuNovo.DropDownItems.Add("Personalizado", null, ShowCustomDialog!);

            ms.Items.Add(menuNovo);
            ms.Items.Add(menuHighscore);
            this.MainMenuStrip = ms;
            this.Controls.Add(ms);
        }

        private void StartGame(int r, int c, int m, string level)
        {
            rows = r; cols = c; mines = m; currentLevel = level;
            cellsToWin = (rows * cols) - mines;
            flagsPlaced = 0;

            stopWatch.Reset();
            lblTimer.Text = "00:00:00";
            gameTimer.Stop();

            lblStatus.Text = $"Minas: 0/{mines}";
            pnlBoard.Controls.Clear();
            
            btnGrid = new Button[rows, cols];
            hasMine = new bool[rows, cols];
            revealed = new bool[rows, cols];
            flagged = new bool[rows, cols];

            int btnSize = 25;
            pnlBoard.Size = new Size(cols * btnSize, rows * btnSize);
            
            // Ajusta o tamanho da janela garantindo que tudo apareça
            this.ClientSize = new Size(Math.Max(pnlBoard.Width + 20, 300), pnlBoard.Height + 90);

            Random rand = new Random();
            int placedMines = 0;
            while (placedMines < mines)
            {
                int rr = rand.Next(rows); int rc = rand.Next(cols);
                if (!hasMine[rr, rc]) { hasMine[rr, rc] = true; placedMines++; }
            }

            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                {
                    Button b = new Button { 
                        Size = new Size(btnSize, btnSize), 
                        Location = new Point(j * btnSize, i * btnSize), 
                        Tag = new Point(i, j), 
                        Font = new Font("Arial", 8, FontStyle.Bold), 
                        FlatStyle = FlatStyle.Standard,
                        BackColor = Color.LightGray
                    };
                    b.MouseUp += OnCellClick!;
                    btnGrid[i, j] = b;
                    pnlBoard.Controls.Add(b);
                }
        }

        private void OnCellClick(object sender, MouseEventArgs e)
        {
            if (!stopWatch.IsRunning && e.Button == MouseButtons.Left) { stopWatch.Start(); gameTimer.Start(); }
            
            Button b = (Button)sender;
            Point p = (Point)b.Tag!;
            if (e.Button == MouseButtons.Right) ToggleFlag(p.X, p.Y);
            else if (e.Button == MouseButtons.Left && !flagged[p.X, p.Y]) RevealCell(p.X, p.Y);
        }

        private void ToggleFlag(int r, int c)
        {
            if (revealed[r, c]) return;
            flagged[r, c] = !flagged[r, c];
            flagsPlaced += flagged[r, c] ? 1 : -1;
            btnGrid[r, c].Text = flagged[r, c] ? "🚩" : "";
            btnGrid[r, c].ForeColor = Color.Red;
            lblStatus.Text = $"Minas: {flagsPlaced}/{mines}";
        }

        private void RevealCell(int r, int c)
        {
            if (r < 0 || r >= rows || c < 0 || c >= cols || revealed[r, c] || flagged[r, c]) return;
            revealed[r, c] = true;
            btnGrid[r, c].BackColor = Color.White;
            btnGrid[r, c].Enabled = false;

            if (hasMine[r, c]) { EndGame(false); return; }

            int count = CountAdjacentMines(r, c);
            if (count > 0) { btnGrid[r, c].Text = count.ToString(); SetColor(btnGrid[r, c], count); }
            else { for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) RevealCell(r + i, c + j); }

            if (--cellsToWin == 0) EndGame(true);
        }

        private void EndGame(bool win)
        {
            stopWatch.Stop(); gameTimer.Stop();
            if (win)
            {
                CheckHighscore();
                MessageBox.Show($"Você venceu em {lblTimer.Text}!", "Vitória!");
            }
            else
            {
                foreach (var b in btnGrid) { 
                    Point p = (Point)b.Tag!; 
                    if (hasMine[p.X, p.Y]) {
                        b.Text = "💣"; b.BackColor = Color.Red; 
                    }
                }
                MessageBox.Show("💣 BOOM! Fim de jogo.", "Derrota");
            }
            StartGame(rows, cols, mines, currentLevel);
        }

        private void CheckHighscore()
        {
            if (currentLevel == "Personalizado") return;
            string key = "HS_" + currentLevel;
            long currentTicks = stopWatch.ElapsedTicks;
            string raw = GetScore(key);
            long savedTicks = (raw == "0") ? 0 : long.Parse(raw);

            if (savedTicks == 0 || currentTicks < savedTicks)
            {
                SaveScore(key, currentTicks.ToString());
                MessageBox.Show("Novo Recorde neste nível!", "Parabéns!");
            }
        }

        // Salva o tempo formatado no arquivo
        private void SaveScore(string key, string val) 
        {
            long ticks = long.Parse(val);
            string timeFormatted = TimeSpan.FromTicks(ticks).ToString(@"hh\:mm\:ss");
            File.WriteAllText(key + ".txt", timeFormatted);
        }

        // Lê o tempo formatado e converte de volta para comparação
        private string GetScore(string key) 
        {
            if (!File.Exists(key + ".txt")) return "0";
            string savedTime = File.ReadAllText(key + ".txt");
            
            // Tenta converter o tempo formatado (00:00:00) de volta para Ticks
            if (TimeSpan.TryParse(savedTime, out TimeSpan ts)) {
                return ts.Ticks.ToString();
            }
            return "0";
        }

        private void ShowHighscores(object? sender, EventArgs e)
        {
            string msg = "🏆 MELHORES TEMPOS 🏆\n\n";
            string[] levels = { "Fácil", "Médio", "Difícil" };
            foreach (var l in levels)
            {
                string raw = GetScore("HS_" + l);
                long ticks = long.Parse(raw);
                string time = ticks == 0 ? "---" : TimeSpan.FromTicks(ticks).ToString(@"hh\:mm\:ss");
                msg += $"{l.PadRight(10)}: {time}\n";
            }
            MessageBox.Show(msg, "Highscores");
        }

        private int CountAdjacentMines(int r, int c)
        {
            int count = 0;
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
            {
                int nr = r + i, nc = c + j;
                if (nr >= 0 && nr < rows && nc >= 0 && nc < cols && hasMine[nr, nc]) count++;
            }
            return count;
        }

        private void SetColor(Button b, int count)
        {
            Color[] colors = { Color.Blue, Color.Green, Color.Red, Color.DarkBlue, Color.DarkRed, Color.Teal, Color.Black, Color.Gray };
            b.ForeColor = colors[count - 1];
        }

        private void ShowCustomDialog(object sender, EventArgs e)
        {
            Form p = new Form() { Width = 250, Height = 250, Text = "Personalizado", StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog };
            NumericUpDown rN = new NumericUpDown() { Left = 120, Top = 20, Value = 10, Minimum = 5, Maximum = 50 };
            NumericUpDown cN = new NumericUpDown() { Left = 120, Top = 50, Value = 10, Minimum = 5, Maximum = 50 };
            NumericUpDown mN = new NumericUpDown() { Left = 120, Top = 80, Value = 15, Minimum = 1, Maximum = 999 };
            Button btn = new Button() { Text = "Ok", Left = 70, Top = 130, DialogResult = DialogResult.OK };
            p.Controls.AddRange(new Control[] { new Label { Text = "Linhas:", Left = 20, Top = 22 }, rN, new Label { Text = "Colunas:", Left = 20, Top = 52 }, cN, new Label { Text = "Minas:", Left = 20, Top = 82 }, mN, btn });
            if (p.ShowDialog() == DialogResult.OK) StartGame((int)rN.Value, (int)cN.Value, (int)mN.Value, "Personalizado");
        }
    }

    static class Program
    {
        [STAThread] static void Main() { 
            Application.EnableVisualStyles(); 
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm()); 
        }
    }
}