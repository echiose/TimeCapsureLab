using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Microsoft.Win32;
using TimeCapsuleLab.Services;
using TimeCapsuleLab.Models;
using System.IO;
using System.Text.Json;
using System.Linq;

namespace TimeCapsuleLab
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private Puzzle? _loadedPuzzle;
        private SolverController? _solverController;
        private SolverState? _loadedCheckpointState; // checkpoint.json state; for operations restore 
        private List<BenchmarkResult> _benchmarkResults = new();
        private List<BenchmarkStatistics> _benchmarkStatistics = new();
        private List<ExperimentResult> _experimentResults = new();
        public MainWindow()
        {
            InitializeComponent();
        }

        private void UpdateControlStatus(
            string status,
            int completedSteps,
            int totalSteps,
            double elapsedMilliseconds)
        {
            ControlStatusText.Text = status;

            ControlStepsText.Text =
                $"{completedSteps} / {totalSteps}";

            ControlElapsedText.Text =
                $"{elapsedMilliseconds:F2} ms";
        }

        private async void CreateCapsuleButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            string message = MessageTextBox.Text;

            if (!int.TryParse(OperationsTextBox.Text, out int t)
                || t < 1)
            {
                MessageBox.Show(
                    "Enter a valid number of operations (t >= 1).",
                    "Invalid input",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );

                return;
            }

            if (string.IsNullOrWhiteSpace(message))
            {
                MessageBox.Show(
                    "Please enter a secret message.",
                    "Invalid input",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );

                return;
            }

            SaveFileDialog saveDialog = new SaveFileDialog
            {
                Title = "Save Time-Lock Puzzle",
                FileName = "puzzle.json",
                DefaultExt = ".json",
                Filter = "JSON files (*.json)|*.json"
            };

            if (saveDialog.ShowDialog() != true)
                return;

            try
            {
                CreateCapsuleButton.IsEnabled = false;
                CreateCapsuleButton.Content = "Creating...";


                PuzzleCreationResult result =
                    await PuzzleService.CreatePuzzleWithMetricsAsync(
                        message,
                        t
                    );

                var puzzle = result.Puzzle;

                KeygenTimeText.Text =
                    $"Key Generation Time: {result.KeyGenerationTimeMs:F2} ms";

                CreationTimeText.Text =
                    $"Capsule Creation Time: {result.CreationTimeMs:F2} ms";


                await PuzzleService.SavePuzzleAsync(
                    puzzle,
                    saveDialog.FileName
                );

                MessageBox.Show(
                    "Time-Lock Capsule created successfully!",
                    "Success",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to create capsule: {ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
            finally
            {
                CreateCapsuleButton.IsEnabled = true;
                CreateCapsuleButton.Content = "Create Capsule";
            }
        }

        private async void LoadPuzzleButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            OpenFileDialog openDialog = new OpenFileDialog
            {
                Title = "Open Time-Lock Puzzle",
                Filter = "JSON files (*.json)|*.json"
            };

            if (openDialog.ShowDialog() != true)
                return;

            _loadedCheckpointState = null;
            LoadCheckpointButton.IsEnabled = false;

            _loadedPuzzle = null;
            StartSolveButton.IsEnabled = false;

            try
            {
                string json = await File.ReadAllTextAsync(
                    openDialog.FileName
                );

                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy =
                        JsonNamingPolicy.SnakeCaseLower
                };

                Puzzle puzzle = JsonSerializer.Deserialize<Puzzle>(
                    json, options
                ) ?? throw new InvalidDataException(
                    "Puzzle file is empty or invalid."
                );

                _loadedPuzzle = puzzle;
                LoadCheckpointButton.IsEnabled = true;

                LoadedPuzzleText.Text =
                    $"Loaded: {System.IO.Path.GetFileName(openDialog.FileName)} " +
                    $"| Operations: {puzzle.T}";

                SolveProgressBar.Value = 0;
                SolveStatusText.Text = "Ready to solve";

                StartSolveButton.IsEnabled = true;
            }
            catch (Exception ex)
            {
                LoadedPuzzleText.Text = "No puzzle loaded";

                MessageBox.Show(
                    ex.Message,
                    "Loading error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }

        private async void StartSolveButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_loadedPuzzle == null)
                return;

            try
            {
                StartSolveButton.IsEnabled = false;
                LoadPuzzleButton.IsEnabled = false;


                int initialSteps =
                    _loadedCheckpointState?.CompletedSteps ?? 0;

                double initialPercentage =
                    (double)initialSteps / _loadedPuzzle.T * 100;

                SolveProgressBar.Value = initialPercentage;

                SolveStatusText.Text =
                    $"Solving puzzle... {initialPercentage:F2}%";

                CompletedStepsText.Text =
                    $"Completed: {initialSteps} / {_loadedPuzzle.T}";

                UpdateControlStatus(
                    "Running",
                    initialSteps,
                    _loadedPuzzle.T,
                    0
                );

                ElapsedTimeText.Text = "Elapsed time: 0 ms";
                SolveSpeedText.Text = "Speed: 0 squarings/s";

                // Receive progress updates on the WPF UI thread.
                var progress = new Progress<SolveProgress>(report =>
                {
                    SolveProgressBar.Value = report.Percentage;

                    SolveStatusText.Text =
                        $"Progress: {report.Percentage:F2}%";

                    CompletedStepsText.Text =
                        $"Completed: {report.CompletedSteps} / " +
                        $"{report.TotalSteps}";

                    ElapsedTimeText.Text =
                        $"Elapsed time: {report.ElapsedMilliseconds:F2} ms";

                    SolveSpeedText.Text =
                        $"Speed: {report.SquaringsPerSecond:F2} " +
                        "squarings/s";


                    if (_solverController != null)
                    {
                        SolverState state =
                            _solverController.GetStateSnapshot();

                        string status = state.IsPaused
                            ? "Paused"
                            : "Running";

                        UpdateControlStatus(
                            status,
                            state.CompletedSteps,
                            state.TotalSteps,
                            _solverController.ElapsedMilliseconds
                        );
                    }


                });


                _solverController = new SolverController();

                PauseSolveButton.IsEnabled = true;
                ResumeSolveButton.IsEnabled = false;
                DecryptStatusText.Text = "Decrypt OK: N/A";
                string message =
                    await PuzzleSolverService.SolvePuzzleAsync(
                        _loadedPuzzle,
                        progress,
                        _solverController,
                        _loadedCheckpointState
                    );
                DecryptStatusText.Text = "Decrypt OK: True";

                SolveProgressBar.Value = 100;
                SolveStatusText.Text = "Progress: 100%";

                _loadedCheckpointState = null;

                SolverState completedState =
                    _solverController!.GetStateSnapshot();

                UpdateControlStatus(
                    "Completed",
                    completedState.CompletedSteps,
                    completedState.TotalSteps,
                    _solverController.ElapsedMilliseconds
                );

                MessageBox.Show(
                    message,
                    "Decrypted Message",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );
            }
            catch (Exception ex)
            {
                SolveStatusText.Text = "Solving failed";

                MessageBox.Show(
                    ex.Message,
                    "Decryption error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
                DecryptStatusText.Text = "Decrypt OK: False";

                SolverState? failedState =
                    _solverController?.GetStateSnapshot();

                UpdateControlStatus(
                    "Failed",
                    failedState?.CompletedSteps ?? 0,
                    failedState?.TotalSteps ?? 0,
                    _solverController?.ElapsedMilliseconds ?? 0
                );

            }
            finally
            {
                StartSolveButton.IsEnabled = true;
                LoadPuzzleButton.IsEnabled = true;

                PauseSolveButton.IsEnabled = false;
                ResumeSolveButton.IsEnabled = false;

                SaveCheckpointButton.IsEnabled = false;

                _solverController?.Dispose();
                _solverController = null;

            }
        }

        private async void PauseSolveButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_solverController == null)
                return;

            PauseSolveButton.IsEnabled = false;
            SaveCheckpointButton.IsEnabled = true;
            SolveStatusText.Text = "Pausing...";

            try
            {
                await _solverController.PauseAsync();

                SolverState state =
                    _solverController.GetStateSnapshot();

                if (!state.IsPaused)
                    return;

                UpdateControlStatus(
                    "Paused",
                    state.CompletedSteps,
                    state.TotalSteps,
                    _solverController.ElapsedMilliseconds
                );

                SolveStatusText.Text =
                    $"Paused at {state.CompletedSteps} / " +
                    $"{state.TotalSteps} operations";

                ResumeSolveButton.IsEnabled = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Pause error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void ResumeSolveButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_solverController == null)
                return;

            _solverController.Resume();

            SolverState state = _solverController.GetStateSnapshot();

            UpdateControlStatus(
                "Running",
                state.CompletedSteps,
                state.TotalSteps,
                _solverController.ElapsedMilliseconds
            );

            PauseSolveButton.IsEnabled = true;
            ResumeSolveButton.IsEnabled = false;
            SaveCheckpointButton.IsEnabled = false;

            SolveStatusText.Text = "Solving puzzle...";
        }

        private async void SaveCheckpointButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_loadedPuzzle == null || _solverController == null)
                return;

            SolverState state =
                _solverController.GetStateSnapshot();

            if (!state.IsPaused)
            {
                MessageBox.Show(
                    "Pause the solver before saving a checkpoint.",
                    "Checkpoint",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );

                return;
            }

            SaveFileDialog saveDialog = new SaveFileDialog
            {
                Title = "Save Solver Checkpoint",
                FileName = "checkpoint.json",
                DefaultExt = ".json",
                Filter = "JSON files (*.json)|*.json"
            };

            if (saveDialog.ShowDialog() != true)
                return;

            try
            {
                SaveCheckpointButton.IsEnabled = false;

                await CheckpointService.SaveCheckpointAsync(
                    _loadedPuzzle,
                    state,
                    saveDialog.FileName
                );

                MessageBox.Show(
                    "Checkpoint saved successfully!",
                    "Success",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Checkpoint error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
            finally
            {
                SaveCheckpointButton.IsEnabled =
                    _solverController?.GetStateSnapshot().IsPaused == true;
            }
        }

        private async void LoadCheckpointButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_loadedPuzzle == null)
                return;

            OpenFileDialog openDialog = new OpenFileDialog
            {
                Title = "Load Solver Checkpoint",
                Filter = "JSON files (*.json)|*.json"
            };

            if (openDialog.ShowDialog() != true)
                return;

            try
            {
                _loadedCheckpointState =
                    await CheckpointService.LoadCheckpointAsync(
                        _loadedPuzzle,
                        openDialog.FileName
                    );

                SolverState state = _loadedCheckpointState;

                double percentage =
                    (double)state.CompletedSteps /
                    state.TotalSteps * 100;

                SolveProgressBar.Value = percentage;

                SolveStatusText.Text =
                    $"Checkpoint loaded: {percentage:F2}%";

                CompletedStepsText.Text =
                    $"Completed: {state.CompletedSteps} / " +
                    $"{state.TotalSteps}";

                ElapsedTimeText.Text =
                    "Elapsed time: N/A (new session)";

                SolveSpeedText.Text =
                    "Speed: N/A";

                StartSolveButton.IsEnabled = true;

                MessageBox.Show(
                    "Checkpoint loaded successfully! " +
                    "Click Start to continue solving.",
                    "Checkpoint",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );
            }
            catch (Exception ex)
            {
                _loadedCheckpointState = null;

                MessageBox.Show(
                    ex.Message,
                    "Checkpoint error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }

        private async void RunBenchmarkButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_loadedPuzzle == null)
            {
                MessageBox.Show(
                    "Please load a puzzle first.",
                    "Benchmark",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );

                return;
            }

            try
            {
                RunBenchmarkButton.IsEnabled = false;
                ExportCsvButton.IsEnabled = false;

                BenchmarkStatusText.Text =
                    "Running benchmark...";
                ExportChartsButton.IsEnabled = false;
                _benchmarkResults.Clear();
                BenchmarkDataGrid.ItemsSource = null;

                _benchmarkStatistics.Clear();
                BenchmarkStatisticsDataGrid.ItemsSource = null;
                ExecutionTimeChart.Children.Clear();
                SpeedChart.Children.Clear();
                DeviationChart.Children.Clear();

                // Perform 25 measurements.
                _benchmarkResults =
                    await BenchmarkService.RunAsync(_loadedPuzzle);

                // Display results in the DataGrid.
                BenchmarkDataGrid.ItemsSource = _benchmarkResults;

                _benchmarkStatistics = BenchmarkStatisticsService.Calculate(_benchmarkResults);

                BenchmarkStatisticsDataGrid.ItemsSource = _benchmarkStatistics;

                DrawExecutionTimeChart();
                DrawSpeedChart();
                DrawDeviationChart();

                ExportChartsButton.IsEnabled = true;

                ExportCsvButton.IsEnabled = _benchmarkResults.Count > 0;

                BenchmarkStatusText.Text =
                    $"Benchmark completed: {_benchmarkResults.Count} measurements";

                MessageBox.Show(
                    "Benchmark completed successfully!",
                    "Success",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );
            }
            catch (Exception ex)
            {
                BenchmarkStatusText.Text = "Benchmark failed";

                MessageBox.Show(
                    ex.Message,
                    "Benchmark error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
            finally
            {
                RunBenchmarkButton.IsEnabled = true;
                
            }
        }
        private async void ExportCsvButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_benchmarkResults.Count == 0)
            {
                MessageBox.Show(
                    "No benchmark results available.",
                    "Export CSV",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );

                return;
            }

            SaveFileDialog saveDialog = new SaveFileDialog
            {
                Title = "Export Benchmark Results",
                FileName = "timelock_results.csv",
                DefaultExt = ".csv",
                Filter = "CSV files (*.csv)|*.csv"
            };

            if (saveDialog.ShowDialog() != true)
                return;

            try
            {
                ExportCsvButton.IsEnabled = false;

                await CsvExportService.ExportBenchmarkAsync(
                    _benchmarkResults,
                    saveDialog.FileName
                );

                MessageBox.Show(
                    "Benchmark results exported successfully!",
                    "Export completed",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Export error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
            finally
            {
                ExportCsvButton.IsEnabled =
                    _benchmarkResults.Count > 0;
            }
        }
        private void DrawExecutionTimeChart()
        {
            ExecutionTimeChart.Children.Clear();

            if (_benchmarkStatistics.Count == 0)
                return;

            const double width = 850;
            const double height = 350;
            const double left = 75;
            const double right = 35;
            const double top = 35;
            const double bottom = 65;

            double plotWidth = width - left - right;
            double plotHeight = height - top - bottom;

            var data = _benchmarkStatistics
                .OrderBy(x => x.T)
                .ToList();

            double maxT = data.Max(x => x.T);
            double maxTime = data.Max(x => x.MeanTimeMs) * 1.1;

            if (maxT <= 0 || maxTime <= 0)
                return;

            // Draw axes.
            var xAxis = new System.Windows.Shapes.Line
            {
                X1 = left,
                Y1 = height - bottom,
                X2 = width - right,
                Y2 = height - bottom,
                Stroke = Brushes.Black,
                StrokeThickness = 2
            };

            var yAxis = new System.Windows.Shapes.Line
            {
                X1 = left,
                Y1 = top,
                X2 = left,
                Y2 = height - bottom,
                Stroke = Brushes.Black,
                StrokeThickness = 2
            };

            ExecutionTimeChart.Children.Add(xAxis);
            ExecutionTimeChart.Children.Add(yAxis);

            // Build the chart line.
            Polyline line = new Polyline
            {
                Stroke = Brushes.SteelBlue,
                StrokeThickness = 3
            };

            foreach (var item in data)
            {
                double x = left + (item.T / maxT) * plotWidth;

                double y = height - bottom -
                           (item.MeanTimeMs / maxTime) * plotHeight;

                line.Points.Add(new System.Windows.Point(x, y));

                Ellipse point = new Ellipse
                {
                    Width = 8,
                    Height = 8,
                    Fill = Brushes.SteelBlue
                };

                Canvas.SetLeft(point, x - 4);
                Canvas.SetTop(point, y - 4);
                ExecutionTimeChart.Children.Add(point);

                TextBlock xLabel = new TextBlock
                {
                    Text = item.T.ToString(),
                    FontSize = 11
                };

                Canvas.SetLeft(xLabel, x - 17);
                Canvas.SetTop(xLabel, height - bottom + 12);
                ExecutionTimeChart.Children.Add(xLabel);
            }

            ExecutionTimeChart.Children.Add(line);

            // Y-axis labels and horizontal grid lines.
            for (int i = 0; i <= 5; i++)
            {
                double value = maxTime * i / 5;
                double y = height - bottom - plotHeight * i / 5;

                var gridLine = new System.Windows.Shapes.Line
                {
                    X1 = left,
                    X2 = width - right,
                    Y1 = y,
                    Y2 = y,
                    Stroke = Brushes.LightGray,
                    StrokeThickness = 1
                };

                ExecutionTimeChart.Children.Add(gridLine);

                TextBlock label = new TextBlock
                {
                    Text = value.ToString("F0"),
                    FontSize = 11
                };

                Canvas.SetLeft(label, 25);
                Canvas.SetTop(label, y - 8);
                ExecutionTimeChart.Children.Add(label);
            }

            // Axis titles.
            TextBlock xTitle = new TextBlock
            {
                Text = "Number of operations (t)",
                FontWeight = FontWeights.Bold
            };

            Canvas.SetLeft(xTitle, width / 2 - 85);
            Canvas.SetTop(xTitle, height - 23);
            ExecutionTimeChart.Children.Add(xTitle);

            TextBlock yTitle = new TextBlock
            {
                Text = "Time (ms)",
                FontWeight = FontWeights.Bold
            };

            Canvas.SetLeft(yTitle, 8);
            Canvas.SetTop(yTitle, 8);
            ExecutionTimeChart.Children.Add(yTitle);
        }

        private void DrawSpeedChart()
        {
            SpeedChart.Children.Clear();

            if (_benchmarkStatistics.Count == 0)
                return;

            const double width = 850;
            const double height = 350;
            const double left = 75;
            const double right = 35;
            const double top = 35;
            const double bottom = 65;

            double plotWidth = width - left - right;
            double plotHeight = height - top - bottom;

            var data = _benchmarkStatistics
                .OrderBy(x => x.T)
                .ToList();

            double maxT = data.Max(x => x.T);
            double maxSpeed = data.Max(x => x.AverageSpeed) * 1.1;

            if (maxT <= 0 || maxSpeed <= 0)
                return;

            // Draw axes.
            SpeedChart.Children.Add(new System.Windows.Shapes.Line
            {
                X1 = left,
                Y1 = height - bottom,
                X2 = width - right,
                Y2 = height - bottom,
                Stroke = Brushes.Black,
                StrokeThickness = 2
            });

            SpeedChart.Children.Add(new System.Windows.Shapes.Line
            {
                X1 = left,
                Y1 = top,
                X2 = left,
                Y2 = height - bottom,
                Stroke = Brushes.Black,
                StrokeThickness = 2
            });

            Polyline line = new Polyline
            {
                Stroke = Brushes.ForestGreen,
                StrokeThickness = 3
            };

            foreach (var item in data)
            {
                double x = left + (item.T / maxT) * plotWidth;
                double y = height - bottom -
                           (item.AverageSpeed / maxSpeed) * plotHeight;

                line.Points.Add(new System.Windows.Point(x, y));

                Ellipse point = new Ellipse
                {
                    Width = 8,
                    Height = 8,
                    Fill = Brushes.ForestGreen
                };

                Canvas.SetLeft(point, x - 4);
                Canvas.SetTop(point, y - 4);

                SpeedChart.Children.Add(point);

                TextBlock label = new TextBlock
                {
                    Text = item.T.ToString(),
                    FontSize = 11
                };

                Canvas.SetLeft(label, x - 17);
                Canvas.SetTop(label, height - bottom + 12);

                SpeedChart.Children.Add(label);
            }

            SpeedChart.Children.Add(line);

            // Grid lines and Y-axis labels.
            for (int i = 0; i <= 5; i++)
            {
                double value = maxSpeed * i / 5;
                double y = height - bottom - plotHeight * i / 5;

                SpeedChart.Children.Add(new System.Windows.Shapes.Line
                {
                    X1 = left,
                    X2 = width - right,
                    Y1 = y,
                    Y2 = y,
                    Stroke = Brushes.LightGray,
                    StrokeThickness = 1
                });

                TextBlock label = new TextBlock
                {
                    Text = value.ToString("F0"),
                    FontSize = 11
                };

                Canvas.SetLeft(label, 15);
                Canvas.SetTop(label, y - 8);
                SpeedChart.Children.Add(label);
            }

            TextBlock xTitle = new TextBlock
            {
                Text = "Number of operations (t)",
                FontWeight = FontWeights.Bold
            };

            Canvas.SetLeft(xTitle, width / 2 - 85);
            Canvas.SetTop(xTitle, height - 23);
            SpeedChart.Children.Add(xTitle);

            TextBlock yTitle = new TextBlock
            {
                Text = "Squarings/s",
                FontWeight = FontWeights.Bold
            };

            Canvas.SetLeft(yTitle, 8);
            Canvas.SetTop(yTitle, 8);
            SpeedChart.Children.Add(yTitle);
        }

        private void DrawDeviationChart()
        {
            DeviationChart.Children.Clear();

            if (_benchmarkStatistics.Count == 0)
                return;

            const double width = 850;
            const double height = 350;
            const double left = 75;
            const double right = 35;
            const double top = 35;
            const double bottom = 65;

            double plotWidth = width - left - right;
            double plotHeight = height - top - bottom;

            var data = _benchmarkStatistics
                .OrderBy(x => x.T)
                .ToList();

            double maxT = data.Max(x => x.T);
            double maxDeviation =
                data.Max(x => x.StandardDeviationMs) * 1.1;

            if (maxT <= 0)
                return;

            if (maxDeviation <= 0)
                maxDeviation = 1;

            // Draw axes.
            DeviationChart.Children.Add(new Line
            {
                X1 = left,
                Y1 = height - bottom,
                X2 = width - right,
                Y2 = height - bottom,
                Stroke = Brushes.Black,
                StrokeThickness = 2
            });

            DeviationChart.Children.Add(new Line
            {
                X1 = left,
                Y1 = top,
                X2 = left,
                Y2 = height - bottom,
                Stroke = Brushes.Black,
                StrokeThickness = 2
            });

            Polyline line = new Polyline
            {
                Stroke = Brushes.DarkOrange,
                StrokeThickness = 3
            };

            foreach (var item in data)
            {
                double x = left +
                    (item.T / maxT) * plotWidth;

                double y = height - bottom -
                    (item.StandardDeviationMs / maxDeviation)
                    * plotHeight;

                line.Points.Add(new System.Windows.Point(x, y));

                Ellipse point = new Ellipse
                {
                    Width = 8,
                    Height = 8,
                    Fill = Brushes.DarkOrange
                };

                Canvas.SetLeft(point, x - 4);
                Canvas.SetTop(point, y - 4);
                DeviationChart.Children.Add(point);

                TextBlock label = new TextBlock
                {
                    Text = item.T.ToString(),
                    FontSize = 11
                };

                Canvas.SetLeft(label, x - 17);
                Canvas.SetTop(label, height - bottom + 12);
                DeviationChart.Children.Add(label);
            }

            DeviationChart.Children.Add(line);

            // Y-axis grid lines and labels.
            for (int i = 0; i <= 5; i++)
            {
                double value = maxDeviation * i / 5;
                double y = height - bottom -
                    plotHeight * i / 5;

                DeviationChart.Children.Add(new Line
                {
                    X1 = left,
                    X2 = width - right,
                    Y1 = y,
                    Y2 = y,
                    Stroke = Brushes.LightGray,
                    StrokeThickness = 1
                });

                TextBlock label = new TextBlock
                {
                    Text = value.ToString("F2"),
                    FontSize = 11
                };

                Canvas.SetLeft(label, 25);
                Canvas.SetTop(label, y - 8);
                DeviationChart.Children.Add(label);
            }

            TextBlock xTitle = new TextBlock
            {
                Text = "Number of operations (t)",
                FontWeight = FontWeights.Bold
            };

            Canvas.SetLeft(xTitle, width / 2 - 85);
            Canvas.SetTop(xTitle, height - 23);
            DeviationChart.Children.Add(xTitle);

            TextBlock yTitle = new TextBlock
            {
                Text = "Std. Dev. (ms)",
                FontWeight = FontWeights.Bold
            };

            Canvas.SetLeft(yTitle, 8);
            Canvas.SetTop(yTitle, 8);
            DeviationChart.Children.Add(yTitle);
        }

        private void ExportChartsButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_benchmarkStatistics.Count == 0)
                return;

            using System.Windows.Forms.FolderBrowserDialog dialog =
                new System.Windows.Forms.FolderBrowserDialog
                {
                    Description = "Select folder for chart export",
                    UseDescriptionForTitle = true
                };

            if (dialog.ShowDialog() !=
                System.Windows.Forms.DialogResult.OK)
                return;

            try
            {
                string folder = dialog.SelectedPath;

                ChartExportService.ExportToPng(
                    ExecutionTimeChart,
                    System.IO.Path.Combine(
                        folder, "execution_time.png")
                );

                ChartExportService.ExportToPng(
                    SpeedChart,
                    System.IO.Path.Combine(
                        folder, "computational_speed.png")
                );

                ChartExportService.ExportToPng(
                    DeviationChart,
                    System.IO.Path.Combine(
                        folder, "performance_variability.png")
                );

                MessageBox.Show(
                    "All charts exported successfully!",
                    "Export completed",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Chart export error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }


        private async void RunFullExperimentButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            // Use fixed test data for the first experiment.
            const string message = "Full experiment test";
            const int t = 5000;

            try
            {
                RunFullExperimentButton.IsEnabled = false;
                RunBenchmarkButton.IsEnabled = false;

                BenchmarkStatusText.Text =
                    "Running full experiment...";

                ExperimentResult result =
                    await ExperimentService.RunAsync(message, t);

                _experimentResults.Add(result);
                ExportFullCsvButton.IsEnabled = true;

                // Refresh the DataGrid.
                FullExperimentDataGrid.ItemsSource = null;
                FullExperimentDataGrid.ItemsSource = _experimentResults;

                BenchmarkStatusText.Text =
                    $"Full experiment completed. " +
                    $"Decrypt OK: {result.DecryptOk}";

                if (!result.DecryptOk)
                {
                    MessageBox.Show(
                        $"Decryption failed: {result.ErrorMessage}",
                        "Experiment failed",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning
                    );
                }
            }
            catch (Exception ex)
            {
                BenchmarkStatusText.Text =
                    "Full experiment failed";

                MessageBox.Show(
                    ex.Message,
                    "Experiment error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
            finally
            {
                RunFullExperimentButton.IsEnabled = true;
                RunBenchmarkButton.IsEnabled = true;
            }
        }

        private async void ExportFullCsvButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_experimentResults.Count == 0)
            {
                MessageBox.Show(
                    "No experiment results available.",
                    "Export",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
                return;
            }

            SaveFileDialog saveDialog = new SaveFileDialog
            {
                Title = "Export Full Experiment Results",
                FileName = "timelock_full_experiments.csv",
                DefaultExt = ".csv",
                Filter = "CSV files (*.csv)|*.csv"
            };

            if (saveDialog.ShowDialog() != true)
                return;

            try
            {
                ExportFullCsvButton.IsEnabled = false;

                await CsvExportService.ExportExperimentsAsync(
                    _experimentResults,
                    saveDialog.FileName
                );

                MessageBox.Show(
                    "Full experiment results exported successfully!",
                    "Success",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Export error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
            finally
            {
                ExportFullCsvButton.IsEnabled =
                    _experimentResults.Count > 0;
            }
        }


    }
}