using System.Globalization;
using System.Text;

namespace Melaratsiya.Views;

public partial class MapPickerPage : ContentPage
{
    private double? _lat;
    private double? _lon;
    private string _mode = "map"; // "map" | "sat"
    private bool _mapReady;
    private TaskCompletionSource<(double Lat, double Lon)?>? _resultTcs;

    public event Action<double, double>? LocationSelected;

    public MapPickerPage(double? initialLat = null, double? initialLon = null)
    {
        InitializeComponent();

        _lat = initialLat ?? 38.5598;
        _lon = initialLon ?? 68.7870;

        LatEntry.Text = _lat.Value.ToString("0.000000", CultureInfo.InvariantCulture);
        LonEntry.Text = _lon.Value.ToString("0.000000", CultureInfo.InvariantCulture);

        MapWebView.Navigated += OnMapWebViewNavigated;

        UpdateModeButtons();
        UpdateCoordsLabel();
        LoadMapHtml();
    }

    public Task<(double Lat, double Lon)?> WaitForResultAsync()
    {
        _resultTcs ??= new TaskCompletionSource<(double Lat, double Lon)?>();
        return _resultTcs.Task;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _resultTcs?.TrySetResult(null);
    }

    private void UpdateModeButtons()
    {
        SetButtonStyle(MapModeBtn, _mode == "map");
        SetButtonStyle(SatModeBtn, _mode == "sat");
    }

    private static void SetButtonStyle(Button btn, bool active)
    {
        btn.BackgroundColor = active ? Color.FromArgb("#174b3b") : Color.FromArgb("#e6efe9");
        btn.TextColor = active ? Colors.White : Color.FromArgb("#174b3b");
        btn.FontAttributes = active ? FontAttributes.Bold : FontAttributes.None;
    }

    private void OnMapModeClicked(object? sender, EventArgs e)
    {
        _mode = "map";
        UpdateModeButtons();
        _ = SyncMapStateAsync();
    }

    private void OnSatModeClicked(object? sender, EventArgs e)
    {
        _mode = "sat";
        UpdateModeButtons();
        _ = SyncMapStateAsync();
    }

    private void OnMapNavigating(object? sender, WebNavigatingEventArgs e)
    {
        if (e.Url.StartsWith("app://pick", StringComparison.OrdinalIgnoreCase))
        {
            e.Cancel = true;
            ApplyPickedUrl(e.Url);
        }
    }

