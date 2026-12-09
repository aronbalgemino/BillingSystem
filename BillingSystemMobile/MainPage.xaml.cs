
using System.Net.Http.Json;
using Microsoft.Maui.Controls;

namespace BillingSystemMobile
{
    public class CustomerItem
    {
        public int CustomerID { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }

    public partial class MainPage : ContentPage
    {
        private const string ApiBase = "http://localhost:5019";

        private readonly HttpClient _http = new HttpClient();
        private List<CustomerItem> _customers = new();

        public MainPage()
        {
            InitializeComponent();
            Loaded += async (s, e) => await LoadCustomersAsync();
        }

        private async Task LoadCustomersAsync()
        {
            try
            {
                _customers = await _http.GetFromJsonAsync<List<CustomerItem>>(
                    $"{ApiBase}/api/customer") ?? new();

                pickerCustomer.ItemsSource = null;
                pickerCustomer.ItemsSource =
                    _customers.Select(c => c.FullName).ToList();
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync(
                    "Connection Error",
                    $"Could not load customers:\n{ex.Message}",
                    "OK");
            }
        }

        private void OnReadingChanged(object sender, TextChangedEventArgs e)
        {
            ComputeTotal();
        }

        private void ComputeTotal()
        {
            if (!int.TryParse(entryPreviousReading.Text, out int previous))
            {
                entryTotalAmount.Text = string.Empty;
                return;
            }

            if (!int.TryParse(entryPresentReading.Text, out int present))
            {
                entryTotalAmount.Text = string.Empty;
                return;
            }

            if (!decimal.TryParse(entryRate.Text, out decimal rate))
            {
                entryTotalAmount.Text = string.Empty;
                return;
            }

            int consumption = present - previous;

            if (consumption < 0)
            {
                entryTotalAmount.Text = "Invalid readings";
                return;
            }

            entryTotalAmount.Text = (consumption * rate).ToString("N2");
        }

        private async void OnSaveBillClicked(object sender, EventArgs e)
        {
            if (pickerCustomer.SelectedIndex < 0)
            {
                await DisplayAlertAsync(
                    "Validation", "Please select a customer.", "OK");
                return;
            }

            if (string.IsNullOrWhiteSpace(entryBillingMonth.Text))
            {
                await DisplayAlertAsync(
                    "Validation", "Please enter the billing month.", "OK");
                return;
            }

            if (!int.TryParse(entryPreviousReading.Text, out int previous) ||
                !int.TryParse(entryPresentReading.Text, out int present) ||
                !decimal.TryParse(entryRate.Text, out decimal rate))
            {
                await DisplayAlertAsync(
                    "Validation",
                    "Please enter valid numeric values for readings and rate.",
                    "OK");
                return;
            }

            int consumption = present - previous;

            if (consumption < 0)
            {
                await DisplayAlertAsync(
                    "Validation",
                    "Present Reading must be greater than Previous Reading.",
                    "OK");
                return;
            }

            var selectedCustomer = _customers[pickerCustomer.SelectedIndex];

            var record = new
            {
                customerID = selectedCustomer.CustomerID,
                billingMonth = entryBillingMonth.Text.Trim(),
                previousReading = previous,
                presentReading = present,
                consumption = consumption,
                ratePerCubic = rate,
                totalAmount = consumption * rate,
                status = "Unpaid"
            };

            try
            {
                var response = await _http.PostAsJsonAsync(
                    $"{ApiBase}/api/billing", record);

                if (response.IsSuccessStatusCode)
                {
                    await DisplayAlertAsync(
                        "Success",
                        "Billing record saved successfully!",
                        "OK");

                    ClearForm();
                }
                else
                {
                    string error = await response.Content.ReadAsStringAsync();

                    await DisplayAlertAsync(
                        "Error", $"Save failed:\n{error}", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync(
                    "Connection Error",
                    $"Could not reach the API:\n{ex.Message}",
                    "OK");
            }
        }

        private void ClearForm()
        {
            pickerCustomer.SelectedIndex = -1;
            entryBillingMonth.Text = string.Empty;
            entryPreviousReading.Text = string.Empty;
            entryPresentReading.Text = string.Empty;
            entryRate.Text = "18.50";
            entryTotalAmount.Text = string.Empty;
        }
    }
}
