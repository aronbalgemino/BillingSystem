
using System.Net.Http.Json;
using Microsoft.Maui.Controls;

namespace BillingSystemMobile
{
    // Matches the API login response
    public class LoginResponse
    {
        public int UserID { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }

    public partial class LoginPage : ContentPage
    {
        // Must match MainPage.xaml.cs
        private const string ApiBase = "http://10.0.2.2:5019";

        private readonly HttpClient _http = new HttpClient();

        public LoginPage()
        {
            InitializeComponent();
        }

        // Pressing Go on the password keyboard triggers login
        private void OnPasswordCompleted(object sender, EventArgs e)
        {
            OnLoginClicked(sender, e);
        }

        // Login button clicked
        private async void OnLoginClicked(object sender, EventArgs e)
        {
            lblError.IsVisible = false;
            lblError.Text = string.Empty;

            // Validate username
            if (string.IsNullOrWhiteSpace(entryUsername.Text))
            {
                ShowError("Please enter your username.");
                return;
            }

            // Validate password
            if (string.IsNullOrWhiteSpace(entryPassword.Text))
            {
                ShowError("Please enter your password.");
                return;
            }

            // Prevent double-tapping
            btnLogin.IsEnabled = false;
            btnLogin.Text = "Logging in...";

            try
            {
                var loginData = new
                {
                    username = entryUsername.Text.Trim(),
                    password = entryPassword.Text
                };

                // Send credentials to the API
                var response = await _http.PostAsJsonAsync(
                    $"{ApiBase}/api/auth/login", loginData);

                if (response.IsSuccessStatusCode)
                {
                    // Successful login: navigate to Billing Form
                    await Shell.Current.GoToAsync("//MainPage");
                }
                else if (response.StatusCode ==
                         System.Net.HttpStatusCode.Unauthorized)
                {
                    ShowError(
                        "Invalid username or password, or account is not authorized for mobile access.");
                }
                else
                {
                    ShowError(
                        $"Unexpected error: {(int)response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                ShowError($"Connection error:\n{ex.Message}");
            }
            finally
            {
                btnLogin.IsEnabled = true;
                btnLogin.Text = "Log In";
            }
        }

        // Display inline error message
        private void ShowError(string message)
        {
            lblError.Text = message;
            lblError.IsVisible = true;
        }
    }
}
