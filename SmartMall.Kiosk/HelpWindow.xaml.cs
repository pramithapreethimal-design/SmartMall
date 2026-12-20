using SmartMall.Kiosk.Services;
using QRCoder;
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SmartMall.Kiosk
{
    public partial class HelpWindow : Window
    {
        private readonly HelpApi _helpApi = new HelpApi();

        // Mobile React chatbot URL.
        // Update this IP if your computer's network IP changes.
        private const string ChatbotMobileUrl =
            "http://10.197.120.123:5173/?mode=chatbot";


        public HelpWindow()
        {
            InitializeComponent();

            // Generate the chatbot QR code when the window opens.
            GenerateChatbotQRCode();
        }


        // GENERATE CHATBOT QR CODE

        private void GenerateChatbotQRCode()
        {
            try
            {

                using var generator = new QRCodeGenerator();


                using var qrData = generator.CreateQrCode(
                    ChatbotMobileUrl,
                    QRCodeGenerator.ECCLevel.Q
                );

                // Generate the QR code as PNG bytes.
                using var qrCode = new PngByteQRCode(qrData);

                byte[] pngBytes = qrCode.GetGraphic(10);

                // Convert the PNG bytes into a WPF image.
                using var stream = new MemoryStream(pngBytes);

                var bitmap = new BitmapImage();

                bitmap.BeginInit();


                bitmap.CacheOption = BitmapCacheOption.OnLoad;

                bitmap.StreamSource = stream;

                bitmap.EndInit();

                ChatbotQrImage.Source = bitmap;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to generate the chatbot QR code.\n" + ex.Message,
                    "QR Code Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }


        // ADD CUSTOMER OR AI MESSAGE TO CHAT

        private void AddChatMessage(string message, bool isUser)
        {
            EmptyState.Visibility = Visibility.Collapsed;

            StackPanel messageContainer = new StackPanel
            {
                HorizontalAlignment = isUser
                    ? HorizontalAlignment.Right
                    : HorizontalAlignment.Left,

                MaxWidth = 760,
                Margin = new Thickness(5, 10, 5, 10)
            };

            // Message sender label
            TextBlock senderLabel = new TextBlock
            {
                Text = isUser ? "YOU" : "SMARTMALL AI",
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(
                    Color.FromRgb(100, 116, 139)
                ),
                Margin = new Thickness(5, 0, 5, 6)
            };

            if (isUser)
            {
                senderLabel.HorizontalAlignment =
                    HorizontalAlignment.Right;
            }

            // Message bubble
            Border messageBorder = new Border
            {
                Background = isUser
                    ? new SolidColorBrush(Color.FromRgb(239, 246, 255))
                    : new SolidColorBrush(Color.FromRgb(248, 250, 252)),

                BorderBrush = isUser
                    ? new SolidColorBrush(Color.FromRgb(219, 234, 254))
                    : new SolidColorBrush(Color.FromRgb(226, 232, 240)),

                BorderThickness = new Thickness(1),

                CornerRadius = new CornerRadius(12),

                Padding = new Thickness(16, 12, 16, 12)
            };

            TextBlock messageText = new TextBlock
            {
                FontSize = 15,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 23,
                Foreground = new SolidColorBrush(
                    Color.FromRgb(30, 41, 59)
                )
            };

            FormatMessage(messageText, message);

            messageBorder.Child = messageText;

            messageContainer.Children.Add(senderLabel);
            messageContainer.Children.Add(messageBorder);

            ChatPanel.Children.Add(messageContainer);

            ChatScrollViewer.ScrollToEnd();
        }

        // Render message text into a TextBlock, preserving line breaks and
        // turning **bold** segments into bold Runs.
        private void FormatMessage(TextBlock textBlock, string message)
        {
            textBlock.Inlines.Clear();

            string[] lines = message.Split('\n');

            for (int i = 0; i < lines.Length; i++)
            {
                AppendFormattedLine(textBlock, lines[i]);

                if (i < lines.Length - 1)
                {
                    textBlock.Inlines.Add(new LineBreak());
                }
            }
        }

        private void AppendFormattedLine(TextBlock textBlock, string line)
        {
            // Splits on "**" so that alternating segments are bold,
            // e.g. "Hours: **9am - 9pm** daily" -> plain, bold, plain.
            string[] parts = line.Split(new[] { "**" }, StringSplitOptions.None);

            for (int i = 0; i < parts.Length; i++)
            {
                if (string.IsNullOrEmpty(parts[i]))
                {
                    continue;
                }

                Run run = new Run(parts[i]);

                if (i % 2 == 1)
                {
                    run.FontWeight = FontWeights.Bold;
                }

                textBlock.Inlines.Add(run);
            }
        }

        // Send customer question to the AI backend
        private async void SendButton_Click(object sender, RoutedEventArgs e)
        {
            string question = QuestionTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(question))
            {
                return;
            }

            if (sender is not Button sendButton)
            {
                return;
            }

            // Display the customer's question.
            AddChatMessage(question, true);

            // Clear input box
            QuestionTextBox.Clear();

            try
            {
                // Disable button while waiting for AI
                sendButton.IsEnabled = false;
                sendButton.Content = "Thinking...";

                // Get answer from AI backend
                string answer = await _helpApi.AskQuestionAsync(question);

                // Display the AI response.
                AddChatMessage(answer, false);
            }
            catch (Exception)
            {
                AddChatMessage(
                    "Sorry, I'm unable to connect right now. Please try again.",
                    false
                );
            }
            finally
            {
                // Re-enable Send button
                sendButton.IsEnabled = true;
                sendButton.Content = "Send";

                QuestionTextBox.Focus();
            }
        }
    }
}
