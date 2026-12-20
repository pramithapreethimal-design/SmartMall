using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using QRCoder;
using SmartMall.Navigation;

namespace SmartMall.Kiosk
{
    public partial class MapNavigationWindow : Window
    {
        // One shared HttpClient for the whole app (not one per window)
        private static readonly HttpClient _httpClient = new HttpClient
        {
            BaseAddress = new Uri("http://localhost:5120/")
        };

        private readonly int _kioskNodeId;
        private readonly int _destinationNodeId;
        private readonly string _targetName;

        // ---------------- floors / maps ----------------
        // Put the two *_wpf.svg files in the project's Images folder (Build Action = Resource).
        private record FloorMap(string Name, string SvgUri, double Width, double Height);

        private static readonly Dictionary<int, FloorMap> Floors = new()
        {
            [1] = new("Ground floor",
                "pack://application:,,,/Assests/Maps/FLOOR_DEMARCATE_-_GROUND_FLOOR.svg", 1058, 1346),
            [2] = new("Level 1",
                "pack://application:,,,/Assests/Maps/FLOOR_DEMARCATE_-_FIRST_FLOOR.svg", 1047, 1390
                ),
        };
        private List<List<SmartMall.Navigation.MapNode>> _segments = new(); // the route, split per floor
        private int _segmentIndex;
        private bool _isFirstRender = true;

        public MapNavigationWindow(string targetName, int kioskNodeId, int destinationNodeId)
        {
            InitializeComponent();
            _targetName = targetName;
            DestinationTitle.Text = $"Route to {targetName}";

            _kioskNodeId = kioskNodeId;
            _destinationNodeId = destinationNodeId;

            GenerateQRCode(targetName, destinationNodeId);
            Loaded += MapNavigationWindow_Loaded;
        }

        private async void MapNavigationWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                var path = await _httpClient.GetFromJsonAsync<List<MapNode>>(
                    $"api/Map/route?startId={_kioskNodeId}&destNode={_destinationNodeId}");

                if (path == null || path.Count == 0)
                {
                    MessageBox.Show("No route found to this destination.");
                    return;
                }

                _segments = SplitByFloor(path);
                BuildStepList();
                StartPulseAnimation(KioskPinScale, KioskPin);

