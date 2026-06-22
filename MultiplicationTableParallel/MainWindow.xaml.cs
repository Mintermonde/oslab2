using Microsoft.Win32;
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace MultiplicationTableParallel
{
    public partial class MainWindow : Window
    {
        private string _generatedContent = string.Empty;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void btnGenerate_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(txtStart.Text, out int start) ||
                !int.TryParse(txtEnd.Text, out int end))
            {
                MessageBox.Show("Пожалуйста, введите корректные целые числа!",
                                "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (start > end)
            {
                MessageBox.Show("Начало диапазона не может быть больше конца!",
                                "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (start < 1 || end > 1000)
            {
                MessageBox.Show("Диапазон должен быть от 1 до 1000!",
                                "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            GenerateTable(start, end);
        }

        private void GenerateTable(int start, int end)
        {
            btnGenerate.IsEnabled = false;
            btnSaveToFile.IsEnabled = false;
            progressBar.Visibility = Visibility.Visible;
            txtStatus.Text = "Генерация таблицы умножения...";
            txtStatus.Foreground = new SolidColorBrush(Colors.Orange);
            txtResult.Text = "";
            _generatedContent = "";

            Task.Run(() =>
            {
                var results = new ConcurrentBag<(int number, string lines)>();
                int totalNumbers = end - start + 1;
                int processedCount = 0;

                Parallel.For(start, end + 1, number =>
                {
                    string lines = GenerateMultiplicationLines(number);
                    results.Add((number, lines));

                    System.Threading.Interlocked.Increment(ref processedCount);
                    int progress = (int)((double)processedCount / totalNumbers * 100);

                    Dispatcher.Invoke(() =>
                    {
                        progressBar.Value = progress;
                        txtStatus.Text = $"Обработано {processedCount} из {totalNumbers} чисел...";
                    });
                });

                var sortedResults = results.OrderBy(r => r.number).ToList();

                StringBuilder sb = new StringBuilder();
                foreach (var item in sortedResults)
                {
                    sb.AppendLine(item.lines);
                    sb.AppendLine();
                }

                _generatedContent = sb.ToString().TrimEnd();

                Dispatcher.Invoke(() =>
                {
                    txtResult.Text = _generatedContent;
                    txtStatus.Text = $"Готово! Сгенерировано таблиц для чисел {start}-{end}.";
                    txtStatus.Foreground = new SolidColorBrush(Colors.LightGreen);
                    progressBar.Visibility = Visibility.Collapsed;
                    btnGenerate.IsEnabled = true;
                    btnSaveToFile.IsEnabled = true;
                });
            });
        }

        private string GenerateMultiplicationLines(int number)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 1; i <= 10; i++)
            {
                sb.AppendLine($"{number}*{i} = {number * i}");
            }
            return sb.ToString().TrimEnd();
        }

        private void btnSaveToFile_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_generatedContent))
            {
                MessageBox.Show("Сначала сгенерируйте таблицу умножения!",
                                "Нет данных", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            SaveFileDialog saveDialog = new SaveFileDialog
            {
                Filter = "Текстовые файлы (*.txt)|*.txt|Все файлы (*.*)|*.*",
                FileName = $"MultiplicationTable_{txtStart.Text}_{txtEnd.Text}.txt",
                Title = "Сохранить таблицу умножения"
            };

            if (saveDialog.ShowDialog() == true)
            {
                try
                {
                    File.WriteAllText(saveDialog.FileName, _generatedContent);
                    txtStatus.Text = $"Файл сохранен: {saveDialog.FileName}";
                    txtStatus.Foreground = new SolidColorBrush(Colors.LightGreen);
                    MessageBox.Show($"Таблица умножения успешно сохранена в файл:\n{saveDialog.FileName}",
                                    "Сохранение завершено", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при сохранении файла:\n{ex.Message}",
                                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}
