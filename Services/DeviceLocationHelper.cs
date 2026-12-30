using Microsoft.Maui.ApplicationModel;

namespace Melaratsiya.Services;

public static class DeviceLocationHelper
{
    public static Task<bool> IsLocationEnabledAsync()
    {
#if ANDROID
        try
        {
            var context = Android.App.Application.Context;
            var lm = context.GetSystemService(Android.Content.Context.LocationService) as Android.Locations.LocationManager;
            if (lm is null)
                return Task.FromResult(false);

            bool gps = lm.IsProviderEnabled(Android.Locations.LocationManager.GpsProvider);
            bool net = lm.IsProviderEnabled(Android.Locations.LocationManager.NetworkProvider);
            return Task.FromResult(gps || net);
        }
        catch
        {
            return Task.FromResult(false);
        }
#else
        return Task.FromResult(true);
#endif
    }

    public static async Task OpenLocationSettingsAsync()
    {
#if ANDROID
        var intent = new Android.Content.Intent(Android.Provider.Settings.ActionLocationSourceSettings);
        intent.AddFlags(Android.Content.ActivityFlags.NewTask);
        Android.App.Application.Context.StartActivity(intent);
        await Task.CompletedTask;
#elif WINDOWS
        await Launcher.Default.TryOpenAsync(new Uri("ms-settings:privacy-location"));
#else
        await Task.CompletedTask;
#endif
    }
}