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

namespace BillingSystem
{
    public partial class frmBillingHistory : Form
    {
        private int _customerId;

        public frmBillingHistory(int customerId)
        {
            InitializeComponent();

            _customerId = customerId;
            LoadCustomerName();
            LoadBillingRecords();
        }
        public frmBillingHistory()
        {
            InitializeComponent();
        }
        private void LoadCustomerName()
        {
            try
            {
                using (var conn = DatabaseConnection.GetConnection())
                {
                    conn.Open();

                    string sql = "SELECT FullName FROM Customers WHERE CustomerID = @CustomerID";

                    using (var cmd = new MySqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@CustomerID", _customerId);

                        object result = cmd.ExecuteScalar();

                        if (result != null)
                        {
                            lblCustomerName.Text = "Billing History — " + result.ToString();
                        }
                        else
                        {
                            MessageBox.Show("Customer not found.");
                            this.Close();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading customer name: " + ex.Message);
            }
        }
        private void LoadBillingRecords()
        {
            try
            {
                using (var conn = DatabaseConnection.GetConnection())
                {
                    conn.Open();

                    string sql = @"SELECT
                            BillingMonth,
                            PreviousReading,
                            PresentReading,
                            Consumption,
                            RatePerCubic,
                            TotalAmount,
                            Status
                           FROM billing
                           WHERE CustomerID = @CustomerID
                           ORDER BY BillingDate DESC";

                    using (var cmd = new MySqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@CustomerID", _customerId);

                        using (var adapter = new MySqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            adapter.Fill(dt);

                            dgvBillingHistory.DataSource = dt;

                            if (dt.Rows.Count == 0)
                            {
                                MessageBox.Show(
                                    "No billing records found for this customer.",
                                    "No Records",
                                    MessageBoxButtons.OK,
                                    MessageBoxIcon.Information
                                );
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading billing records: " + ex.Message);
            }
        }
        private void btnClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
