using BillingSystem.Database;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using ClosedXML.Excel;
using PdfSharp.Pdf;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using BillingSystem.Utils;

namespace BillingSystem
{
    public partial class CustomerListForm : Form
    {
        public CustomerListForm()
        {
            InitializeComponent();
            ApplyTheme();
            LoadCustomers();
            ApplyPermissions();
            InitStatusStrip();
            ConfigureDataGridView();

        }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {

        }

        private void dgvCustomers_CellContentClick_1(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            _selectedCustomerId = Convert.ToInt32(
                dgvCustomers.Rows[e.RowIndex].Cells["CustomerID"].Value);

            _hasUserSelectedCustomer = true;
        }
        // Stores the CustomerID of the currently selected row.
        // 0 means no customer is currently selected.
        private int _selectedCustomerId = 0;
        private bool _canEdit = true;
        private bool _isLoadingCustomers = false;
        private bool _hasUserSelectedCustomer = false;
        private void dgvCustomers_SelectionChanged(object sender, EventArgs e)
        {
            _selectedCustomerId = 0;
            _hasUserSelectedCustomer = false;

            if (dgvCustomers.CurrentRow == null)
                return;

            if (dgvCustomers.CurrentRow.DataBoundItem is DataRowView rowView)
            {
                if (int.TryParse(rowView["CustomerID"].ToString(), out int id))
                {
                    _selectedCustomerId = id;
                }
            }
        }
        private void OpenEditForm()
        {
            if (_selectedCustomerId == 0)
            {
                MessageBox.Show(
                    "Please select a customer to edit.",
                    "No Selection",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            // Open AddCustomerForm in EDIT mode
            AddCustomerForm editForm = new AddCustomerForm(_selectedCustomerId);

            // Refresh the customer list when the edit form closes
            editForm.FormClosed += (s, args) => LoadCustomers();

            editForm.ShowDialog(this);
        }
        private void dgvCustomers_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            // Ignore double-clicking the header row
            if (e.RowIndex < 0) return;

            if (!_canEdit)
            {
                MessageBox.Show("You do not have permission to edit customers.",
                "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            MessageBox.Show("Double-click event triggered!");
            OpenEditForm();
        }
        private void btnAdd_Click(object sender, EventArgs e)
        {
            AddCustomerForm addForm = new AddCustomerForm();
            addForm.ShowDialog();
            LoadCustomers();
        }
        private void LoadCustomers()
        {
            try
            {
                using (var conn = DatabaseConnection.GetConnection())
                {
                    conn.Open();

                    string sql = "SELECT CustomerID, FullName, Address, ContactNumber, Email, Balance, Status FROM Customers";

                    using (var cmd = new MySqlCommand(sql, conn))
                    using (var adapter = new MySqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        _isLoadingCustomers = true;

                        dgvCustomers.Columns.Clear();
                        dgvCustomers.AutoGenerateColumns = true;
                        dgvCustomers.DataSource = dt;

                        dgvCustomers.ClearSelection();
                        dgvCustomers.CurrentCell = null;
                        _selectedCustomerId = 0;

                        _isLoadingCustomers = false;

                        BeginInvoke(new Action(() =>
                        {
                            _isLoadingCustomers = true;

                            dgvCustomers.ClearSelection();
                            dgvCustomers.CurrentCell = null;
                            _selectedCustomerId = 0;

                            _isLoadingCustomers = false;
                        }));
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading customers: " + ex.Message);
            }
        }
        private void SearchCustomers()
        {
            string keyword = txtSearch.Text.Trim();

            try
            {
                using (var conn = DatabaseConnection.GetConnection())
                {
                    conn.Open();

                    string sql = @"SELECT CustomerID, FullName, Address,
                           ContactNumber, Email, Balance, Status
                           FROM Customers
                           WHERE FullName LIKE @keyword
                           OR Address LIKE @keyword";

                    using (var cmd = new MySqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@keyword", "%" + keyword + "%");

                        using (var adapter = new MySqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            adapter.Fill(dt);

                            dgvCustomers.DataSource = dt;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error searching customers: " + ex.Message);
            }
        }
        private void DeleteCustomer(int customerId)
        {
            try
            {
                using (var conn = DatabaseConnection.GetConnection())
                {
                    conn.Open();

                    // Parameterized DELETE — removes exactly one row
                    string sql = "DELETE FROM Customers WHERE CustomerID = @CustomerID;";

                    using (var cmd = new MySqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@CustomerID", customerId);

                        int rowsAffected = cmd.ExecuteNonQuery();

                        if (rowsAffected > 0)
                        {
                            MessageBox.Show(
                                "Customer deleted successfully.",
                                "Deleted",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Information);

                            LoadCustomers();           // Refresh the grid

                            _selectedCustomerId = 0;   // Clear selection tracker
                        }
                        else
                        {
                            MessageBox.Show(
                                "Customer could not be deleted. It may no longer exist.",
                                "Delete Failed",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Error);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error deleting customer:\n{ex.Message}",
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
        private void btnSearch_Click(object sender, EventArgs e)
        {
            SearchCustomers();
        }

        private void txtSearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                SearchCustomers();
                e.SuppressKeyPress = true;
            }
        }
        private void ConfigureDataGridView()
        {
            dgvCustomers.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;

            dgvCustomers.SelectionMode =
                DataGridViewSelectionMode.FullRowSelect;

            dgvCustomers.MultiSelect = false;

            dgvCustomers.ReadOnly = true;

            dgvCustomers.AllowUserToAddRows = false;

            dgvCustomers.RowHeadersVisible = false;

            dgvCustomers.Columns["Status"].DataPropertyName = "Status";
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            // Step 1: Make sure a customer is selected
            if (_selectedCustomerId == 0 || !_hasUserSelectedCustomer)
            {
                MessageBox.Show(
                    "Please select a customer to delete.",
                    "No Selection",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            // Step 2: Confirm before deleting
            DialogResult confirm = MessageBox.Show(
                "Are you sure you want to delete this customer?\n" +
                "All billing records for this customer will also be deleted.",
                "Confirm Delete",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            // Step 3: Delete only if the user clicks Yes
            if (confirm == DialogResult.Yes)
            {
                DeleteCustomer(_selectedCustomerId);
            }
        }

        private void btnAnalytics_Click(object sender, EventArgs e)
        {
            frmAnalytics analytics = new frmAnalytics();

            AuditLogger.Log("VIEW_ANALYTICS",
                $"{AppSession.CurrentUsername} opened the Analytics Dashboard.");

            analytics.ShowDialog();
        }
        private void ExportToExcel()
        {
            try
            {
                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("Customers");

                    // Add column headers
                    for (int i = 0; i < dgvCustomers.Columns.Count; i++)
                    {
                        worksheet.Cell(1, i + 1).Value =
                            dgvCustomers.Columns[i].HeaderText;
                    }

                    // Add customer data
                    for (int i = 0; i < dgvCustomers.Rows.Count; i++)
                    {
                        if (!dgvCustomers.Rows[i].IsNewRow)
                        {
                            for (int j = 0; j < dgvCustomers.Columns.Count; j++)
                            {
                                worksheet.Cell(i + 2, j + 1).Value =
                                    dgvCustomers.Rows[i].Cells[j].Value?.ToString();
                            }
                        }
                    }

                    worksheet.Columns().AdjustToContents();

                    using (SaveFileDialog saveFileDialog = new SaveFileDialog())
                    {
                        saveFileDialog.Filter = "Excel Files (*.xlsx)|*.xlsx";
                        saveFileDialog.FileName = "CustomerList.xlsx";

                        if (saveFileDialog.ShowDialog() == DialogResult.OK)
                        {
                            workbook.SaveAs(saveFileDialog.FileName);
                            AuditLogger.Log("EXPORT_EXCEL",
                            $"{AppSession.CurrentUsername} exported customer list to Excel.");

                            MessageBox.Show(
                                "Customer list exported successfully!",
                                "Success",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Information);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error exporting to Excel: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void btnExportExcel_Click(object sender, EventArgs e)
        {
            ExportToExcel();
        }
        private void ExportToPdf()
        {
            try
            {
                GlobalFontSettings.UseWindowsFontsUnderWindows = true;

                using (PdfDocument document = new PdfDocument())
                {
                    document.Info.Title = "Customer List";

                    int columnCount = dgvCustomers.Columns.Count;

                    double rowHeight = 20;
                    double startX = 20;
                    double startY = 100;
                    double bottomMargin = 40;

                    XFont titleFont = new XFont("Arial", 16, XFontStyleEx.Bold);
                    XFont headerFont = new XFont("Arial", 9, XFontStyleEx.Bold);
                    XFont bodyFont = new XFont("Arial", 8, XFontStyleEx.Regular);

                    PdfPage firstPage = document.AddPage();
                    firstPage.Orientation = PdfSharp.PageOrientation.Landscape;

                    int rowsPerPage = (int)(
                        (firstPage.Height - startY - bottomMargin) / rowHeight);

                    if (rowsPerPage < 1)
                    {
                        rowsPerPage = 1;
                    }

                    int totalRows = 0;

                    foreach (DataGridViewRow row in dgvCustomers.Rows)
                    {
                        if (!row.IsNewRow)
                        {
                            totalRows++;
                        }
                    }

                    int totalPages = Math.Max(
                        1,
                        (int)Math.Ceiling((double)totalRows / rowsPerPage));

                    double columnWidth = (firstPage.Width - 40) / columnCount;

                    for (int pageIndex = 0; pageIndex < totalPages; pageIndex++)
                    {
                        PdfPage page;

                        if (pageIndex == 0)
                        {
                            page = firstPage;
                        }
                        else
                        {
                            page = document.AddPage();
                            page.Orientation = PdfSharp.PageOrientation.Landscape;
                        }

                        XGraphics gfx = XGraphics.FromPdfPage(page);

                        // Title
                        gfx.DrawString(
                            "Customer List",
                            titleFont,
                            XBrushes.Black,
                            new XRect(0, 30, page.Width, 30),
                            XStringFormats.Center);

                        // Column headers
                        for (int i = 0; i < columnCount; i++)
                        {
                            gfx.DrawString(
                                dgvCustomers.Columns[i].HeaderText,
                                headerFont,
                                XBrushes.Black,
                                new XRect(
                                    startX + (i * columnWidth),
                                    70,
                                    columnWidth,
                                    rowHeight),
                                XStringFormats.Center);
                        }

                        int startRow = pageIndex * rowsPerPage;
                        int endRow = startRow + rowsPerPage;

                        int rowIndex = 0;
                        double currentY = startY;

                        // Customer records
                        foreach (DataGridViewRow row in dgvCustomers.Rows)
                        {
                            if (row.IsNewRow)
                            {
                                continue;
                            }

                            if (rowIndex >= startRow && rowIndex < endRow)
                            {
                                for (int j = 0; j < columnCount; j++)
                                {
                                    string cellValue =
                                        row.Cells[j].Value?.ToString() ?? "";

                                    gfx.DrawString(
                                        cellValue,
                                        bodyFont,
                                        XBrushes.Black,
                                        new XRect(
                                            startX + (j * columnWidth),
                                            currentY,
                                            columnWidth,
                                            rowHeight),
                                        XStringFormats.Center);
                                }

                                currentY += rowHeight;
                            }

                            // Always advance to the next customer
                            rowIndex++;
                        }

                        // Page number
                        gfx.DrawString(
                            "Page " + (pageIndex + 1) + " of " + totalPages,
                            bodyFont,
                            XBrushes.Black,
                            new XRect(
                                0,
                                page.Height - 25,
                                page.Width,
                                20),
                            XStringFormats.Center);
                    }

                    using (SaveFileDialog saveFileDialog = new SaveFileDialog())
                    {
                        saveFileDialog.Filter = "PDF Files (*.pdf)|*.pdf";
                        saveFileDialog.FileName = "CustomerList.pdf";

                        if (saveFileDialog.ShowDialog() == DialogResult.OK)
                        {
                            document.Save(saveFileDialog.FileName);

                            AuditLogger.Log("EXPORT_PDF",
                                $"{AppSession.CurrentUsername} exported customer list to PDF.");

                            MessageBox.Show(
                                "Customer list exported successfully to PDF!",
                                "Success",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Information);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error exporting to PDF: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void btnExportPdf_Click(object sender, EventArgs e)
        {
            ExportToPdf();
        }
        private void btnLogout_Click(object sender, EventArgs e)
        {
            AuditLogger.Log("LOGOUT",
                $"{AppSession.CurrentFullName} logged out.");

            AppSession.Clear();

            LoginForm loginForm = new LoginForm();
            loginForm.Show();

            this.Close();
        }

        private void btnAuditLog_Click(object sender, EventArgs e)
        {
            frmAuditLogs auditForm = new frmAuditLogs();
            auditForm.ShowDialog(this);
        }

        private void btnManagePermissions_Click(object sender, EventArgs e)
        {
           if(AppSession.CurrentRole != "Admin")
            {
                MessageBox.Show(
                    "You do not have permission to manage permissions.",
                    "Access Denied",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            frmManagePermissions permForm = new frmManagePermissions();
            permForm.ShowDialog(this);
        }
        private void ApplyPermissions()
        {
            try
            {
                using (var conn = DatabaseConnection.GetConnection())
                {
                    conn.Open();

                    string sql = @"SELECT PermissionName, IsAllowed
                           FROM UserPermissions
                           WHERE Role = @Role;";

                    using (var cmd = new MySqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Role",
                            AppSession.CurrentRole);

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string permName =
                                    reader.GetString("PermissionName");

                                bool isAllowed =
                                    reader.GetBoolean("IsAllowed");

                                switch (permName)
                                {
                                    case "AddCustomer":
                                        btnAdd.Enabled = isAllowed;
                                        break;

                                    case "EditCustomer":
                                        _canEdit = isAllowed;
                                        break;

                                    case "DeleteCustomer":
                                        btnDelete.Enabled = isAllowed;
                                        break;

                                    case "Analytics":
                                        btnAnalytics.Enabled = isAllowed;
                                        break;

                                    case "ExportExcel":
                                        btnExportExcel.Enabled = isAllowed;
                                        break;

                                    case "ExportPdf":
                                        btnExportPdf.Enabled = isAllowed;
                                        break;

                                    case "AuditLogs":
                                        btnAuditLog.Enabled = isAllowed;
                                        break;

                                    case "ManagePermissions":
                                        btnManagePermissions.Enabled = isAllowed;
                                        break;
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading permissions:\n{ex.Message}",
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void statusTimer_Tick(object sender, EventArgs e)
        {
            UpdateClock();
        }
        private void UpdateClock()
        {
            lblStatusTime.Text = DateTime.Now.ToString("dddd, MMMM dd yyyy hh:mm:ss tt");
        }
        private void InitStatusStrip()
        {
            lblStatusUser.Text =
                $"User: {AppSession.CurrentFullName} | Role: {AppSession.CurrentRole}";

            UpdateClock();
        }
        private void ApplyTheme()
        {
            // Form background
            this.BackColor = AppTheme.BackgroundColor;

            // Action buttons
            btnAdd.BackColor = AppTheme.SuccessColor;
            btnAdd.ForeColor = Color.White;

            btnDelete.BackColor = AppTheme.DangerColor;
            btnDelete.ForeColor = Color.White;

            btnAnalytics.BackColor = AppTheme.PrimaryColor;
            btnAnalytics.ForeColor = Color.White;

            btnExportExcel.BackColor = AppTheme.SecondaryColor;
            btnExportExcel.ForeColor = Color.White;

            btnExportPdf.BackColor = AppTheme.SecondaryColor;
            btnExportPdf.ForeColor = Color.White;

            btnAuditLog.BackColor = AppTheme.SecondaryColor;
            btnAuditLog.ForeColor = Color.White;

            btnManagePermissions.BackColor = AppTheme.DangerColor;
            btnManagePermissions.ForeColor = Color.White;

            // DataGridView header colors
            dgvCustomers.ColumnHeadersDefaultCellStyle.BackColor =
                AppTheme.PrimaryColor;
            dgvCustomers.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvCustomers.ColumnHeadersDefaultCellStyle.Font =
                new Font("Segoe UI", 9f, FontStyle.Bold);

            // Alternating row colors
            dgvCustomers.AlternatingRowsDefaultCellStyle.BackColor =
                AppTheme.GridRowAlt;
        }

        private void dgvCustomers_CellFormatting(object sender,
    DataGridViewCellFormattingEventArgs e)
        {
            // Skip the header row
            if (e.RowIndex < 0) return;

            // Read Status from the data behind this row
            var rowData = dgvCustomers.Rows[e.RowIndex].DataBoundItem as DataRowView;
            string status = rowData?["Status"]?.ToString() ?? "";

            if (status == "Inactive")
            {
                // The whole row turns light red
                e.CellStyle.BackColor = AppTheme.InactiveRowColor;
            }
            else if (status == "Active" &&
                     dgvCustomers.Columns[e.ColumnIndex].DataPropertyName == "Status")
            {
                // Only the Status cell turns light green
                e.CellStyle.BackColor = AppTheme.ActiveRowColor;
            }
        }

        private void btnChangePassword_Click(object sender, EventArgs e)
        {
            frmChangePassword changePasswordForm = new frmChangePassword();
            changePasswordForm.ShowDialog();
        }

        private void btnViewBilling_Click(object sender, EventArgs e)
        {
            if (_selectedCustomerId == 0 || !_hasUserSelectedCustomer)
            {
                MessageBox.Show(
                    "Please select a customer first.",
                    "No Customer Selected",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );

                return;
            }

            using (frmBillingHistory billingForm =
                   new frmBillingHistory(_selectedCustomerId))
            {
                billingForm.ShowDialog(this);
            }
        }

        private void dgvCustomers_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            _selectedCustomerId = Convert.ToInt32(
                dgvCustomers.Rows[e.RowIndex].Cells["CustomerID"].Value
            );

            _hasUserSelectedCustomer = true;
        }
    }
}