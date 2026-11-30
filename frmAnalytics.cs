using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using MySql.Data.MySqlClient;
using BillingSystem.Database;
using ClosedXML.Excel;
using PdfSharp.Pdf;
using PdfSharp.Drawing;
using System.IO;

namespace BillingSystem
{
    public partial class frmAnalytics : Form
    {
        public frmAnalytics()
        {
            InitializeComponent();

            dgvTop5.AutoGenerateColumns = false;

            dgvTop5.Columns["FullName"].DataPropertyName = "FullName";

            dgvTop5.Columns["TotalConsumption"].DataPropertyName =
                "TotalConsumption";

            dgvTop5.Columns["TotalBilled"].DataPropertyName = "TotalBilled";
        }
        private void LoadKpiSummary()
        {
            try
            {
                using (var conn = DatabaseConnection.GetConnection())
                {
                    conn.Open();

                    // 1) Total number of customers
                    string sqlCustomers = "SELECT COUNT(*) FROM Customers;";
                    using (var cmd = new MySqlCommand(sqlCustomers, conn))
                    {
                        int totalCustomers = Convert.ToInt32(cmd.ExecuteScalar());
                        lblTotalCustomers.Text = $"Total Customers: {totalCustomers}";
                    }

                    // 2) Total revenue — sum of all PAID bills
                    string sqlRevenue = @"SELECT IFNULL(SUM(TotalAmount), 0)
                                 FROM Billing
                                 WHERE Status = 'Paid';";
                    using (var cmd = new MySqlCommand(sqlRevenue, conn))
                    {
                        decimal totalRevenue = Convert.ToDecimal(cmd.ExecuteScalar());
                        lblTotalRevenue.Text = $"Total Revenue: ₱{totalRevenue:N2}";
                    }

                    // 3) Total unpaid — sum of all UNPAID bills
                    string sqlUnpaid = @"SELECT IFNULL(SUM(TotalAmount), 0)
                                 FROM Billing
                                 WHERE Status = 'Unpaid';";
                    using (var cmd = new MySqlCommand(sqlUnpaid, conn))
                    {
                        decimal totalUnpaid = Convert.ToDecimal(cmd.ExecuteScalar());
                        lblTotalUnpaid.Text = $"Total Unpaid: ₱{totalUnpaid:N2}";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading KPI summary:\n{ex.Message}",
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void LoadMonthlyRevenueChart()
        {
            try
            {
                var months = new List<string>();
                var amounts = new List<double>();

                using (var conn = DatabaseConnection.GetConnection())
                {
                    conn.Open();

                    // Group PAID bills by month and sum the total amount
                    string sql = @"SELECT BillingMonth,
                                  SUM(TotalAmount) AS MonthlyTotal
                           FROM Billing
                           WHERE Status = 'Paid'
                           GROUP BY BillingMonth
                           ORDER BY MIN(BillingDate);";

                    using (var cmd = new MySqlCommand(sql, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            months.Add(reader.GetString("BillingMonth"));
                            amounts.Add((double)reader.GetDecimal("MonthlyTotal"));
                        }
                    }
                }

                // Clear any existing plot before drawing a new one
                plotMonthlyRevenue.Plot.Clear();

                // Add a bar chart using the amounts as bar heights
                double[] values = amounts.ToArray();
                var barPlot = plotMonthlyRevenue.Plot.Add.Bars(values);

                // Use the month names as X-axis tick labels
                double[] positions = new double[months.Count];

                for (int i = 0; i < months.Count; i++)
                {
                    positions[i] = i;
                }

                plotMonthlyRevenue.Plot.Axes.Bottom.SetTicks(
                    positions, months.ToArray());

                plotMonthlyRevenue.Plot.Title("Monthly Revenue (Paid Bills)");
                plotMonthlyRevenue.Plot.YLabel("Revenue (₱)");
                plotMonthlyRevenue.Plot.XLabel("Month");

                plotMonthlyRevenue.Refresh();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading monthly revenue chart:\n{ex.Message}",
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void LoadPaidUnpaidChart()
        {
            try
            {
                int paidCount = 0;
                int unpaidCount = 0;

                using (var conn = DatabaseConnection.GetConnection())
                {
                    conn.Open();

                    // Group all bills by status and count each group
                    string sql = @"SELECT Status, COUNT(*) AS StatusCount
                           FROM Billing
                           GROUP BY Status;";

                    using (var cmd = new MySqlCommand(sql, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string status = reader.GetString("Status");
                            int count = reader.GetInt32("StatusCount");

                            if (status == "Paid")
                                paidCount = count;

                            if (status == "Unpaid")
                                unpaidCount = count;
                        }
                    }
                }

                // Clear any existing plot before drawing a new one
                plotPaidUnpaid.Plot.Clear();

                // Build the pie slices: Paid and Unpaid
                double[] values = { paidCount, unpaidCount };
                string[] labels = { "Paid", "Unpaid" };
                double total = paidCount + unpaidCount;

                var pie = plotPaidUnpaid.Plot.Add.Pie(values);

                for (int i = 0; i < pie.Slices.Count; i++)
                {
                    pie.Slices[i].Label =
                        $"{labels[i]} ({values[i] / total:P0})";
                }

                pie.SliceLabelDistance = 0.5;

                plotPaidUnpaid.Plot.Title("Paid vs Unpaid Bills");

                plotPaidUnpaid.Refresh();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading Paid/Unpaid chart:\n{ex.Message}",
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void LoadTop5Customers()
        {
            try
            {
                using (var conn = DatabaseConnection.GetConnection())
                {
                    conn.Open();

                    string sql = @"SELECT 
                               c.FullName,
                               SUM(b.Consumption) AS TotalConsumption,
                               SUM(b.TotalAmount) AS TotalBilled
                           FROM Customers c
                           INNER JOIN Billing b
                               ON c.CustomerID = b.CustomerID
                           GROUP BY c.CustomerID, c.FullName
                           ORDER BY TotalConsumption DESC
                           LIMIT 5;";

                    using (var cmd = new MySqlCommand(sql, conn))
                    using (var adapter = new MySqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);

                        dgvTop5.DataSource = dt;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading Top 5 Customers:\n{ex.Message}",
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void ExportToExcel()
        {
            try
            {
                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("Analytics Report");

                    // KPI Summary
                    worksheet.Cell("A1").Value = "Billing System Analytics Report";
                    worksheet.Cell("A3").Value = lblTotalCustomers.Text;
                    worksheet.Cell("A4").Value = lblTotalRevenue.Text;
                    worksheet.Cell("A5").Value = lblTotalUnpaid.Text;

                    // Top 5 Customers Table
                    worksheet.Cell("A7").Value = "Top 5 Customers by Consumption";

                    for (int col = 0; col < dgvTop5.Columns.Count; col++)
                    {
                        worksheet.Cell(8, col + 1).Value =
                            dgvTop5.Columns[col].HeaderText;
                    }

                    for (int row = 0; row < dgvTop5.Rows.Count; row++)
                    {
                        for (int col = 0; col < dgvTop5.Columns.Count; col++)
                        {
                            worksheet.Cell(row + 9, col + 1).Value =
                                dgvTop5.Rows[row].Cells[col].Value?.ToString();
                        }
                    }

                    worksheet.Columns().AdjustToContents();

                    // Save the Excel file
                    SaveFileDialog saveFileDialog = new SaveFileDialog();
                    saveFileDialog.Filter = "Excel Files (*.xlsx)|*.xlsx";
                    saveFileDialog.FileName = "AnalyticsReport.xlsx";

                    if (saveFileDialog.ShowDialog() == DialogResult.OK)
                    {
                        workbook.SaveAs(saveFileDialog.FileName);

                        MessageBox.Show("Excel report exported successfully!",
                            "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error exporting Excel report:\n{ex.Message}",
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void ExportToPDF()
        {
            try
            {
                PdfDocument document = new PdfDocument();
                document.Info.Title = "Billing System Analytics Report";

                PdfPage page = document.AddPage();
                XGraphics gfx = XGraphics.FromPdfPage(page);

                XFont titleFont = new XFont("Arial", 16, XFontStyleEx.Bold);
                XFont headerFont = new XFont("Arial", 12, XFontStyleEx.Bold);
                XFont normalFont = new XFont("Arial", 10);

                int y = 40;

                // Report Title
                gfx.DrawString("Billing System Analytics Report",
                    titleFont, XBrushes.Black,
                    new XPoint(40, y));

                y += 40;

                // KPI Summary
                gfx.DrawString(lblTotalCustomers.Text,
                    normalFont, XBrushes.Black,
                    new XPoint(40, y));

                y += 20;

                gfx.DrawString(lblTotalRevenue.Text,
                    normalFont, XBrushes.Black,
                    new XPoint(40, y));

                y += 20;

                gfx.DrawString(lblTotalUnpaid.Text,
                    normalFont, XBrushes.Black,
                    new XPoint(40, y));

                y += 40;

                // Top 5 Customers
                gfx.DrawString("Top 5 Customers by Consumption",
                    headerFont, XBrushes.Black,
                    new XPoint(40, y));

                y += 25;

                // Table Headers
                for (int col = 0; col < dgvTop5.Columns.Count; col++)
                {
                    gfx.DrawString(dgvTop5.Columns[col].HeaderText,
                        headerFont, XBrushes.Black,
                        new XPoint(40 + (col * 150), y));
                }

                y += 20;

                // Table Rows
                for (int row = 0; row < dgvTop5.Rows.Count; row++)
                {
                    for (int col = 0; col < dgvTop5.Columns.Count; col++)
                    {
                        string value =
                            dgvTop5.Rows[row].Cells[col].Value?.ToString() ?? "";

                        gfx.DrawString(value,
                            normalFont, XBrushes.Black,
                            new XPoint(40 + (col * 150), y));
                    }

                    y += 20;
                }

                // Save PDF
                SaveFileDialog saveFileDialog = new SaveFileDialog();
                saveFileDialog.Filter = "PDF Files (*.pdf)|*.pdf";
                saveFileDialog.FileName = "AnalyticsReport.pdf";

                if (saveFileDialog.ShowDialog() == DialogResult.OK)
                {
                    document.Save(saveFileDialog.FileName);

                    MessageBox.Show("PDF report exported successfully!",
                        "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error exporting PDF report:\n{ex.Message}",
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnExportExcel_Click(object sender, EventArgs e)
        {
            ExportToExcel();
        }

        private void btnExportPDF_Click(object sender, EventArgs e)
        {
            ExportToPDF();
        }

        private void btnCloseAnalytics_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void frmAnalytics_Load(object sender, EventArgs e)
        {
            LoadKpiSummary();
            LoadMonthlyRevenueChart();
            LoadPaidUnpaidChart();
            LoadTop5Customers();
        }

        private void dgvTop5_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }
    }
}
