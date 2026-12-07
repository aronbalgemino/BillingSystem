using System;
using System.Drawing;
using System.Windows.Forms;
using BillingSystem.Utils;

namespace BillingSystem
{
    public class SplashScreen : Form
    {
        private Label lblAppName;
        private Label lblTagline;
        private Label lblLoading;
        private System.Windows.Forms.Timer splashTimer;

        public SplashScreen()
        {
            // Form settings
            this.Text = "Splash Screen";
            this.Size = new Size(500, 300);
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = AppTheme.PrimaryColor;

            // System name
            lblAppName = new Label();
            lblAppName.Text = "BILLING SYSTEM";
            lblAppName.Font = new Font("Arial", 24, FontStyle.Bold);
            lblAppName.ForeColor = Color.White;
            lblAppName.AutoSize = false;
            lblAppName.TextAlign = ContentAlignment.MiddleCenter;
            lblAppName.Size = new Size(500, 70);
            lblAppName.Location = new Point(0, 70);

            // Tagline
            lblTagline = new Label();
            lblTagline.Text = "Electric Billing Management System";
            lblTagline.Font = new Font("Arial", 11);
            lblTagline.ForeColor = AppTheme.AccentColor;
            lblTagline.AutoSize = false;
            lblTagline.TextAlign = ContentAlignment.MiddleCenter;
            lblTagline.Size = new Size(500, 40);
            lblTagline.Location = new Point(0, 140);

            // Loading text
            lblLoading = new Label();
            lblLoading.Text = "Loading...";
            lblLoading.Font = new Font("Arial", 9, FontStyle.Italic);
            lblLoading.ForeColor = AppTheme.AccentColor;
            lblLoading.AutoSize = false;
            lblLoading.TextAlign = ContentAlignment.MiddleCenter;
            lblLoading.Size = new Size(500, 30);
            lblLoading.Location = new Point(0, 200);

            // Add labels to form
            this.Controls.Add(lblAppName);
            this.Controls.Add(lblTagline);
            this.Controls.Add(lblLoading);

            // Timer
            splashTimer = new System.Windows.Forms.Timer();
            splashTimer.Interval = 2500;
            splashTimer.Enabled = false;

            splashTimer.Tick += splashTimer_Tick;
            this.Load += SplashScreen_Load;
        }

        private void SplashScreen_Load(object sender, EventArgs e)
        {
            this.BackColor = AppTheme.PrimaryColor;
            splashTimer.Start();
        }

        private void splashTimer_Tick(object sender, EventArgs e)
        {
            splashTimer.Stop();

            this.Hide();

            var loginForm = new LoginForm();

            loginForm.FormClosed += (s, args) => this.Close();

            loginForm.Show();
        }
    }
}