
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;

namespace SmartMall.Kiosk
{
    public partial class ParkingRatesWindow : Window
    {
        private static readonly HttpClient _httpClient = new HttpClient
        {
            BaseAddress = new Uri("http://localhost:5120/"),
            Timeout = TimeSpan.FromMinutes(2)
        };

        private readonly ObservableCollection<ParkingRateCard> _rates = new();

        private bool _isLoading;

        public ParkingRatesWindow()
        {
            InitializeComponent();

            RatesItems.ItemsSource = _rates;

            Loaded += async (_, _) => await LoadRatesAsync();
        }

        private async Task LoadRatesAsync()
        {
            if (_isLoading)
                return;

            _isLoading = true;

            StatusText.Text = "Loading parking rates...";
            StatusText.Visibility = Visibility.Visible;
            RatesItems.Visibility = Visibility.Collapsed;

            try
            {
                using HttpResponseMessage response =
                    await _httpClient.GetAsync("api/Parking/rates");

                string responseBody =
                    await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception(
                        $"API Error: {(int)response.StatusCode} " +
                        $"{response.ReasonPhrase}\n{responseBody}");
                }

                List<ParkingRateDto>? result =
                    JsonSerializer.Deserialize<List<ParkingRateDto>>(
                        responseBody,
                        new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });

                _rates.Clear();

                if (result != null)
                {
                    foreach (var rate in result)
                    {
                        _rates.Add(new ParkingRateCard
                        {
                            VehicleType = rate.RateName,
                            RatePerHour = rate.HourlyRate
                        });
                    }
                }

                if (_rates.Count == 0)
                {
                    StatusText.Text =
                        "No parking rates found. Please try again.";

                    StatusText.Visibility = Visibility.Visible;
                    RatesItems.Visibility = Visibility.Collapsed;
                    return;
                }

                StatusText.Visibility = Visibility.Collapsed;
                RatesItems.Visibility = Visibility.Visible;
            }
            catch (TaskCanceledException)
            {
                StatusText.Text =
                    "Request timed out. Please check that the API is running.";

                StatusText.Visibility = Visibility.Visible;
                RatesItems.Visibility = Visibility.Collapsed;
            }
            catch (HttpRequestException ex)
            {
                StatusText.Text =
                    $"Could not connect to the Parking API.\n\n{ex.Message}";

                StatusText.Visibility = Visibility.Visible;
                RatesItems.Visibility = Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                StatusText.Text =
                    $"Could not load parking rates.\n\n{ex.Message}";

                StatusText.Visibility = Visibility.Visible;
                RatesItems.Visibility = Visibility.Collapsed;
            }
            finally
            {
                _isLoading = false;
            }
        }

        private async void Refresh_Click(
            object sender, RoutedEventArgs e)
        {
            await LoadRatesAsync();
        }

        private void Close_Click(
            object sender, RoutedEventArgs e)
        {
            Close();
        }

        // Matches the actual ParkingRates database/API response.
        public class ParkingRateDto
        {
            public long Id { get; set; }

            public string RateName { get; set; } = string.Empty;

            public decimal HourlyRate { get; set; }

            public DateTime EffectiveFrom { get; set; }

            public DateTime? EffectiveTo { get; set; }

            public bool IsActive { get; set; }
        }

        // Keeps the existing XAML bindings unchanged.
        public class ParkingRateCard
        {
            public string VehicleType { get; set; } = string.Empty;

            public decimal RatePerHour { get; set; }
        }
    }
}
