using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using CareFlow.Models;
using CareFlow.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CareFlow.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly ShipmentApiService _shipmentApi;
    private readonly List<Shipment> _allShipments = [];
    private string _selectedStatus = "All statuses";
    private string _statusMessage = "Ready to retrieve shipments.";
    private string _lastLoadedMessage = "No shipment data loaded yet.";
    private bool _isBusy;

    public string Title => "HubLink — Regional Logistics Data Exchange";
    public string BranchCode => _shipmentApi.BranchCode;
    public string[] StatusOptions { get; } = ["All statuses", "Pending", "InTransit", "Delivered", "Exception"];
    public ObservableCollection<Shipment> VisibleShipments { get; } = [];
    public int TotalCount => _allShipments.Count;
    public int PendingCount => _allShipments.Count(x => x.Status == "Pending");
    public int InTransitCount => _allShipments.Count(x => x.Status == "InTransit");
    public int DeliveredCount => _allShipments.Count(x => x.Status == "Delivered");
    public int ExceptionCount => _allShipments.Count(x => x.Status == "Exception");

    public string SelectedStatus
    {
        get => _selectedStatus;
        set
        {
            if (SetProperty(ref _selectedStatus, value)) ApplyFilter();
        }
    }

    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }
    public string LastLoadedMessage { get => _lastLoadedMessage; private set => SetProperty(ref _lastLoadedMessage, value); }
    public bool IsBusy { get => _isBusy; private set { if (SetProperty(ref _isBusy, value)) OnPropertyChanged(nameof(IsNotBusy)); } }
    public bool IsNotBusy => !IsBusy;

    public MainWindowViewModel(ShipmentApiService shipmentApi) => _shipmentApi = shipmentApi;

    public async Task InitializeAsync() => await RefreshShipmentsAsync();

    [RelayCommand]
    public async Task RefreshShipmentsAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        StatusMessage = $"Retrieving shipments for {BranchCode}…";
        try
        {
            var retrieved = await _shipmentApi.GetShipmentsAsync();
            _allShipments.Clear();
            _allShipments.AddRange(retrieved);
            ApplyFilter();
            NotifySummaryChanged();
            var loadedAt = DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss zzz");
            LastLoadedMessage = $"Last successful retrieval: {loadedAt}";
            StatusMessage = retrieved.Count == 0
                ? $"No shipments were found for {BranchCode}. The request succeeded."
                : $"Retrieved {retrieved.Count} shipment(s) for {BranchCode}.";
        }
        catch (TaskCanceledException)
        {
            StatusMessage = $"The request timed out. {PreviousDataNote()} Try refreshing again.";
        }
        catch (HttpRequestException ex)
        {
            StatusMessage = $"Could not reach the shipment service: {ex.Message} {PreviousDataNote()} Try refreshing again.";
        }
        catch (JsonException ex)
        {
            StatusMessage = $"The service returned unreadable shipment data: {ex.Message} {PreviousDataNote()} Try refreshing again.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Shipment retrieval failed: {ex.Message} {PreviousDataNote()} Try refreshing again.";
        }
        finally { IsBusy = false; }
    }

    public async Task ExportDisplayedShipmentsAsync(string path)
    {
        if (VisibleShipments.Count == 0)
        {
            StatusMessage = "There are no shipments in the current view to export.";
            return;
        }

        try
        {
            var csv = new StringBuilder("TrackingNumber,Origin,Destination,Status,LastUpdatedUtc\r\n");
            foreach (var shipment in VisibleShipments)
            {
                csv.AppendJoin(',', Csv(shipment.TrackingNumber), Csv(shipment.Origin), Csv(shipment.Destination),
                    Csv(shipment.Status), Csv(shipment.LastUpdatedUtc.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'")));
                csv.Append("\r\n");
            }
            await File.WriteAllTextAsync(path, csv.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            StatusMessage = $"Exported {VisibleShipments.Count} shipment(s) to {Path.GetFileName(path)}.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"CSV export failed: {ex.Message}";
        }
    }

    private static string Csv(string value) =>
        value.IndexOfAny([',', '"', '\r', '\n']) >= 0 ? $"\"{value.Replace("\"", "\"\"")}\"" : value;

    private string PreviousDataNote() => _allShipments.Count > 0
        ? $"Showing previously loaded data from {LastLoadedMessage}."
        : "No previously loaded data is available.";

    private void ApplyFilter()
    {
        VisibleShipments.Clear();
        var matching = _selectedStatus == "All statuses"
            ? _allShipments
            : _allShipments.Where(x => x.Status == _selectedStatus);
        foreach (var shipment in matching) VisibleShipments.Add(shipment);
        OnPropertyChanged(nameof(VisibleCount));
    }

    public int VisibleCount => VisibleShipments.Count;

    private void NotifySummaryChanged()
    {
        OnPropertyChanged(nameof(TotalCount));
        OnPropertyChanged(nameof(PendingCount));
        OnPropertyChanged(nameof(InTransitCount));
        OnPropertyChanged(nameof(DeliveredCount));
        OnPropertyChanged(nameof(ExceptionCount));
    }
}
