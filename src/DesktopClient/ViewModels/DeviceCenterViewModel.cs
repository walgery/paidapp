using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Contracts;
using DesktopClient.Services;

namespace DesktopClient.ViewModels;

public sealed partial class DeviceCenterViewModel(AuthApiClient apiClient) : ObservableObject
{
    [ObservableProperty]
    private ObservableCollection<DeviceSummaryResponse> devices = new();

    [ObservableProperty]
    private string status = string.Empty;

    [ObservableProperty]
    private bool isBusy;

    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            IsBusy = true;
            Status = "Loading devices...";
            var list = await apiClient.GetDevicesAsync();
            Devices = new ObservableCollection<DeviceSummaryResponse>(list);
            Status = $"Loaded {Devices.Count} device record(s).";
        }
        catch (Exception ex)
        {
            Status = $"Failed to load devices: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RevokeAsync(Guid deviceId)
    {
        if (deviceId == Guid.Empty) return;
        try
        {
            IsBusy = true;
            Status = "Revoking device...";
            await apiClient.RevokeDeviceAsync(deviceId);
            await LoadAsync();
            Status = "Device revoked.";
        }
        catch (Exception ex)
        {
            Status = $"Failed to revoke device: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