                GoToSegment(0);
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                MessageBox.Show("No route found to this destination.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Could not load the route: {ex.Message}",
                    "Route Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // ---------------- show a floor map ----------------
        private void ShowFloor(int floorId)
        {
            if (!Floors.TryGetValue(floorId, out var f)) f = Floors[0];

            MapCanvas.Width = f.Width;
            MapCanvas.Height = f.Height;
            MapSvg.Width = f.Width;
            MapSvg.Height = f.Height;
            MapSvg.Source = new Uri(f.SvgUri);
            FloorTitle.Text = f.Name;
        }

        // Split the Dijkstra path into pieces, one per floor
        // (needs MapNode.FloorId - it defaults to 0, so everything is "ground floor" until the API sends it)
        private static List<List<SmartMall.Navigation.MapNode>> SplitByFloor(List<SmartMall.Navigation.MapNode> path)
        {
            var result = new List<List<MapNode>>();
            foreach (var n in path)
            {
                if (result.Count == 0 || result[^1][0].FloorId != n.FloorId)
                    result.Add(new List<MapNode>());
                result[^1].Add(n);
            }
            return result;
        }

        // ---------------- navigation between steps, with a fade transition ----------------

        // Entry point for moving to any step (Next-floor button OR clicking a step in the list).
        // Fades the map out, swaps the floor/route underneath, then fades back in -
        // avoids the abrupt cut you'd get from just re-rendering immediately.
        private void GoToSegment(int newIndex)
        {
            if (newIndex < 0 || newIndex >= _segments.Count) return;
            _segmentIndex = newIndex;

            if (_isFirstRender)
            {
                _isFirstRender = false;
                DrawSegment();
                return;
            }

            var fadeOut = new DoubleAnimation
            {
                From = 1.0,
                To = 0.0,
                Duration = TimeSpan.FromMilliseconds(180)
            };

            fadeOut.Completed += (s, e) =>
            {
                DrawSegment();

                var fadeIn = new DoubleAnimation
                {
                    From = 0.0,
                    To = 1.0,
                    Duration = TimeSpan.FromMilliseconds(220)
                };
                MapCanvas.BeginAnimation(UIElement.OpacityProperty, fadeIn);
            };

            MapCanvas.BeginAnimation(UIElement.OpacityProperty, fadeOut);
        }

        // ---------------- route path smoothing ----------------

        // Turns a list of straight waypoints into a smooth path with rounded corners,
        // instead of the sharp zig-zag you get from connecting the dots directly.
        private static PathGeometry BuildRoundedRoute(List<Point> points, double cornerRadius = 18)
        {
            var figure = new PathFigure { StartPoint = points[0], IsClosed = false };

            if (points.Count == 2)
            {
                // Only two points - nothing to round, just a straight segment.
                figure.Segments.Add(new LineSegment(points[1], true));
            }
            else
            {
                for (int i = 1; i < points.Count - 1; i++)
                {
                    Point prev = points[i - 1];
                    Point curr = points[i];
                    Point next = points[i + 1];

                    double d1 = Distance(curr, prev);
                    double d2 = Distance(curr, next);
                    double r = Math.Min(cornerRadius, Math.Min(d1, d2) / 2);

                    Point before = PointTowards(curr, prev, r);
                    Point after = PointTowards(curr, next, r);

                    // Straight run up to just before the corner, then a curve through the corner.
                    figure.Segments.Add(new LineSegment(before, true));
                    figure.Segments.Add(new QuadraticBezierSegment(curr, after, true));
                }

                figure.Segments.Add(new LineSegment(points[^1], true));
            }

            return new PathGeometry(new[] { figure });
        }

        private static double Distance(Point a, Point b) =>
            Math.Sqrt(Math.Pow(b.X - a.X, 2) + Math.Pow(b.Y - a.Y, 2));

        private static Point PointTowards(Point from, Point to, double distance)
        {
            double total = Distance(from, to);
            if (total == 0) return from;
            double t = distance / total;
            return new Point(from.X + (to.X - from.X) * t, from.Y + (to.Y - from.Y) * t);
        }

        // Places small triangular arrows along the route, each rotated to point
        // in the direction of travel at that point on the path.
        private void DrawDirectionArrows(PathGeometry routeGeometry, int arrowCount = 5)
        {
            // Remove any arrows left over from the previous floor segment.
            var old = MapCanvas.Children.OfType<Polygon>()
                .Where(p => (string)p.Tag == "RouteArrow")
                .ToList();

            foreach (var arrow in old)
                MapCanvas.Children.Remove(arrow);

            for (int i = 1; i < arrowCount; i++)
            {
                double fraction = (double)i / arrowCount;
                routeGeometry.GetPointAtFractionLength(fraction, out Point point, out Point tangent);
                double angleDeg = Math.Atan2(tangent.Y, tangent.X) * 180 / Math.PI;

                var arrow = new Polygon
                {
                    Points = new PointCollection { new Point(-6, -5), new Point(7, 0), new Point(-6, 5) },
                    Fill = Brushes.White,
                    Stroke = new SolidColorBrush(Color.FromRgb(0x21, 0x96, 0xF3)),
                    StrokeThickness = 1.5,
                    Tag = "RouteArrow",
                    RenderTransform = new RotateTransform(angleDeg),
                    IsHitTestVisible = false
                };

                Canvas.SetLeft(arrow, point.X);
                Canvas.SetTop(arrow, point.Y);
                MapCanvas.Children.Add(arrow);
            }
        }

        // ---------------- animated walking dot ----------------

        // Moves WalkingDot continuously along the given route, rotating to match
        // the path's direction at each point. Loops forever since this is a static
        // (not live-tracked) display - it's purely to make the direction of travel obvious.
        private void AnimateWalkingDot(PathGeometry routeGeometry)
        {
            WalkingDotTransform.BeginAnimation(MatrixTransform.MatrixProperty, null);

            double length = ApproximatePathLength(routeGeometry);
            const double speedPixelsPerSecond = 160;
            double seconds = Math.Max(2.0, length / speedPixelsPerSecond);

            var pathAnimation = new MatrixAnimationUsingPath
            {
                PathGeometry = routeGeometry,
                Duration = TimeSpan.FromSeconds(seconds),
                DoesRotateWithTangent = true,
                RepeatBehavior = RepeatBehavior.Forever
            };

            WalkingDotTransform.BeginAnimation(MatrixTransform.MatrixProperty, pathAnimation);
        }

        // WPF's PathGeometry doesn't expose total length directly, so approximate it
        // by sampling points along the path and summing the distances between them.
        private static double ApproximatePathLength(PathGeometry geometry, int samples = 40)
        {
            double length = 0;
            geometry.GetPointAtFractionLength(0, out Point prev, out _);

            for (int i = 1; i <= samples; i++)
            {
                geometry.GetPointAtFractionLength((double)i / samples, out Point current, out _);
                length += Distance(prev, current);
                prev = current;
            }

            return length;
        }

        // ---------------- pulsing "you are here" marker ----------------

        private static void StartPulseAnimation(ScaleTransform scale, UIElement element)
        {
            var scaleAnim = new DoubleAnimation
            {
                From = 1.0,
                To = 1.35,
                Duration = TimeSpan.FromSeconds(0.9),
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };

            var opacityAnim = new DoubleAnimation
            {
                From = 1.0,
                To = 0.55,
                Duration = TimeSpan.FromSeconds(0.9),
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };

            scale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnim);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnim);
            element.BeginAnimation(UIElement.OpacityProperty, opacityAnim);
        }

