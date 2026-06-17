using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using DuctSectionConverter.Models;
using DuctSectionConverter.Services;

namespace DuctSectionConverter.Views
{
    public partial class MainWindow : Window
    {
        private readonly Document _doc;
        private readonly ElementId _ductId;
        private readonly int _originalWidth;
        private readonly int _originalHeight;
        private readonly double _originalArea;
        private int[] _currentSizes;
        private bool _suppressEditEvent;

        public MainWindow(UIApplication uiApp, ElementId ductId, int width, int height)
        {
            InitializeComponent();

            _doc = uiApp.ActiveUIDocument.Document;
            _ductId = ductId;
            _originalWidth = width;
            _originalHeight = height;
            _originalArea = (double)width * height;

            var helper = new WindowInteropHelper(this);
            helper.Owner = uiApp.MainWindowHandle;

            _currentSizes = StorageService.LoadSizes();

            var areaText = _originalArea >= 1000000
                ? $"{(double)_originalArea / 1000000:F4} m²"
                : $"{_originalArea:F0} mm²";
            CurrentSizeLabel.Text = $"当前: {_originalWidth} × {_originalHeight} mm";
            CurrentAreaLabel.Text = $"截面积: {areaText}";

            // 编辑面板初始值
            EditWidth.Text = _originalWidth.ToString();
            UpdateEditHeight();
            RefreshResults();
        }

        private void RefreshResults()
        {
            var results = DuctConversionService.FindConversions(
                _originalWidth, _originalHeight, _currentSizes);

            ResultsList.ItemsSource = new ObservableCollection<ConversionResult>(results);
        }

        // ── 编辑面板 ──

        private void EditWidth_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_suppressEditEvent) return;
            UpdateEditHeight();
        }

        private void EditHeight_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_suppressEditEvent) return;
            UpdateEditWidth();
        }

        private void UpdateEditHeight()
        {
            if (!int.TryParse(EditWidth.Text, out int w) || w <= 0)
            {
                EditResult.Text = "";
                return;
            }
            int h = DuctConversionService.CalcOtherSide(_originalArea, w);
            if (h <= 0) { EditResult.Text = ""; return; }

            _suppressEditEvent = true;
            EditHeight.Text = h.ToString();
            _suppressEditEvent = false;

            UpdateEditResult(w, h);
        }

        private void UpdateEditWidth()
        {
            if (!int.TryParse(EditHeight.Text, out int h) || h <= 0)
            {
                EditResult.Text = "";
                return;
            }
            int w = DuctConversionService.CalcOtherSide(_originalArea, h);
            if (w <= 0) { EditResult.Text = ""; return; }

            _suppressEditEvent = true;
            EditWidth.Text = w.ToString();
            _suppressEditEvent = false;

            UpdateEditResult(w, h);
        }

        private void UpdateEditResult(int w, int h)
        {
            double newArea = (double)w * h;
            double diff = newArea - _originalArea;
            double diffPct = (diff / _originalArea) * 100;
            string sign = diff >= 0 ? "+" : "";
            EditResult.Text = $"→ {newArea:F0} mm² ({sign}{diffPct:F1}%)";
        }

        private void EditApply_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(EditWidth.Text, out int w) || w <= 0) return;
            if (!int.TryParse(EditHeight.Text, out int h) || h <= 0) return;

            ApplySize(w, h);
        }

        // ── 列表 ──

        private void Apply_Click(object sender, RoutedEventArgs e)
        {
            var result = ((FrameworkElement)sender).DataContext as ConversionResult;
            if (result == null) return;
            ApplySize(result.Width, result.Height);
        }

        private void ResultsList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // 找到被点击的行
            var item = (e.OriginalSource as DependencyObject)?.FindParent<ListViewItem>();
            if (item == null) return;

            var result = item.Content as ConversionResult;
            if (result == null) return;

            // 编辑面板宽度填入该行宽度，高度自动反算
            _suppressEditEvent = true;
            EditWidth.Text = result.Width.ToString();
            _suppressEditEvent = false;
            UpdateEditHeight();
        }

        // ── 应用尺寸 ──

        private void ApplySize(int width, int height)
        {
            var duct = _doc.GetElement(_ductId);
            if (duct == null)
            {
                MessageBox.Show("风管已被删除。", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            using (var t = new Transaction(_doc, "风管等截面转换"))
            {
                t.Start();

                var widthParam = duct.get_Parameter(BuiltInParameter.RBS_CURVE_WIDTH_PARAM);
                var heightParam = duct.get_Parameter(BuiltInParameter.RBS_CURVE_HEIGHT_PARAM);

                if (widthParam != null && !widthParam.IsReadOnly)
                    widthParam.Set(UnitUtils.ConvertToInternalUnits(width, UnitTypeId.Millimeters));

                if (heightParam != null && !heightParam.IsReadOnly)
                    heightParam.Set(UnitUtils.ConvertToInternalUnits(height, UnitTypeId.Millimeters));

                t.Commit();
            }

            DialogResult = true;
            Close();
        }

        // ── 设置 ──

        private void Settings_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SettingsDialog(_currentSizes) { Owner = this };
            if (dialog.ShowDialog() == true && dialog.ResultSizes != null)
            {
                _currentSizes = dialog.ResultSizes;
                RefreshResults();
            }
        }
    }

    // 辅助：沿可视化树向上查找
    internal static class VisualTreeHelperEx
    {
        public static T FindParent<T>(this DependencyObject child) where T : DependencyObject
        {
            var parent = System.Windows.Media.VisualTreeHelper.GetParent(child);
            while (parent != null && !(parent is T))
                parent = System.Windows.Media.VisualTreeHelper.GetParent(parent);
            return parent as T;
        }
    }
}
