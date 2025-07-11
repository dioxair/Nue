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
using Nue.Utils;

namespace Nue;

public partial class MainWindow : Window
{
    private Touhou? _touhou;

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

        _touhou = new Touhou();
    }

    private void Window_OnClosing(object? sender, WindowClosingEventArgs e)
    {
        _touhou?.Dispose();
        _touhou = null;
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

    private void ApplyButton_OnClick(object? sender, RoutedEventArgs e)
    {
        if (_touhou == null) return;

        TrySet(InvincibilityCheckBox, val =>
        {
            _touhou.BulletInvincibility = val;
            _touhou.FullInvincibility = val;
        });

        TrySet(AutodeathbombCheckBox, val => _touhou.AutoDeathbomb = val);
        TrySet(AutocollectCardsCheckBox, val => _touhou.AutocollectItems = val);
        TrySet(GrazeAllBulletsCheckBox, val => _touhou.GrazeAllBullets = val);

        TryParseAndSet<int>(ScoreTextBox, int.TryParse, val => _touhou.Score = val);
        TryParseAndSet<int>(HighScoreTextBox, int.TryParse, val => _touhou.HighScore = val);
        TryParseAndSet<float>(LivesTextBox, float.TryParse, val => _touhou.Lives = val);
        TryParseAndSet<float>(SpellcardsTextBox, float.TryParse, val => _touhou.Bombs = val);
        TryParseAndSet<float>(PowerTextBox, float.TryParse, val => _touhou.Power = val);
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

    private void TrySet(CheckBox? box, Action<bool> setter)
    {
        if (box?.IsChecked is bool val)
            setter(val);
    }

    private void TryParseAndSet<T>(TextBox? box, TryParseHandler<T> parser, Action<T> setter) where T : struct
    {
        if (box?.Text is string text && !string.IsNullOrWhiteSpace(text))
        {
            string cleaned = RemoveCommasAndPeriodsRegex().Replace(text, "");
            if (parser(cleaned, out T result))
                setter(result);
        }
    }

    private delegate bool TryParseHandler<T>(string input, out T result);

    [GeneratedRegex(@"[,\.\s]")]
    private static partial Regex RemoveCommasAndPeriodsRegex();

    [GeneratedRegex("[^0-9,.]")]
    private static partial Regex AllowedInputCharactersRegex();
}