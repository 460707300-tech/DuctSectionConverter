using System;
using System.Linq;
using System.Windows;
using DuctSectionConverter.Services;

namespace DuctSectionConverter.Views
{
    public partial class SettingsDialog : Window
    {
        public int[] ResultSizes { get; private set; }

        public SettingsDialog(int[] currentSizes)
        {
            InitializeComponent();
            SizesTextBox.Text = string.Join(", ", currentSizes);
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var text = SizesTextBox.Text;
            var sizes = text.Split(new[] { ',', '，', ' ', '\n', '\r', '\t' })
                .Select(s => s.Trim())
                .Where(s => !string.IsNullOrEmpty(s))
                .Select(s => int.TryParse(s, out var n) ? n : 0)
                .Where(n => n > 0)
                .Distinct()
                .OrderBy(n => n)
                .ToArray();

            if (sizes.Length == 0)
            {
                MessageBox.Show("请输入有效的尺寸数据。", "提示",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            StorageService.SaveSizes(sizes);
            ResultSizes = sizes;
            DialogResult = true;
            Close();
        }

        private void ResetDefault_Click(object sender, RoutedEventArgs e)
        {
            var defaults = DuctConversionService.DefaultSizes;
            StorageService.SaveSizes(defaults);
            SizesTextBox.Text = string.Join(", ", defaults);
            ResultSizes = defaults;
            DialogResult = true;
            Close();
        }
    }
}
