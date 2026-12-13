using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Model;

namespace Simulador.Desktop.Controls;

/// <summary>Only edits update the seconds draft. Switching units never writes rounded display text back.</summary>
public sealed class DurationBox : TextBox
{
    public static readonly DependencyProperty UnitProperty = DependencyProperty.RegisterAttached(
        "Unit", typeof(DurationUnit), typeof(DurationBox), new FrameworkPropertyMetadata(DurationUnit.Seconds,
            FrameworkPropertyMetadataOptions.Inherits, Refresh));
    public static void SetUnit(DependencyObject target, DurationUnit value) => target.SetValue(UnitProperty, value);
    public static DurationUnit GetUnit(DependencyObject target) => (DurationUnit)target.GetValue(UnitProperty);
    public static readonly DependencyProperty RawProperty = DependencyProperty.Register(nameof(Raw), typeof(string),
        typeof(DurationBox), new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, Refresh));
    public static readonly DependencyProperty IsDurationProperty = DependencyProperty.Register(nameof(IsDuration),
        typeof(bool), typeof(DurationBox), new PropertyMetadata(true, Refresh));
    public string Raw { get => (string)GetValue(RawProperty); set => SetValue(RawProperty, value); }
    public bool IsDuration { get => (bool)GetValue(IsDurationProperty); set => SetValue(IsDurationProperty, value); }
    private bool _refreshing;

    public DurationBox()
    {
        SetResourceReference(StyleProperty, typeof(TextBox));
        Loaded += (_, _) => ShowValue();
    }

    private static void Refresh(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is DurationBox box) box.ShowValue();
    }

    private void ShowValue()
    {
        if (_refreshing) return;
        _refreshing = true;
        try
        {
            var unit = GetUnit(this);
            ToolTip = IsDuration ? $"Unidad actual: {unit.Symbol()}. También admite 5 min, 2 h o 01:30:00." : null;
            var value = Raw ?? "";
            if (IsDuration && !string.IsNullOrWhiteSpace(value))
            {
                try
                {
                    var seconds = value.StartsWith('-') ? EditorNumber.Real(value, "Tiempo") : EditorNumber.Duration(value, "Tiempo");
                    value = (seconds / unit.Scale()).ToString("G15", CultureInfo.CurrentCulture);
                }
                catch (ArgumentException) { /* Keep invalid drafts available for correction. */ }
            }
            if (Text == value) return;
            Text = value;
            IsUndoEnabled = false;
            IsUndoEnabled = true;
        }
        finally { _refreshing = false; }
    }

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        ShowValue();
    }

    protected override void OnTextChanged(TextChangedEventArgs e)
    {
        base.OnTextChanged(e);
        if (_refreshing) return;
        var value = Text;
        if (IsDuration && !string.IsNullOrWhiteSpace(value))
        {
            var input = value.Trim();
            try
            {
                var negative = input.StartsWith('-');
                var seconds = EditorNumber.DurationIn(negative ? input[1..] : input, "Tiempo", GetUnit(this));
                value = (negative ? -seconds : seconds).ToString("R", CultureInfo.InvariantCulture);
            }
            catch (ArgumentException) { /* The editor reports the field name on apply. */ }
        }
        _refreshing = true;
        try { SetCurrentValue(RawProperty, value); }
        finally { _refreshing = false; }
    }
}
