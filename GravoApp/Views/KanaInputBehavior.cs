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

    /// <summary>The kana script that live-converted romaji is emitted in. Default is hiragana.</summary>
    public static readonly AttachedProperty<KanaScript> ScriptProperty =
        AvaloniaProperty.RegisterAttached<TextBox, KanaScript>("Script", typeof(KanaInputBehavior), KanaScript.Hiragana);

    private static readonly AttachedProperty<KanaInputProcessor?> ProcessorProperty =
        AvaloniaProperty.RegisterAttached<TextBox, KanaInputProcessor?>("Processor", typeof(KanaInputBehavior));

    private static readonly AttachedProperty<string?> LastTextProperty =
        AvaloniaProperty.RegisterAttached<TextBox, string?>("LastText", typeof(KanaInputBehavior));

    static KanaInputBehavior()
    {
        EnabledProperty.Changed.AddClassHandler<TextBox>((box, e) => OnEnabledChanged(box, e.NewValue is true));
        ScriptProperty.Changed.AddClassHandler<TextBox>((box, e) => OnScriptChanged(box, (KanaScript)e.NewValue!));
    }

    public static void SetEnabled(TextBox box, bool value) => box.SetValue(EnabledProperty, value);
    public static bool GetEnabled(TextBox box) => box.GetValue(EnabledProperty);

    public static void SetScript(TextBox box, KanaScript value) => box.SetValue(ScriptProperty, value);
    public static KanaScript GetScript(TextBox box) => box.GetValue(ScriptProperty);

    private static void OnEnabledChanged(TextBox box, bool enabled)
    {
        if (enabled)
        {
            var processor = new KanaInputProcessor { Script = GetScript(box) };
            processor.SetText(box.Text ?? ""); // Keep existing text if any
            box.SetValue(ProcessorProperty, processor);
            box.SetValue(LastTextProperty, box.Text ?? "");
            box.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        }
        else
        {
            box.RemoveHandler(InputElement.KeyDownEvent, OnKeyDown);
            box.SetValue(ProcessorProperty, null);
            box.SetValue(LastTextProperty, null);
        }
    }

    /// <summary>
    /// Applies a script switch: already committed kana in the box is converted to the new script, pending romaji
    /// stays as is. Does nothing while the behavior is disabled. The script is applied when it gets enabled.
    /// </summary>
    private static void OnScriptChanged(TextBox box, KanaScript script)
    {
        var processor = box.GetValue(ProcessorProperty);
        if (processor is null)
        {
            return;
        }
        // The box text may have changed via binding since the last key (e.g. the editor loading a word)
        ResyncIfTextChanged(box, processor);
        var savedCaretIndex = box.CaretIndex;
        var text = processor.SwitchScript(script);
        if (box.Text == text)
        {
            return;
        }
        box.Text = text;
        box.SetValue(LastTextProperty, text);
        // Restoring the CaretIndex. This automatically collapses the selection (SelectionStart/SelectionEnd).
        box.CaretIndex = Math.Min(savedCaretIndex, text.Length);
    }

    private static void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (sender is not TextBox box) return;
        var processor = box.GetValue(ProcessorProperty);
        if (processor is null) return;

        // Let clipboard/editing shortcuts (Ctrl+X/C/V/A, etc.) through untouched
        if (e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Meta))
        {
            return;
        }

        // Resync if the box text changed outside our handler
        ResyncIfTextChanged(box, processor);

        if (TryHandleKey(box, processor, e) is not { } result)
        {
            return;
        }

        ApplyResult(box, e, result.Text, result.Caret);
    }

    private static void ResyncIfTextChanged(TextBox box, KanaInputProcessor processor)
    {
        var lastText = box.GetValue(LastTextProperty) ?? "";
        var currentText = box.Text ?? "";
        if (currentText != lastText)
        {
            processor.SetText(currentText);
        }
    }

    private static (string Text, int Caret)? TryHandleKey(TextBox box, KanaInputProcessor processor, KeyEventArgs e)
    {
        if (e.Key == Key.Back)
        {
            return HandleBackspace(box, processor);
        }
        return TryAppendChar(box, processor, e.Key);
    }

    private static (string Text, int Caret) HandleBackspace(TextBox box, KanaInputProcessor processor)
    {
        var selStart = box.SelectionStart;
        var selEnd = box.SelectionEnd;
        if (selStart != selEnd)
        {
            var result = processor.DeleteRange(selStart, selEnd);
            return (result.Text, result.Caret);
        }

        // No selection: delete the character before the caret
        var caret = box.CaretIndex;
        var bs = processor.BackspaceAt(caret);
        return (bs.Text, bs.Caret);
    }

    private static (string Text, int Caret)? TryAppendChar(TextBox box, KanaInputProcessor processor, Key key)
    {
        var ch = KeyToChar(key);
        if (ch is null)
        {
            return null;
        }

        var selStart = box.SelectionStart;
        var selEnd = box.SelectionEnd;
        if (selStart != selEnd)
        {
            processor.DeleteRange(selStart, selEnd);
        }

        return processor.InsertTextAt(selStart, ch);
    }

    private static void ApplyResult(TextBox box, KeyEventArgs e, string newText, int caret)
    {
        box.Text = newText;
        box.SetValue(LastTextProperty, newText);
        // Resetting the CaretIndex. This automatically removes a selection.
        box.CaretIndex = caret;
        e.Handled = true;
    }

    /// <summary>
    /// Converts a Key to its corresponding character, if applicable. Supported chars are A-Z and the minus sign (-)
    /// for the chōonpu (ー).
    /// </summary>
    /// <returns>The corresponding character as string, or null if the key does not represent a character.</returns>
    private static string? KeyToChar(Key key)
    {
        if (key >= Key.A && key <= Key.Z)
        {
            return ((char)('a' + (key - Key.A))).ToString();
        }
        if (key is Key.OemMinus or Key.Subtract)
        {
            return "-";
        }
        return null;
    }
}
