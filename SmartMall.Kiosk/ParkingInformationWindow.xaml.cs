
using System;
using System.Windows;

namespace SmartMall.Kiosk
{
    public partial class ParkingInformationWindow : Window
    {
        public ParkingInformationWindow()
        {
            InitializeComponent();
        }

        // 1. PARKING RATES
        private void ParkingRates_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var window = new ParkingRatesWindow
                {
                    Owner = this
                };

                window.ShowDialog();
            }
            catch (Exception ex)
            {
                ShowError("Could not open parking rates", ex);
            }
        }

        // 2. FIND YOUR CAR - ANPR / QR CODE
        private void FindYourCar_Click(object sender, RoutedEventArgs e)
        {
            // Mobile website address
            const string parkingPageUrl =
                "http://10.197.120.123:5173/?mode=find-car";

            try
            {
                var window = new FindCarQrWindow(parkingPageUrl)
                {
                    Owner = this
                };

                window.ShowDialog();
            }
            catch (Exception ex)
            {
                ShowError(
                    "Could not open the Find Your Car QR code",
                    ex);
            }
        }

        // ERROR HANDLING
        private void ShowError(string action, Exception ex)
        {
            MessageBox.Show(
                $"{action}.\n\n{ex.Message}",
                "Parking Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}