        // ---------------- step list panel ----------------

        private class StepListItem
        {
            public int SegmentIndex { get; set; }
            public string Title { get; set; }
            public List<string> TurnInstructions { get; set; }
        }

        // Builds the clickable step list once the full route is known. One entry per floor segment,
        // matching the existing Next-floor stepping logic, plus basic turn-by-turn text per step.
        private void BuildStepList()
        {
            StepList.Items.Clear();

            for (int i = 0; i < _segments.Count; i++)
            {
                bool last = i == _segments.Count - 1;
                var seg = _segments[i];
                string floorName = Floors.TryGetValue(seg[0].FloorId, out var f) ? f.Name : $"Floor {seg[0].FloorId}";

                string title = last
                    ? $"Step {i + 1} - Arrive at {_targetName}"
                    : $"Step {i + 1} - {floorName}";

                var item = new StepListItem
                {
                    SegmentIndex = i,
                    Title = title,
                    TurnInstructions = GenerateTurnInstructions(seg)
                };

                StepList.Items.Add(BuildStepListVisual(item));
            }
        }

        private Border BuildStepListVisual(StepListItem item)
        {
            var panel = new StackPanel { Margin = new Thickness(4) };

            panel.Children.Add(new TextBlock
            {
                Text = item.Title,
                FontWeight = FontWeights.SemiBold,
                FontSize = 15,
                TextWrapping = TextWrapping.Wrap,
                Foreground = (Brush)new BrushConverter().ConvertFromString("#0A192F")
            });

            foreach (var turn in item.TurnInstructions)
            {
                panel.Children.Add(new TextBlock
                {
                    Text = "•  " + turn,
                    FontSize = 13,
                    Foreground = (Brush)new BrushConverter().ConvertFromString("#64748B"),
                    Margin = new Thickness(8, 2, 0, 0),
                    TextWrapping = TextWrapping.Wrap
                });
            }

            var border = new Border
            {
                Padding = new Thickness(10),
                Margin = new Thickness(0, 0, 0, 8),
                CornerRadius = new CornerRadius(8),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                Child = panel,
                Tag = item.SegmentIndex
            };

            border.MouseLeftButtonUp += (s, e) => GoToSegment(item.SegmentIndex);

            return border;
        }

        // Re-colors the step list so the currently active step is visually highlighted.
        private void HighlightActiveStep()
        {
            var activeBackground = (Brush)new BrushConverter().ConvertFromString("#EFF6FF");
            var activeBorder = (Brush)new BrushConverter().ConvertFromString("#2563EB");

            foreach (var obj in StepList.Items)
            {
                if (obj is Border border)
                {
                    bool isActive = border.Tag is int idx && idx == _segmentIndex;
                    border.Background = isActive ? activeBackground : Brushes.Transparent;
                    border.BorderBrush = isActive ? activeBorder : Brushes.Transparent;
                    border.BorderThickness = new Thickness(isActive ? 2 : 0);
                }
            }
        }

        // Produces simple "turn left / turn right / head straight" text from the raw waypoint
        // angles within one floor segment. There's no real-world bearing data to work with here,
        // just pixel coordinates, so this is an approximation rather than a precise instruction.
        //
        // NOTE on left/right: screen coordinates have Y increasing DOWNWARD. The sign convention
        // below assumes that produces the expected left/right label on your actual floor plan.
        // If a turn reads backwards when you test it against a real route, swap the two branches
        // in the "direction" line below.
        private static List<string> GenerateTurnInstructions(List<MapNode> nodes)
        {
            var instructions = new List<string>();

            if (nodes.Count < 2)
            {
                instructions.Add("You are already here.");
                return instructions;
            }

            instructions.Add("Head straight ahead");

            const double turnThresholdDegrees = 25;

            for (int i = 1; i < nodes.Count - 1; i++)
            {
                var prev = new Point(nodes[i - 1].X, nodes[i - 1].Y);
                var curr = new Point(nodes[i].X, nodes[i].Y);
                var next = new Point(nodes[i + 1].X, nodes[i + 1].Y);

                var v1 = new Vector(curr.X - prev.X, curr.Y - prev.Y);
                var v2 = new Vector(next.X - curr.X, next.Y - curr.Y);

                if (v1.Length == 0 || v2.Length == 0) continue;

                double cross = v1.X * v2.Y - v1.Y * v2.X;
                double dot = v1.X * v2.X + v1.Y * v2.Y;
                double angleDeg = Math.Atan2(cross, dot) * 180 / Math.PI;

                if (Math.Abs(angleDeg) < turnThresholdDegrees)
                    continue; // Not a real turn - keep going straight, don't clutter the list.

                // See the NOTE above the method - flip this if it reads backwards on your map.
                string direction = angleDeg > 0 ? "right" : "left";
                instructions.Add($"Turn {direction}");
            }

            instructions.Add("Continue to the destination");

            return instructions;
        }