    private void ApplyPickedUrl(string url)
    {
        try
        {
            var uri = new Uri(url);
            var query = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries);
            double? lat = null;
            double? lon = null;

            foreach (var part in query)
            {
                var kv = part.Split('=', 2);
                if (kv.Length != 2) continue;
                if (kv[0] == "lat" && double.TryParse(kv[1], NumberStyles.Any, CultureInfo.InvariantCulture, out var la))
                    lat = la;
                if (kv[0] == "lon" && double.TryParse(kv[1], NumberStyles.Any, CultureInfo.InvariantCulture, out var lo))
                    lon = lo;
            }

            if (lat is null || lon is null)
                return;

            _lat = lat.Value;
            _lon = lon.Value;

            LatEntry.Text = _lat.Value.ToString("0.000000", CultureInfo.InvariantCulture);
            LonEntry.Text = _lon.Value.ToString("0.000000", CultureInfo.InvariantCulture);
            UpdateCoordsLabel();
        }
        catch
        {
        }
    }

    private void OnMapWebViewNavigated(object? sender, WebNavigatedEventArgs e)
    {
        _mapReady = true;
        _ = SyncMapStateAsync();
    }

    private void LoadMapHtml()
    {
        _mapReady = false;
        MapWebView.Source = new HtmlWebViewSource
        {
            Html = BuildMapHtml()
        };
    }

    private async Task SyncMapStateAsync()
    {
        if (!_mapReady)
            return;

        double lat = _lat ?? 38.5598;
        double lon = _lon ?? 68.7870;
        string latStr = lat.ToString("0.000000", CultureInfo.InvariantCulture);
        string lonStr = lon.ToString("0.000000", CultureInfo.InvariantCulture);

        await MapWebView.EvaluateJavaScriptAsync($"window.setMapState('{_mode}', {latStr}, {lonStr});");
    }

    private void UpdateCoordsLabel()
    {
        double lat = _lat ?? 38.5598;
        double lon = _lon ?? 68.7870;
        SelectedCoordsLabel.Text = $"📍 {lat:0.000000}, {lon:0.000000}";
    }

    private void OnManualCoordsChanged(object? sender, EventArgs e)
    {
        if (double.TryParse(LatEntry.Text?.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double lat) &&
            double.TryParse(LonEntry.Text?.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double lon))
        {
            _lat = lat;
            _lon = lon;
            UpdateCoordsLabel();
            _ = SyncMapStateAsync();
        }
    }

    private async void OnUseMyLocationClicked(object? sender, EventArgs e)
    {
        try
        {
            var request = new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(8));
            var location = await Geolocation.Default.GetLocationAsync(request);
            if (location == null)
                return;

            _lat = location.Latitude;
            _lon = location.Longitude;
            LatEntry.Text = _lat.Value.ToString("0.000000", CultureInfo.InvariantCulture);
            LonEntry.Text = _lon.Value.ToString("0.000000", CultureInfo.InvariantCulture);
            UpdateCoordsLabel();
            await SyncMapStateAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("GPS", ex.Message, "Хуб");
        }
    }

    private async void OnCancelClicked(object? sender, EventArgs e)
    {
        _resultTcs?.TrySetResult(null);
        await Navigation.PopModalAsync();
    }

    private async void OnConfirmClicked(object? sender, EventArgs e)
    {
        double lat = _lat ?? 38.5598;
        double lon = _lon ?? 68.7870;
        LocationSelected?.Invoke(lat, lon);
        _resultTcs?.TrySetResult((lat, lon));
        await Navigation.PopModalAsync();
    }

    private string BuildMapHtml()
    {
        double lat = _lat ?? 38.5598;
        double lon = _lon ?? 68.7870;
        string latStr = lat.ToString("0.000000", CultureInfo.InvariantCulture);
        string lonStr = lon.ToString("0.000000", CultureInfo.InvariantCulture);

        var sb = new StringBuilder();
        sb.Append($$"""
<!DOCTYPE html>
<html>
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1.0" />
  <link rel="stylesheet" href="https://unpkg.com/leaflet@1.9.4/dist/leaflet.css" crossorigin="" />
  <style>
    html, body, #map {
      margin: 0; padding: 0; width: 100%; height: 100%; overflow: hidden; background: #cfd6d0;
      font-family: system-ui, -apple-system, sans-serif;
    }
    .leaflet-control-attribution { display: none !important; }
    .zoom-controls {
      position: absolute;
      right: 12px;
      bottom: 14px;
      z-index: 850;
      display: flex;
      flex-direction: column;
      gap: 6px;
    }
    .zoom-btn {
      width: 34px;
      height: 34px;
      border: 1px solid #cbd5cf;
      border-radius: 8px;
      background: #ffffff;
      color: #14211b;
      font-size: 18px;
      font-weight: 700;
      cursor: pointer;
      box-shadow: 0 2px 6px rgba(0, 0, 0, 0.14);
    }
  </style>
</head>
<body>
  <div id="map"></div>
  <div class="zoom-controls">
    <button type="button" class="zoom-btn" onclick="window.setMapZoom(1)">+</button>
    <button type="button" class="zoom-btn" onclick="window.setMapZoom(-1)">−</button>
  </div>

  <script src="https://unpkg.com/leaflet@1.9.4/dist/leaflet.js" crossorigin=""></script>
  <script>
    let currentMode = '{{_mode}}';
    let currentLat = {{latStr}};
    let currentLon = {{lonStr}};
    let currentZoom = 13;

    const map = L.map('map', {
      center: [currentLat, currentLon],
      zoom: currentZoom,
      zoomControl: false,
      worldCopyJump: true
    });

    const mapLayer = L.tileLayer('https://server.arcgisonline.com/ArcGIS/rest/services/World_Street_Map/MapServer/tile/{z}/{y}/{x}', {
      maxZoom: 19
    });

    const satBaseLayer = L.tileLayer('https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}', {
      maxZoom: 19
    });

    const satLabelsLayer = L.tileLayer('https://server.arcgisonline.com/ArcGIS/rest/services/Reference/World_Boundaries_and_Places/MapServer/tile/{z}/{y}/{x}', {
      maxZoom: 19,
      opacity: 0.95
    });

    const pinIcon = L.divIcon({
      className: '',
      html: '<div style="width:18px;height:18px;border-radius:50%;background:#e11d48;border:3px solid #ffffff;box-shadow:0 2px 6px rgba(0,0,0,0.45);transform:translate(-9px,-9px);"></div>',
      iconSize: [0, 0]
    });

    const marker = L.marker([currentLat, currentLon], { icon: pinIcon }).addTo(map);

    function applyLayers(mode) {
      map.removeLayer(mapLayer);
      map.removeLayer(satBaseLayer);
      map.removeLayer(satLabelsLayer);

      if (mode === 'sat') {
        satBaseLayer.addTo(map);
        satLabelsLayer.addTo(map);
      } else {
        mapLayer.addTo(map);
      }
    }

    map.on('click', function(e) {
      currentLat = e.latlng.lat;
      currentLon = e.latlng.lng;
      marker.setLatLng([currentLat, currentLon]);
      window.location.href = `app://pick?lat=${currentLat.toFixed(6)}&lon=${currentLon.toFixed(6)}`;
    });

    map.on('zoomend', function() {
      currentZoom = map.getZoom();
    });

    window.setMapState = function(mode, lat, lon) {
      const modeChanged = mode !== currentMode;
      currentMode = mode;
      currentLat = lat;
      currentLon = lon;

      marker.setLatLng([currentLat, currentLon]);
      map.setView([currentLat, currentLon], map.getZoom(), { animate: false });

      if (modeChanged || (!map.hasLayer(mapLayer) && !map.hasLayer(satBaseLayer))) {
        applyLayers(mode);
      }
    };

    window.setMapZoom = function(delta) {
      map.setZoom(map.getZoom() + delta);
    };

    applyLayers(currentMode);
  </script>
</body>
</html>
""");
        return sb.ToString();
    }
}