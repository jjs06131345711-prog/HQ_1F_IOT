
using CommunityToolkit.Mvvm.ComponentModel;
using SANJET.Core.Models;
using System.Data;

namespace SANJET.Core.ViewModels
{
    public partial class DeviceStatusViewModel : ObservableObject
    {
        [ObservableProperty]
        private string? deviceId;

        [ObservableProperty]
        private string? connectionStatus; // "在線", "離線", "未知"

        [ObservableProperty]
        private string? ipAddress;

        public IReadOnlyList<int> ReportedSlaveIds { get; set; } = Array.Empty<int>();

        [ObservableProperty]
        private string? reportedDeviceName;

        // 取得新增設備的預填名稱；只有唯一從站且ID符合時使用回報名稱，否則回退ESP32 ID。
        public string GetSuggestedDeviceName(int slaveId)
        {
            return ReportedSlaveIds.Count == 1 && ReportedSlaveIds[0] == slaveId &&
                !string.IsNullOrWhiteSpace(ReportedDeviceName)
                ? ReportedDeviceName.Trim()
                : DeviceId ?? string.Empty;
        }

        public bool IsOnline => ConnectionStatus == "在線";

        //[ObservableProperty]
        //private bool isLedOn; // 代表該設備的 LED 狀態

        // 可以添加最後更新時間等其他資訊
        [ObservableProperty]
        private DateTime lastUpdated;

        public DeviceStatusViewModel(string deviceId)
        {
            DeviceId = deviceId;
            ConnectionStatus = "未知";
            LastUpdated = DateTime.UtcNow;
        }
    }
}