        // ---------------- draw one floor of the route ----------------
        private void DrawSegment()
        {
            var seg = _segments[_segmentIndex];
            bool last = _segmentIndex == _segments.Count - 1;

            ShowFloor(seg[0].FloorId);

            // blue dot: the kiosk on the first floor, the arrival point (escalator/stairs/lift) on later floors
            Canvas.SetLeft(KioskPin, seg[0].X - 10);
            Canvas.SetTop(KioskPin, seg[0].Y - 10);

            // red dot: only on the last floor of the trip
            DestinationPin.Visibility = last ? Visibility.Visible : Visibility.Collapsed;
            if (last)
            {
                var end = seg[^1];
                Canvas.SetLeft(DestinationPin, end.X - 12);
                Canvas.SetTop(DestinationPin, end.Y - 12);
            }

            var points = seg.Select(n => new Point(n.X, n.Y)).ToList();
            var routeGeometry = BuildRoundedRoute(points);

            RouteHalo.Data = routeGeometry;
            RouteLine.Data = routeGeometry;

            DrawDirectionArrows(routeGeometry);
            AnimateWalkingDot(routeGeometry);
            HighlightActiveStep();

            // "Next floor" button
            if (last)
            {
                NextFloorButton.Visibility = Visibility.Collapsed;
            }
            else
            {
                var nextFloorId = _segments[_segmentIndex + 1][0].FloorId;
                NextFloorButton.Content = $"Then go to {Floors[nextFloorId].Name} ▶";
                NextFloorButton.Visibility = Visibility.Visible;
            }
        }

        private void NextFloorButton_Click(object sender, RoutedEventArgs e)
        {
            GoToSegment(_segmentIndex + 1);
        }

        // ---------------- QR code ----------------
        private void GenerateQRCode(string targetName, int targetNodeId)
        {
            string mobileAppUrl = "http://10.197.120.123:5173/";

            string payloadUrl =
                $"{mobileAppUrl}?startNode={_kioskNodeId}" +
                $"&destNode={targetNodeId}" +
                $"&shop={Uri.EscapeDataString(targetName)}";

            QRCodeGenerator qrGenerator = new QRCodeGenerator();

            QRCodeData qrCodeData = qrGenerator.CreateQrCode(
                payloadUrl,
                QRCodeGenerator.ECCLevel.Q
            );

            PngByteQRCode qrCode = new PngByteQRCode(qrCodeData);

            byte[] qrCodeAsPngByteArr = qrCode.GetGraphic(20);

            using (MemoryStream ms = new MemoryStream(qrCodeAsPngByteArr))
            {
                BitmapImage image = new BitmapImage();

                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = ms;
                image.EndInit();

                QrCodeImage.Source = image;
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }


        private void ZoomIn_Click(object sender, RoutedEventArgs e)
        {
            // Maximum zoom is 3x (300%)
            if (MapScaleTransform.ScaleX < 3.0)
            {
                MapScaleTransform.ScaleX += 0.2;
                MapScaleTransform.ScaleY += 0.2;
            }
        }

        private void ZoomOut_Click(object sender, RoutedEventArgs e)
        {
            // Minimum zoom is 0.5x (50%)
            if (MapScaleTransform.ScaleX > 0.5)
            {
                MapScaleTransform.ScaleX -= 0.2;
                MapScaleTransform.ScaleY -= 0.2;
            }
        }


        // Click on the map -> prints the node position in MAP units (998 x 749 on the ground floor).
        // Because the canvas is inside a Viewbox, these numbers do not change when the window is resized.
        private void MapCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var position = e.GetPosition(MapCanvas);

            // Prints the exact X and Y to the Output window in Visual Studio
            System.Diagnostics.Debug.WriteLine($"Node -> X: {Math.Round(position.X)}, Y: {Math.Round(position.Y)}");

            // Also show a popup so you can see it immediately
            MessageBox.Show($"X: {Math.Round(position.X)}\nY: {Math.Round(position.Y)}");
        }
    }
}