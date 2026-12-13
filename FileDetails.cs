using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace EntropyGlance
{
    public partial class FileDetails : Form
    {
        private int chunkLength;
        private FileInfo fileInfo;
        private ChartArea chartArea1 = null;
        private Series series1 = null;

        public static int DefaultChunkLength = 1024;
        private static string ChartAreaName = "FileEntropyChart";
        private static string SeriesName = "DataSeries";

        public FileDetails(FileInfo file)
        {
            InitializeComponent();
            fileInfo = file;

            chart1.ChartAreas.Clear();
            chart1.Series.Clear();

            chartArea1 = new ChartArea(ChartAreaName);
            chartArea1.AxisY.Minimum = 0.0d;
            chartArea1.AxisY.Maximum = 100.0d;

            chartArea1.AxisX.Minimum = 0d;
            chartArea1.AxisX.IsMarginVisible = false;

            chartArea1.CursorX.LineColor = Color.Black;
            chartArea1.CursorY.LineColor = Color.Black;

            series1 = new Series(SeriesName);
            series1.ChartArea = ChartAreaName;
            series1.ChartType = SeriesChartType.StepLine;
            series1.XValueType = ChartValueType.Int32;
            series1.CustomProperties = "EmptyPointValue=Zero";
            series1.IsXValueIndexed = true;
            series1.YValuesPerPoint = 1;

            chart1.ChartAreas.Add(chartArea1);
            chart1.Series.Add(series1);
            chart1.Palette = ChartColorPalette.Excel;
            chart1.AntiAliasing = AntiAliasingStyles.None;

            Title title2 = new Title("Compression Ratio (%)",  Docking.Left);
            title2.DockingOffset = 3;
            title2.Name = "TitleYAxis";
            this.chart1.Titles.Add(title2);
        }

        private void FileDetails_Shown(object sender, EventArgs e)
        {
            List<int> dataPoints = GenerateDataPoints(fileInfo);

            //PlotDataPoints(dataPoints);
        }

        //public void PlotDataPoints(List<int> points)
        //{
        //	int counter = 0;
        //	foreach (int point in points)
        //	{
        //		chart1.Series[0].Points.AddXY(counter++, point);
        //	}
        //}

        public List<int> GenerateDataPoints(FileInfo file)
        {
            //chunkLength = DefaultChunkLength;
            //Int64 chunks = file.Length / chunkLength;

            //if (chunks < 20)
            //{
            //    return new List<int>();
            //}

            //while (chunks > 10000)
            //{
            //    chunkLength *= 2;
            //    chunks = file.Length / chunkLength;
            //}

            //while ((chunks * chunkLength) > file.Length)
            //{
            //    chunkLength--;
            //}

            //List<byte> bytes = File.ReadAllBytes(file.FullName).ToList();

            //int offset = 0;
            //int counter = 0;

            //while (counter < chunks)            {
            ////    bychunkLength--;te[] chunk = bytes.GetRange(offset, chunkLength).ToArray();


            int maxPlotPoints = 2000;

            chart1.Series.SuspendUpdates();
            chart1.Series[0].Points.SuspendUpdates();

            if (file.Length < maxPlotPoints)
            {
                chunkLength = (int)file.Length;
            }
            else
            {
                chunkLength = (int)Math.Round((double)(file.Length / maxPlotPoints));
            }

            List<int> result = new List<int>();
            foreach (byte[] chunk in FileHelper.GetByteChunks(file, chunkLength))
            {

                int point = (int)(DataEntropyUTF8.ExamineChunk(chunk) * 12.5);

                result.Add(point);
                chart1.Series[0].Points.AddY(point);

                //chunk = null;
                //offset += chunkLength;
                //counter++;
            }
            //bytes.Clear();
            //bytes = null;

            chart1.Series.ResumeUpdates();
            chart1.Series[0].Points.ResumeUpdates();

            return result;
        }

        #region Chart Tooltips

        private int moveBuffer = 100;
        private Point? clickPosition = null;
        private List<ToolTip> tooltips = new List<ToolTip>();
        private static string formatString = "#,###,###,###,##0";

        private void chart1_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                foreach (ToolTip tip in tooltips)
                {
                    tip.RemoveAll();
                }

                tooltips.Clear();
            }
            else
            {
                Point pos = e.Location;
                clickPosition = pos;
                HitTestResult[] hits = chart1.HitTest(pos.X, pos.Y, false, ChartElementType.DataPoint);

                if (hits == null || hits.Length < 1) { return; }
                if (hits[0].ChartElementType == ChartElementType.DataPoint)
                {
                    DataPoint dpObj = hits[0].Object as DataPoint;
                    if (dpObj != null)
                    {
                        var yVal = (int)dpObj.YValues.First();

                        int offset =  hits[0].PointIndex;

                        ToolTip tip = new ToolTip();
                        tip.Show(
                            $"Byte Offset: {offset.ToString(formatString)}" + Environment.NewLine + $"Compression Ratio: {yVal}%",
                            this.chart1, e.Location.X, e.Location.Y - 15);
                        tooltips.Add(tip);
                    }
                }
            }
        }

        private void chart1_MouseMove(object sender, MouseEventArgs e)
        {
            if (clickPosition.HasValue)
            {
                if (e.Location.X > (clickPosition.Value.X + moveBuffer)
                    || e.Location.X < (clickPosition.Value.X - moveBuffer)
                    || e.Location.Y > (clickPosition.Value.Y + moveBuffer)
                    || e.Location.Y < (clickPosition.Value.Y - moveBuffer)
                    )
                {
                    foreach (ToolTip tip in tooltips)
                    {
                        tip.RemoveAll();
                    }

                    tooltips.Clear();
                    clickPosition = null;
                }
            }
        }


        #endregion
    }
}
