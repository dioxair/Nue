using System;
using System.Collections.Generic;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;
using MsBox.Avalonia.Enums;
using MsBox.Avalonia;
using MsBox.Avalonia.Base;
using Avalonia.Threading;
using System.Text.RegularExpressions;

namespace Nue;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                BeginMoveDrag(e);
            }
        };
    }

    private void CloseButton_Click(object? sender, RoutedEventArgs e) => Close();
    private void MinimizeButton_Click(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private async void Control_OnLoaded(object? sender, RoutedEventArgs e)
    {
        IMsBox<ButtonResult> messageBox = MessageBoxManager
            .GetMessageBoxStandard("Touhou not running",
                "Touhou 12 needs to be running in order to use Nue. Please start Touhou 12 and try again.");
        Process[] th12 = Process.GetProcessesByName("th12");
        if (th12.Length == 0)
        {
            ButtonResult result = await messageBox.ShowAsync();
            if (result == ButtonResult.Ok) Environment.Exit(0);
        }

        th12[0].EnableRaisingEvents = true;
        th12[0].Exited += IfTouhouExited;
    }

    private void ValidateInput(object sender, TextChangedEventArgs e)
    {
        if (sender is not TextBox textBox) return;

        string? input = textBox.Text;

        if (input == null) return;
        string sanitizedInput = AllowedInputCharactersRegex().Replace(input, "");

        if (sanitizedInput == input) return;
        textBox.Text = sanitizedInput;
        textBox.SelectionStart = sanitizedInput.Length;
    }

    private static async void IfTouhouExited(object? sender, EventArgs e)
    {
        await Dispatcher.UIThread.Invoke(async () =>
        {
            IMsBox<ButtonResult> messageBox = MessageBoxManager
                .GetMessageBoxStandard("Touhou exited",
                    "It looks like you closed Touhou 12.\n" +
                    "Touhou 12 needs to be running in order to use Nue. Please restart Touhou 12 and run Nue again.");
            ButtonResult result = await messageBox.ShowAsync();
            if (result == ButtonResult.Ok) Environment.Exit(0);
        });
    }

    [GeneratedRegex("[^0-9,.]")]
    private static partial Regex AllowedInputCharactersRegex();
}