using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace Memory_Policy_Simulator
{
    public partial class Form1 : Form
    {
        Graphics g;
        PictureBox pbPlaceHolder;
        Bitmap bResultImage;

        public Form1()
        {
            InitializeComponent();
            this.pbPlaceHolder = new PictureBox();
            this.bResultImage = new Bitmap(2048, 2048);
            this.pbPlaceHolder.Size = new Size(2048, 2048);
            g = Graphics.FromImage(this.bResultImage);
            pbPlaceHolder.Image = this.bResultImage;
            this.pImage.Controls.Add(this.pbPlaceHolder);
            this.tbConsole.Multiline = true;
            this.tbConsole.ScrollBars = ScrollBars.Vertical;

            this.comboBox1.Items.Clear();
            this.comboBox1.Items.AddRange(new object[] {
                "FIFO",
                "Second Chance",
                "Counter-Based Second-Chance"
            });
            if (this.comboBox1.Items.Count > 0)
            {
                this.comboBox1.SelectedIndex = 0;
            }
        }

        private void DrawBase(Core core, int windowSize, int dataLength)
        {
            g.Clear(Color.Black);

            for (int i = 0; i < dataLength; i++)
            {
                int psudoCursor = core.pageHistory[i].loc;
                char data = core.pageHistory[i].data;
                Page.STATUS status = core.pageHistory[i].status;
                List<char> snapshot = core.pageHistory[i].frame_snapshot;

                for (int j = 0; j <= windowSize; j++)
                {
                    if (j == 0)
                    {
                        DrawGridText(i, j, data);
                    }
                    else
                    {
                        DrawGrid(i, j);
                    }
                }

                DrawGridHighlight(i, psudoCursor, status);

                if (snapshot != null)
                {
                    int depth = 1;
                    foreach (char t in snapshot)
                    {
                        DrawGridText(i, depth++, t);
                    }
                }
            }
        }


        private void DrawGrid(int x, int y)
        {
            int gridSize = 30;
            int gridSpace = 5;
            int gridBaseX = x * gridSize;
            int gridBaseY = y * gridSize;

            g.DrawRectangle(new Pen(Color.White), new Rectangle(
                gridBaseX + (x * gridSpace),
                gridBaseY,
                gridSize,
                gridSize
                ));
        }

        private void DrawGridHighlight(int x, int y, Page.STATUS status)
        {
            int gridSize = 30;
            int gridSpace = 5;
            int gridBaseX = x * gridSize;
            int gridBaseY = y * gridSize;

            SolidBrush highlighter = new SolidBrush(Color.LimeGreen);

            if (status == Page.STATUS.PAGEFAULT)
            {
                highlighter.Color = Color.Red;
            }
            else
            {
                return;
            }

            g.FillRectangle(highlighter, new Rectangle(
                gridBaseX + (x * gridSpace),
                gridBaseY,
                gridSize,
                gridSize
                ));
        }

        private void DrawGridText(int x, int y, char value)
        {
            int gridSize = 30;
            int gridSpace = 5;
            int gridBaseX = x * gridSize;
            int gridBaseY = y * gridSize;

            g.DrawString(
                value.ToString(), 
                new Font(FontFamily.GenericMonospace, 8), 
                new SolidBrush(Color.White), 
                new PointF(
                    gridBaseX + (x * gridSpace) + gridSize / 3,
                    gridBaseY + gridSize / 4));
        }

        private void btnOperate_Click(object sender, EventArgs e)
        {
            this.tbConsole.Clear();

            if (this.tbQueryString.Text != "" || this.tbWindowSize.Text != "")
            {
                string data = this.tbQueryString.Text;
                int windowSize = int.Parse(this.tbWindowSize.Text);

                Core.Policy policy = ResolvePolicy(comboBox1.SelectedItem?.ToString());

                Page.CREATE_ID = 0;
                var window = new Core(windowSize, policy);
                StringBuilder consoleLog = new StringBuilder();

                foreach (char element in data)
                {
                    window.Operate(element);
                    Page step = window.pageHistory[window.pageHistory.Count - 1];
                    consoleLog.AppendLine(FormatStepLog(step, policy));
                }

                consoleLog.AppendLine();
                consoleLog.AppendLine("--- Performance Summary ---");
                consoleLog.AppendLine(
                    $"Cost Model: Hit={Core.HitCost}, Page Fault={Core.FaultCost}");
                consoleLog.AppendLine($"Total Cost = {window.TotalCost}");
                consoleLog.AppendLine(
                    $"Avg Cost per reference = {window.AverageCostPerReference:F2}");

                this.tbConsole.Text = consoleLog.ToString();

                DrawBase(window, windowSize, data.Length);
                this.pbPlaceHolder.Refresh();

                int total = window.hit + window.fault;
                chart1.Series.Clear();
                Series resultChartContent = chart1.Series.Add("Statics");
                resultChartContent.ChartType = SeriesChartType.Pie;
                resultChartContent.IsVisibleInLegend = true;
                resultChartContent.Points.AddXY("Hit", window.hit);
                resultChartContent.Points.AddXY("Fault", window.fault);
                resultChartContent.Points[0].IsValueShownAsLabel = true;
                resultChartContent.Points[0].LegendText = $"Hit {window.hit}";
                resultChartContent.Points[1].IsValueShownAsLabel = true;
                resultChartContent.Points[1].LegendText = $"Fault {window.fault}";

                float faultRate = total == 0 ? 0 : (float)window.fault / total * 100;
                this.lbPageFaultRatio.Text = Math.Round(faultRate, 2) + "%";
                this.lbTotalCost.Text = window.TotalCost.ToString();
                this.lbAvgCost.Text = window.AverageCostPerReference.ToString("F2");
            }
            else
            {
            }

        }

        private void pbPlaceHolder_Paint(object sender, PaintEventArgs e)
        {
        }

        private void chart1_Click(object sender, EventArgs e)
        {

        }

        private void tbWindowSize_KeyDown(object sender, KeyEventArgs e)
        {

        }

        private void tbWindowSize_KeyPress(object sender, KeyPressEventArgs e)
        {
                if (!(Char.IsDigit(e.KeyChar)) && e.KeyChar != 8)
                {
                    e.Handled = true;
                }
        }

        private static Core.Policy ResolvePolicy(string selectedPolicy)
        {
            switch (selectedPolicy)
            {
                case "Second Chance":
                    return Core.Policy.SecondChance;
                case "Counter-Based Second-Chance":
                    return Core.Policy.CounterBasedSecondChance;
                default:
                    return Core.Policy.FIFO;
            }
        }

        private static string FormatStepLog(Page page, Core.Policy policy)
        {
            StringBuilder line = new StringBuilder();
            line.Append("DATA ").Append(page.data).Append(" is ");
            line.Append(page.status == Page.STATUS.PAGEFAULT ? "Page Fault" : "Hit");

            if (policy == Core.Policy.SecondChance)
            {
                if (page.refBitsSnapshot != null)
                {
                    line.Append(" | ref=").Append(FormatBitList(page.refBitsSnapshot));
                }

                if (page.clockPointer >= 0)
                {
                    line.Append(" | clock=").Append(page.clockPointer);
                }

                if (page.victimIndex >= 0)
                {
                    line.Append(" | victim=").Append(page.victimIndex);
                }
            }
            else if (policy == Core.Policy.CounterBasedSecondChance)
            {
                if (page.hitCountsSnapshot != null)
                {
                    line.Append(" | hit_count=").Append(FormatIntList(page.hitCountsSnapshot));
                }

                if (page.status == Page.STATUS.HIT)
                {
                    line.Append(" | accessed hit_count=").Append(page.hit_count);
                }

                if (page.status == Page.STATUS.PAGEFAULT && page.victimIndex >= 0)
                {
                    line.Append(page.deferred ? " | deferred=yes(" + page.deferCount + ")" : " | deferred=no");
                    line.Append(" | victim=").Append(page.victimIndex);
                }
            }

            return line.ToString();
        }

        private static string FormatBitList(List<bool> bits)
        {
            return "[" + string.Join(",", bits.ConvertAll(bit => bit ? "1" : "0")) + "]";
        }

        private static string FormatIntList(List<int> values)
        {
            return "[" + string.Join(",", values) + "]";
        }

        private void btnRand_Click(object sender, EventArgs e)
        {
            this.tbQueryString.Text = GenerateUniformRandomString(new Random());
        }

        private void btnRandLocality_Click(object sender, EventArgs e)
        {
            this.tbQueryString.Text = GenerateLocalityAwareRandomString(new Random());
        }

        private static string GenerateUniformRandomString(Random rd)
        {
            int count = rd.Next(5, 50);
            StringBuilder sb = new StringBuilder(count);

            for (int i = 0; i < count; i++)
            {
                sb.Append((char)rd.Next(65, 90));
            }

            return sb.ToString();
        }

        private static string GenerateLocalityAwareRandomString(Random rd)
        {
            const int recentWindow = 6;
            const double localityProbability = 0.7;

            int count = rd.Next(5, 50);
            StringBuilder sb = new StringBuilder(count);
            List<char> recent = new List<char>(recentWindow);

            for (int i = 0; i < count; i++)
            {
                char page;
                if (recent.Count > 0 && rd.NextDouble() < localityProbability)
                {
                    page = recent[rd.Next(recent.Count)];
                }
                else
                {
                    page = (char)rd.Next(65, 90);
                }

                sb.Append(page);
                recent.Add(page);
                if (recent.Count > recentWindow)
                {
                    recent.RemoveAt(0);
                }
            }

            return sb.ToString();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            bResultImage.Save("./result.jpg");
        }
    }
}
