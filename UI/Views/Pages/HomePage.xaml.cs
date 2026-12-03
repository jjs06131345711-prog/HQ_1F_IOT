
using SANJET.Core.ViewModels;
using SANJET.UI.Controls;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DragEventArgs = System.Windows.DragEventArgs;
using DragDropEffects = System.Windows.DragDropEffects;

namespace SANJET.UI.Views.Pages
{
    public partial class HomePage : Page
    {
        internal const string Esp32DragFormat = "SANJET.DisplayArea.Esp32";
        private bool _addingDraggedDevice;

        public static readonly DependencyProperty IsGatewayDragActiveProperty = DependencyProperty.Register(
            nameof(IsGatewayDragActive), typeof(bool), typeof(HomePage), new PropertyMetadata(false));

        public bool IsGatewayDragActive
        {
            get => (bool)GetValue(IsGatewayDragActiveProperty);
            internal set => SetValue(IsGatewayDragActiveProperty, value);
        }

        internal bool CanDragGateway => !_addingDraggedDevice && DataContext is HomeViewModel { CanDropDisplayDevice: true };

        public HomePage()
        {
            InitializeComponent();
        }

        private void DisplaySlots_DragOver(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(Esp32DragFormat))
                return;

            var panel = (DisplayDeviceSlotsPanel)sender;
            e.Handled = true;
            e.Effects = DragDropEffects.None;
            if (!CanDragGateway || DataContext is not HomeViewModel viewModel ||
                viewModel.FindOnlineGateway(e.Data.GetData(Esp32DragFormat) as string) == null)
            {
                panel.SetHoveredSlot(null);
                return;
            }

            double pointerY = e.GetPosition(DeviceCardScroll).Y;
            const double scrollEdge = 32;
            if (pointerY < scrollEdge && DeviceCardScroll.VerticalOffset > 0)
                DeviceCardScroll.ScrollToVerticalOffset(DeviceCardScroll.VerticalOffset - scrollEdge);
            else if (pointerY > DeviceCardScroll.ViewportHeight - scrollEdge &&
                DeviceCardScroll.VerticalOffset < DeviceCardScroll.ScrollableHeight)
                DeviceCardScroll.ScrollToVerticalOffset(DeviceCardScroll.VerticalOffset + scrollEdge);

            int? slot = panel.GetEmptySlot(e.GetPosition(panel));
            panel.SetHoveredSlot(slot);
            if (slot.HasValue)
                e.Effects = DragDropEffects.Copy;
        }

        private void DisplaySlots_DragLeave(object sender, DragEventArgs e) =>
            ((DisplayDeviceSlotsPanel)sender).SetHoveredSlot(null);

        private async void DisplaySlots_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(Esp32DragFormat))
                return;

            var panel = (DisplayDeviceSlotsPanel)sender;
            e.Handled = true;
            e.Effects = DragDropEffects.None;
            panel.SetHoveredSlot(null);
            if (!CanDragGateway || DataContext is not HomeViewModel viewModel ||
                viewModel.FindOnlineGateway(e.Data.GetData(Esp32DragFormat) as string) is not { DeviceId: string deviceId } gateway ||
                panel.GetEmptySlot(e.GetPosition(panel)) is not int slot)
                return;

            e.Effects = DragDropEffects.Copy;
            _addingDraggedDevice = true;
            try
            {
                // 先結束原生拖曳，再顯示對話框或儲存設定。
                await Dispatcher.Yield(DispatcherPriority.Background);
                if (!IsVisible || !viewModel.CanDropDisplayDevice || !gateway.IsOnline)
                    return;

                panel.HighlightSlot(null);
                void ShowDuplicate(DeviceViewModel device)
                {
                    if (device.DisplaySlot is int existingSlot)
                        panel.HighlightSlot(existingSlot);

                    MessageBox.Show($"「{device.Name}」已使用這組 ESP32 與從站 ID。", "設備已加入",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }

                if (gateway.ReportedSlaveIds.Count != 1)
                {
                    viewModel.ShowAddDisplayAreaDeviceDialog(gateway, slot, ShowDuplicate);
                    return;
                }

                int slaveId = gateway.ReportedSlaveIds[0];
                if (viewModel.FindConfiguredDevice(deviceId, slaveId) is DeviceViewModel existingDevice)
                {
                    ShowDuplicate(existingDevice);
                    return;
                }

                string deviceName = gateway.GetSuggestedDeviceName(slaveId);
                if (!await viewModel.AddDisplayAreaDeviceAsync(deviceName, deviceId, (byte)slaveId, slot, gateway))
                {
                    MessageBox.Show("無法新增設備。請確認 ESP32 在線且目標格位為空。", "新增失敗",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            finally
            {
                _addingDraggedDevice = false;
            }
        }
    }
}
