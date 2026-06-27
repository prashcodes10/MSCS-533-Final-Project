using LocationHeatMapApp.Models;
using LocationHeatMapApp.Services;
using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Maps;

namespace LocationHeatMapApp;

public partial class MainPage : ContentPage
{
    private readonly LocationDatabase database;

    public MainPage(LocationDatabase locationDatabase)
    {
        InitializeComponent();
        database = locationDatabase;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RefreshCountAsync();
    }

    private async void OnTrackLocationClicked(object sender, EventArgs e)
    {
        try
        {
            var status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();

            if (status != PermissionStatus.Granted)
            {
                StatusLabel.Text = "Location permission denied.";
                return;
            }

            StatusLabel.Text = "Getting current location...";

            Location? location = await Geolocation.Default.GetLocationAsync(
                new GeolocationRequest
                {
                    DesiredAccuracy = GeolocationAccuracy.Best,
                    Timeout = TimeSpan.FromSeconds(10)
                });

            if (location == null)
            {
                StatusLabel.Text = "Could not get location.";
                return;
            }

            var point = new LocationPoint
            {
                Latitude = location.Latitude,
                Longitude = location.Longitude,
                Timestamp = DateTime.Now
            };

            await database.SaveLocationAsync(point);

            LocationMap.Pins.Clear();
            LocationMap.MapElements.Clear();
            AddPin(point, "Latest Location");
            MoveMapTo(point, 1);

            StatusLabel.Text = "Location saved.";
            await RefreshCountAsync();
        }
        catch (FeatureNotSupportedException)
        {
            StatusLabel.Text = "Location is not supported on this device.";
        }
        catch (PermissionException)
        {
            StatusLabel.Text = "Location permission was not granted.";
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"Error: {ex.Message}";
        }
    }

    private async void OnShowHeatMapClicked(object sender, EventArgs e)
    {
        try
        {
            var points = await database.GetLocationsAsync();

            LocationMap.Pins.Clear();
            LocationMap.MapElements.Clear();

            if (points.Count == 0)
            {
                StatusLabel.Text = "No saved locations yet.";
                CountLabel.Text = "Saved locations: 0";
                return;
            }

            DrawHeatMap(points);

            var last = points.Last();
            AddPin(last, "Most Recent Location");
            MoveMapTo(last, 2);

            StatusLabel.Text = $"Heat map showing {points.Count} saved location(s).";
            CountLabel.Text = $"Saved locations: {points.Count}";
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"Error: {ex.Message}";
        }
    }

    private async void OnClearClicked(object sender, EventArgs e)
    {
        await database.ClearAsync();
        LocationMap.Pins.Clear();
        LocationMap.MapElements.Clear();
        StatusLabel.Text = "Saved locations cleared.";
        CountLabel.Text = "Saved locations: 0";
    }

    private void DrawHeatMap(List<LocationPoint> points)
    {
        // A real map heatmap usually uses a special map layer.
        // This project creates the same visual idea by drawing transparent circles.
        // More saved points near the same place create a stronger red center.
        foreach (var group in GroupNearbyPoints(points))
        {
            double radiusMultiplier = Math.Min(2.5, 1 + (group.Count * 0.25));

            AddHeatCircle(group.Center, 650 * radiusMultiplier, Color.FromArgb("#304A90E2")); // blue outside
            AddHeatCircle(group.Center, 450 * radiusMultiplier, Color.FromArgb("#45FFFF00")); // yellow middle
            AddHeatCircle(group.Center, 280 * radiusMultiplier, Color.FromArgb("#55FF8C00")); // orange inner
            AddHeatCircle(group.Center, 140 * radiusMultiplier, Color.FromArgb("#70FF0000")); // red center
        }
    }

    private List<HeatMapGroup> GroupNearbyPoints(List<LocationPoint> points)
    {
        // Rounding groups very close points together.
        // This makes repeated tracking in one area appear hotter.
        return points
            .GroupBy(p => new
            {
                Lat = Math.Round(p.Latitude, 3),
                Lng = Math.Round(p.Longitude, 3)
            })
            .Select(g => new HeatMapGroup
            {
                Center = new Location(g.Average(p => p.Latitude), g.Average(p => p.Longitude)),
                Count = g.Count()
            })
            .ToList();
    }

    private void AddHeatCircle(Location center, double radiusInMeters, Color fillColor)
    {
        var circle = new Circle
        {
            Center = center,
            Radius = Distance.FromMeters(radiusInMeters),
            StrokeColor = Colors.Transparent,
            StrokeWidth = 0,
            FillColor = fillColor
        };

        LocationMap.MapElements.Add(circle);
    }

    private void AddPin(LocationPoint point, string label)
    {
        var pin = new Pin
        {
            Label = label,
            Address = point.Timestamp.ToString("g"),
            Type = PinType.Place,
            Location = new Location(point.Latitude, point.Longitude)
        };

        LocationMap.Pins.Add(pin);
    }

    private void MoveMapTo(LocationPoint point, double radiusInKilometers)
    {
        LocationMap.MoveToRegion(
            MapSpan.FromCenterAndRadius(
                new Location(point.Latitude, point.Longitude),
                Distance.FromKilometers(radiusInKilometers)));
    }

    private async Task RefreshCountAsync()
    {
        var points = await database.GetLocationsAsync();
        CountLabel.Text = $"Saved locations: {points.Count}";
    }

    private class HeatMapGroup
    {
        public Location Center { get; set; } = new(0, 0);
        public int Count { get; set; }
    }
}
