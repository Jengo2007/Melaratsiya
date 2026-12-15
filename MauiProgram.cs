using CommunityToolkit.Maui;
using Microsoft.Maui.Handlers;
#if WINDOWS
using Microsoft.UI.Xaml.Controls;
#endif

namespace Melaratsiya;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        ConfigureInputBorders();

        return builder.Build();
    }

    private static void ConfigureInputBorders()
    {
        EntryHandler.Mapper.AppendToMapping("NoUnderline", (handler, view) =>
        {
#if WINDOWS
            if (handler.PlatformView is TextBox textBox)
            {
                textBox.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
                textBox.Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);
                textBox.FocusVisualPrimaryThickness = new Microsoft.UI.Xaml.Thickness(0);
                textBox.FocusVisualSecondaryThickness = new Microsoft.UI.Xaml.Thickness(0);
            }
#elif ANDROID
            handler.PlatformView.Background = null;
            handler.PlatformView.SetBackgroundColor(Android.Graphics.Color.Transparent);
#endif
        });

        PickerHandler.Mapper.AppendToMapping("NoUnderline", (handler, view) =>
        {
#if WINDOWS
            if (handler.PlatformView is ComboBox comboBox)
            {
                comboBox.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
                comboBox.Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);
            }
#elif ANDROID
            handler.PlatformView.Background = null;
            handler.PlatformView.SetBackgroundColor(Android.Graphics.Color.Transparent);
#endif
        });
    }
}