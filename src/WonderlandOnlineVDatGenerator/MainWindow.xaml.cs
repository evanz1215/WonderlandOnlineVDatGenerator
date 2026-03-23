using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace WonderlandOnlineVDatGenerator
{
    public partial class MainWindow : Window
    {
        private string _versionString = "";
        private ServerProfile _selectedServer = VDatBuilder.DefaultServer;

        public MainWindow()
        {
            InitializeComponent();
            InitServerComboBox();
        }

        private void InitServerComboBox()
        {
            cboServer.ItemsSource = VDatBuilder.Servers.Select(s => $"{s.Label}  [{s.MagicString}]").ToList();
            cboServer.SelectedIndex = 0;
        }

        private void Server_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cboServer.SelectedIndex < 0) return;
            _selectedServer = VDatBuilder.Servers[cboServer.SelectedIndex];

            // 更新 UI 標題
            grpPreview.Header = $"{_selectedServer.OutputFileName} 預覽";
            btnGenerate.Content = $"產生 {_selectedServer.OutputFileName}";

            // 如果已有版本字串，重新產生預覽
            if (!string.IsNullOrEmpty(_versionString))
            {
                byte[] vdat = VDatBuilder.Build(_versionString, server: _selectedServer);
                txtPreview.Text = VDatBuilder.FormatPreview(vdat);
            }

            // 更新輸出路徑的檔名
            if (!string.IsNullOrEmpty(txtOutputPath.Text))
            {
                string? dir = Path.GetDirectoryName(txtOutputPath.Text);
                if (dir != null)
                    txtOutputPath.Text = Path.Combine(dir, _selectedServer.OutputFileName);
            }
        }

        // ── 選擇 Item.Dat ──
        private void BrowseItemDat_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "選擇 Item.Dat",
                Filter = "Dat 檔案 (*.Dat)|*.Dat;*.dat|所有檔案 (*.*)|*.*",
                FileName = "Item.Dat"
            };
            if (dlg.ShowDialog() == true)
            {
                txtItemDatPath.Text = dlg.FileName;
                AnalyzeItemDat(dlg.FileName);
            }
        }

        // ── 選擇輸出路徑 ──
        private void BrowseOutput_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Title = "儲存 V_tw.Dat",
                Filter = "Dat 檔案 (*.Dat)|*.Dat",
                FileName = "V_tw.Dat"
            };
            if (dlg.ShowDialog() == true)
                txtOutputPath.Text = dlg.FileName;
        }

        // ── 分析 Item.Dat ──
        private void AnalyzeItemDat(string path)
        {
            btnGenerate.IsEnabled = false;

            if (!File.Exists(path))
            {
                SetStatus("檔案不存在", false);
                return;
            }

            try
            {
                var fi = new FileInfo(path);
                int itemCount = VDatBuilder.GetItemCount(fi.Length);
                _versionString = fi.Length.ToString();

                lblFileSize.Text = $"{fi.Length:N0} bytes";
                lblItemCount.Text = itemCount >= 0 ? $"{itemCount:N0} 筆" : "N/A";
                lblVersion.Text = _versionString;

                if (itemCount < 0)
                {
                    long remainder = fi.Length % VDatBuilder.ItemRecordSize;
                    SetStatus($"警告：檔案大小無法整除 {VDatBuilder.ItemRecordSize}（餘 {remainder} bytes），可能不是標準 Item.Dat", false);
                }
                else
                {
                    SetStatus($"分析完成：{itemCount} 筆物品記錄", true);
                    btnGenerate.IsEnabled = true;
                }

                // 預覽
                byte[] vdat = VDatBuilder.Build(_versionString, server: _selectedServer);
                txtPreview.Text = VDatBuilder.FormatPreview(vdat);

                // 自動設定輸出路徑
                if (string.IsNullOrEmpty(txtOutputPath.Text))
                {
                    string? dir = Path.GetDirectoryName(path);
                    if (dir != null)
                        txtOutputPath.Text = Path.Combine(dir, _selectedServer.OutputFileName);
                }
            }
            catch (Exception ex)
            {
                SetStatus($"讀取失敗：{ex.Message}", false);
            }
        }

        // ── 產生 V_tw.Dat ──
        private void Generate_Click(object sender, RoutedEventArgs e)
        {
            string outputPath = txtOutputPath.Text.Trim();
            if (string.IsNullOrEmpty(outputPath))
            {
                MessageBox.Show("請先設定輸出路徑", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // 備份現有檔案
                if (File.Exists(outputPath))
                {
                    string bakPath = outputPath + ".Bak";
                    File.Copy(outputPath, bakPath, true);
                }

                byte[] vdat = VDatBuilder.Build(_versionString, server: _selectedServer);
                File.WriteAllBytes(outputPath, vdat);

                txtPreview.Text = VDatBuilder.FormatPreview(vdat);

                SetStatus($"產生成功！已寫入 {outputPath}（{vdat.Length} bytes）", true);
                MessageBox.Show(
                    $"{_selectedServer.OutputFileName} 已成功產生！\n\n路徑：{outputPath}\n伺服器：{_selectedServer.Label}\n版本：{_versionString}\n大小：{vdat.Length} bytes",
                    "完成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                SetStatus($"產生失敗：{ex.Message}", false);
                MessageBox.Show($"寫入失敗：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SetStatus(string message, bool isSuccess)
        {
            lblStatus.Text = message;
            lblStatus.Foreground = isSuccess
                ? (System.Windows.Media.Brush)FindResource("Success")
                : (System.Windows.Media.Brush)FindResource("Warning");
        }
    }
}
