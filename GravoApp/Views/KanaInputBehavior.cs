using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Gravo;

namespace GravoApp.Views;

/// <summary>
/// Attached behavior that converts live romaji typing into kana on a <see cref="TextBox"/>.
/// Set <see cref="SetEnabled"/> to true to activate. Uses <see cref="KanaInputProcessor"/> from core.
/// Handlers are attached with <see cref="RoutingStrategies.Tunnel"/> so they run before the
/// TextBox's own class handlers insert raw text.
/// </summary>
public static class KanaInputBehavior
{
    public static readonly AttachedProperty<bool> EnabledProperty =
        AvaloniaProperty.RegisterAttached<TextBox, bool>("Enabled", typeof(KanaInputBehavior));

    private static readonly AttachedProperty<KanaInputProcessor?> ProcessorProperty =
        AvaloniaProperty.RegisterAttached<TextBox, KanaInputProcessor?>("Processor", typeof(KanaInputBehavior));

    private static readonly AttachedProperty<string?> LastTextProperty =
        AvaloniaProperty.RegisterAttached<TextBox, string?>("LastText", typeof(KanaInputBehavior));

    static KanaInputBehavior()
    {
        EnabledProperty.Changed.AddClassHandler<TextBox>((box, e) => OnEnabledChanged(box, e.NewValue is true));
    }

    public static void SetEnabled(TextBox box, bool value) => box.SetValue(EnabledProperty, value);
    public static bool GetEnabled(TextBox box) => box.GetValue(EnabledProperty);

    private static void OnEnabledChanged(TextBox box, bool enabled)
    {
        if (enabled)
        {
            box.SetValue(ProcessorProperty, new KanaInputProcessor());
            box.SetValue(LastTextProperty, box.Text ?? "");
            box.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
            box.AddHandler(InputElement.TextInputEvent, OnTextInput, RoutingStrategies.Tunnel);
        }
        else
        {
            box.RemoveHandler(InputElement.KeyDownEvent, OnKeyDown);
            box.RemoveHandler(InputElement.TextInputEvent, OnTextInput);
            box.SetValue(ProcessorProperty, null);
            box.SetValue(LastTextProperty, null);
        }
    }

    private static void OnTextInput(object? sender, TextInputEventArgs e)
    {
        // Suppress the TextBox's own text insertion; KeyDown already fed the char through the processor.
        e.Handled = true;
    }

    private static void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (sender is not TextBox box) return;
        var processor = box.GetValue(ProcessorProperty);
        if (processor is null) return;

        // Resync if the box text changed outside our handler
        var lastText = box.GetValue(LastTextProperty) ?? "";
        var currentText = box.Text ?? "";
        if (currentText != lastText)
        {
            processor.SetText(currentText);
        }

        string newText;
        if (e.Key == Key.Back)
        {
            newText = processor.Backspace();
        }
        else
        {
            var ch = KeyToChar(e.Key);
            if (ch is null) return;
            newText = processor.AppendText(ch);
        }

        box.Text = newText;
        box.SetValue(LastTextProperty, newText);
        box.CaretIndex = newText.Length;
        e.Handled = true;
    }

    private static string? KeyToChar(Key key)
    {
        if (key >= Key.A && key <= Key.Z)
        {
            return ((char)('a' + (key - Key.A))).ToString();
        }
        return null;
    }
}
