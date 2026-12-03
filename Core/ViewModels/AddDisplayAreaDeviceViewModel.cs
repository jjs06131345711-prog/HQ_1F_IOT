using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Windows;

namespace SANJET.Core.ViewModels
{
    public partial class AddDisplayAreaDeviceViewModel : ObservableObject
    {
        private readonly HomeViewModel _homeViewModel;
        private readonly ILogger<AddDisplayAreaDeviceViewModel> _logger;
        private readonly DeviceStatusViewModel? _gateway;
        private readonly int? _displaySlot;
        private readonly Action<DeviceViewModel>? _showDuplicate;

        [ObservableProperty]
        private string deviceName = string.Empty;

        [ObservableProperty]
        private string esp32MqttId = "ESP32_DISPLAY_RS485";

        [ObservableProperty]
        private string slaveIdText = "50";

        [ObservableProperty]
        private string statusMessage = string.Empty;

        public bool IsEsp32IdLocked => _gateway != null;

        public AddDisplayAreaDeviceViewModel(HomeViewModel homeViewModel, ILogger<AddDisplayAreaDeviceViewModel> logger,
            DeviceStatusViewModel? gateway = null, int? displaySlot = null, Action<DeviceViewModel>? showDuplicate = null)
        {
            _homeViewModel = homeViewModel;
            _logger = logger;
            _gateway = gateway;
            _displaySlot = displaySlot;
            _showDuplicate = showDuplicate;

            if (gateway?.DeviceId is string deviceId)
            {
                DeviceName = deviceId;
                Esp32MqttId = deviceId;
                SlaveIdText = string.Empty;
                if (gateway.ReportedSlaveIds.Count == 1)
                {
                    int reportedSlaveId = gateway.ReportedSlaveIds[0];
                    SlaveIdText = reportedSlaveId.ToString();
                    DeviceName = gateway.GetSuggestedDeviceName(reportedSlaveId);
                    StatusMessage = "已代入 ESP32 回報的從站 ID 與設備名稱，名稱可自行修改。";
                }
                else
                {
                    StatusMessage = gateway.ReportedSlaveIds.Count > 0
                        ? $"請輸入從站 ID（{string.Join("、", gateway.ReportedSlaveIds)}）。"
                        : "ESP32 未回報從站 ID，請輸入 PLC 的實際從站 ID。";
                }
            }
        }

        [RelayCommand]
        private async Task AddDeviceAsync()
        {
            // 驗證輸入
            if (string.IsNullOrWhiteSpace(DeviceName))
            {
                StatusMessage = "設備名稱不能為空";
                MessageBox.Show("設備名稱不能為空", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(Esp32MqttId))
            {
                StatusMessage = "ESP32 MQTT ID 不能為空";
                MessageBox.Show("ESP32 MQTT ID 不能為空", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!byte.TryParse(SlaveIdText, out byte slaveId) || slaveId is < 1 or > 247)
            {
                StatusMessage = "Slave ID 必須在 1-247 之間";
                MessageBox.Show("Slave ID 必須在 1-247 之間\n\n建議展示區使用 1-50 範圍", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_gateway != null)
            {
                if (!_gateway.IsOnline)
                {
                    StatusMessage = "ESP32 已離線，請重新連線後再新增。";
                    return;
                }

                if (_gateway.ReportedSlaveIds.Count > 0 && !_gateway.ReportedSlaveIds.Contains(slaveId))
                {
                    StatusMessage = $"請輸入 ESP32 回報的從站 ID（{string.Join("、", _gateway.ReportedSlaveIds)}）。";
                    return;
                }

                if (_homeViewModel.FindConfiguredDevice(Esp32MqttId, slaveId) is DeviceViewModel existingDevice)
                {
                    Cancel();
                    _showDuplicate?.Invoke(existingDevice);
                    return;
                }
            }

            try
            {
                StatusMessage = "正在添加設備...";
                bool success = await _homeViewModel.AddDisplayAreaDeviceAsync(DeviceName, Esp32MqttId, slaveId, _displaySlot, _gateway);

                if (success)
                {
                    StatusMessage = $"成功添加設備：{DeviceName}";
                    _logger.LogInformation("成功通過對話框添加展示區設備：{DeviceName} (ESP32: {Esp32Id}, Slave: {SlaveId})",
                                         DeviceName, Esp32MqttId, slaveId);

                    // 關閉對話框
                    Cancel();
                }
                else
                {
                    StatusMessage = "添加設備失敗，請檢查輸入或日誌";
                    MessageBox.Show("添加設備失敗，可能是重複的設備或其他錯誤。請檢查日誌獲取詳細信息。", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"錯誤：{ex.Message}";
                _logger.LogError(ex, "通過對話框添加展示區設備時發生錯誤");
                MessageBox.Show($"添加設備時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        private void Cancel()
        {
            // 關閉對話框
            Application.Current.Windows.OfType<Window>()
                .FirstOrDefault(w => w.DataContext == this)?.Close();
        }
    }
}
