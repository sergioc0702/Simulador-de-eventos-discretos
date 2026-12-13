using Simulador.Application.Editing;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class EditorNumberTests
{
    [Theory]
    [InlineData("01:30:00", 5400)]
    [InlineData("27:04:01,25", 97441.25)]
    [InlineData("00:00:00.125", .125)]
    public void DurationClockAcceptsElapsedTime(string text, double seconds)
        => Assert.Equal(seconds, EditorNumber.Duration(text, "Proceso"));

    [Theory]
    [InlineData("1:30")]
    [InlineData("00:60:00")]
    [InlineData("01:00:60")]
    [InlineData("-01:00:00")]
    [InlineData("00:00:1e1")]
    public void DurationClockRejectsAmbiguousInput(string text)
        => Assert.Throws<ArgumentException>(() => EditorNumber.Duration(text, "Proceso"));

    [Theory]
    [InlineData("1.25", 1.25)]
    [InlineData("1,25", 1.25)]
    [InlineData(" 0 ", 0)]
    [InlineData("1e3", 1000)]
    public void Time_accepts_decimal_separators_without_grouping(string text, double expected)
        => Assert.Equal(expected, EditorNumber.Time(text, "Tiempo"));

    [Theory]
    [InlineData("")]
    [InlineData("-1")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("1e999")]
    [InlineData("1,234.5")]
    [InlineData("1.234,5")]
    [InlineData("1 000")]
    [InlineData("1,000,000")]
    public void Time_rejects_invalid_or_ambiguous_values_with_field_label(string text)
        => Assert.Contains("Tiempo", Assert.Throws<ArgumentException>(() => EditorNumber.Time(text, "Tiempo")).Message);

    [Theory]
    [InlineData("-1,5", -1.5)]
    [InlineData("-2.25", -2.25)]
    [InlineData(" 0 ", 0)]
    [InlineData("1e3", 1000)]
    public void Real_accepts_negative_values(string text, double expected)
        => Assert.Equal(expected, EditorNumber.Real(text, "Ubicación"));

    [Theory]
    [InlineData("")]
    [InlineData("NaN")]
    [InlineData("-Infinity")]
    [InlineData("1e999")]
    [InlineData("1,234.5")]
    [InlineData("1 000")]
    public void Real_rejects_invalid_or_ambiguous_values_with_field_label(string text)
        => Assert.Contains("Ubicación", Assert.Throws<ArgumentException>(() => EditorNumber.Real(text, "Ubicación")).Message);

    [Theory]
    [InlineData("0", 0L)]
    [InlineData("9223372036854775807", long.MaxValue)]
    public void Count_accepts_nonnegative_long(string text, long expected)
        => Assert.Equal(expected, EditorNumber.Count(text, "Cantidad"));

    [Theory]
    [InlineData("-1")]
    [InlineData("1.5")]
    [InlineData("1,5")]
    [InlineData("9223372036854775808")]
    public void Count_rejects_negative_fractional_and_overflow_values(string text)
        => Assert.Contains("Cantidad", Assert.Throws<ArgumentException>(() => EditorNumber.Count(text, "Cantidad")).Message);

    [Theory]
    [InlineData("-2147483648", int.MinValue)]
    [InlineData("2147483647", int.MaxValue)]
    public void Int_accepts_signed_integer_range(string text, int expected)
        => Assert.Equal(expected, EditorNumber.Int(text, "Prioridad"));

    [Theory]
    [InlineData("2147483648")]
    [InlineData("-2147483649")]
    [InlineData("2.1")]
    public void Int_rejects_fractional_and_overflow_values(string text)
        => Assert.Contains("Prioridad", Assert.Throws<ArgumentException>(() => EditorNumber.Int(text, "Prioridad")).Message);
}
