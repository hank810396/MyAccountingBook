using MyAccountingBook.Properties;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace MyAccountingBook
{
    public partial class FrmAnalysis : Form
    {
        private int _userId;
        public FrmAnalysis(int userID)
        {
            InitializeComponent();
            this._userId = userID;

            cmbFilterType.Items.AddRange(new string[] { "全部", "收入", "支出" });
            cmbFilterType.SelectedIndex = 0;
        }

        private void btnAnalyze_Click(object sender, EventArgs e)
        {
            DrawChart();
        }

        private void DrawChart()
        {
            DateTime startdate = this.dtpStartDate.Value.Date;
            DateTime enddate = this.dtpEndDate.Value.Date;

            string filterType = this.cmbFilterType.SelectedItem.ToString();

            try
            {
                string connstring = Settings.Default.MyAccountingBook;
                using (SqlConnection conn = new SqlConnection(connstring))
                {
                    conn.Open();
                    string sql = @"SELECT C.CategoryName, C.CategoryType, SUM(ABS(R.Amount)) as Total 
                           FROM Records R 
                           JOIN Categories C 
                           ON R.CategoryID = C.CategoryID 
                           WHERE R.UserID = @uid AND R.RecordDate BETWEEN @start AND @end ";

                    if (filterType == "收入")
                    {
                        sql += "AND R.Amount > 0";
                    }
                    else if (filterType == "支出")
                    {
                        sql += "AND R.Amount < 0";
                    }

                    sql += " GROUP BY C.CategoryName, C.CategoryType";

                    SqlCommand command = new SqlCommand(sql, conn);
                    command.Parameters.AddWithValue("@uid", this._userId);
                    command.Parameters.AddWithValue("@start", startdate);
                    command.Parameters.AddWithValue("@end", enddate);

                    SqlDataAdapter adapter = new SqlDataAdapter(command);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);

                    chartpie.Series.Clear();
                    chartLine.Series.Clear();
                    chartpie.Titles.Clear();
                    chartLine.Titles.Clear();

                    chartpie.Titles.Add($"{filterType} 比例分析");
                    chartLine.Titles.Add($"{filterType} 金額統計");

                    Series sPie = new Series("比例")
                    {
                        ChartType = SeriesChartType.Pie,
                        IsValueShownAsLabel = false,
                    };

                    sPie.LegendText = "#VALX: $#VAL (#PERCENT{P1})";

                    Series sColumn = new Series("金額") { ChartType = SeriesChartType.Column };
                    sColumn.IsValueShownAsLabel = true;
                    sColumn.Label = "#VAL";

                    foreach (DataRow row in dt.Rows)
                    {
                        string categoryName = row["CategoryName"].ToString();
                        decimal total = Convert.ToDecimal(row["Total"]);
                        int categoryType = Convert.ToInt32(row["CategoryType"]);

                        int pIdx = sPie.Points.AddXY(categoryName, total);
                        int cIdx = sColumn.Points.AddXY(categoryName, total);

                        if (filterType == "全部")
                        {
                            Color pointColor = (categoryType == 1) ? Color.MediumSeaGreen : Color.IndianRed;
                            sPie.Points[pIdx].Color = pointColor;
                            sColumn.Points[cIdx].Color = pointColor;
                        }
                    }

                    if (filterType == "支出")
                    {
                        chartpie.Palette = ChartColorPalette.Fire;
                        sColumn.Color = Color.IndianRed;
                        sColumn.Name = "支出金額";
                    }
                    else if (filterType == "收入")
                    {
                        chartpie.Palette = ChartColorPalette.SeaGreen;
                        sColumn.Color = Color.MediumSeaGreen;
                        sColumn.Name = "收入金額";
                    }
                    else 
                    {
                        chartpie.Palette = ChartColorPalette.None;
                        sColumn.IsVisibleInLegend = false;

                        Series sLegendExpense = new Series("支出項目")
                        {
                            Color = Color.IndianRed,
                            ChartType = SeriesChartType.Column,
                            IsVisibleInLegend = true
                        };

                        Series sLegendIncome = new Series("收入項目")
                        {
                            Color = Color.MediumSeaGreen,
                            ChartType = SeriesChartType.Column,
                            IsVisibleInLegend = true
                        };

                        chartLine.Series.Add(sLegendExpense);
                        chartLine.Series.Add(sLegendIncome);
                    }

                    chartLine.ChartAreas[0].AxisX.Interval = 1;
                    chartLine.ChartAreas[0].AxisX.LabelStyle.Angle = -45;

                    chartpie.Series.Add(sPie);
                    chartLine.Series.Add(sColumn);

                }

            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }
    }
}
