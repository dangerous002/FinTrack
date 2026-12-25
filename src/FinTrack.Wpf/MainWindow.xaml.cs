
using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.Wpf;

public partial class MainWindow : Window
{
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwcpRound = 2;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();

        DataContext = viewModel;

        StateChanged += MainWindow_StateChanged;
        SourceInitialized += MainWindow_SourceInitialized;

        UpdateMaximizeButton();
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void MaximizeButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void MainWindow_StateChanged(object? sender, EventArgs e)
    {
        UpdateMaximizeButton();
    }

    private void UpdateMaximizeButton()
    {
        bool isMaximized = WindowState == WindowState.Maximized;

        MaximizeIcon.Data = Geometry.Parse(
            isMaximized
                ? "M 5,2 H 14 V 11 M 2,5 V 14 H 11"
                : "M 2,2 H 14 V 14 H 2 Z");

        MaximizeButton.ToolTip = isMaximized
            ? "Восстановить"
            : "Развернуть";
    }

    private void MainWindow_SourceInitialized(object? sender, EventArgs e)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
            return;

        IntPtr handle = new WindowInteropHelper(this).Handle;

        int preference = DwmwcpRound;

        try
        {
            DwmSetWindowAttribute(
                handle,
                DwmwaWindowCornerPreference,
                ref preference,
                sizeof(int));
        }
        catch (DllNotFoundException)
        {
            // DWM недоступен.
        }
        catch (EntryPointNotFoundException)
        {
            // API скругления недоступен.
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd,
        int attribute,
        ref int attributeValue,
        int attributeSize);
}
