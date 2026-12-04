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
using BillingSystem.Utils;

namespace BillingSystem
{
    public partial class frmChangePassword : Form
    {
        public frmChangePassword()
        {
            InitializeComponent();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void btnSavePassword_Click(object sender, EventArgs e)
        {
            string currentPassword = txtCurrentPassword.Text;

            if (string.IsNullOrWhiteSpace(currentPassword))
            {
                MessageBox.Show("Please enter your current password.");
                txtCurrentPassword.Focus();
                return;
            }

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                string sql = @"SELECT Password FROM Users
                   WHERE UserID = @UserID";

                using (var cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@UserID", AppSession.CurrentUserID);

                    object storedPassword = cmd.ExecuteScalar();

                    if (storedPassword == null ||
                        storedPassword == DBNull.Value ||
                        storedPassword.ToString() != currentPassword)
                    {
                        MessageBox.Show(
                            "Your current password is incorrect.",
                            "Password Error",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);

                        txtCurrentPassword.Clear();
                        txtCurrentPassword.Focus();
                        return;
                    }
                }
            }
            string newPassword = txtNewPassword.Text;
            string retypePassword = txtRetypePassword.Text;

            if (newPassword != retypePassword)
            {
                MessageBox.Show(
                    "New Password and Retype Password do not match.",
                    "Password Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                txtRetypePassword.Clear();
                txtRetypePassword.Focus();
                return;
            }
            if (newPassword.Length < 8)
            {
                MessageBox.Show("Password must be at least 8 characters long.");
                txtNewPassword.Focus();
                return;
            }

            if (!newPassword.Any(char.IsUpper))
            {
                MessageBox.Show("Password must contain at least one uppercase letter.");
                txtNewPassword.Focus();
                return;
            }

            if (!newPassword.Any(char.IsLower))
            {
                MessageBox.Show("Password must contain at least one lowercase letter.");
                txtNewPassword.Focus();
                return;
            }

            if (!newPassword.Any(char.IsDigit))
            {
                MessageBox.Show("Password must contain at least one numeric digit.");
                txtNewPassword.Focus();
                return;
            }

            if (!newPassword.Any(c => !char.IsLetterOrDigit(c)))
            {
                MessageBox.Show("Password must contain at least one special character.");
                txtNewPassword.Focus();
                return;
            }
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                string updateQuery = @"UPDATE Users
                           SET Password = @NewPassword
                           WHERE UserID = @UserID";

                using (var cmd = new MySqlCommand(updateQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@NewPassword", newPassword);
                    cmd.Parameters.AddWithValue("@UserID", AppSession.CurrentUserID);

                    int rowsAffected = cmd.ExecuteNonQuery();

                    MessageBox.Show("Rows affected: " + rowsAffected);
                }
            }

            MessageBox.Show(
                "Password changed successfully!",
                "Success",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            this.Close();
        }
    }
}
