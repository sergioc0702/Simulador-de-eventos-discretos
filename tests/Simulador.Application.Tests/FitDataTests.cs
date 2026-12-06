using Simulador.Application.Analysis;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class FitDataTests
{
    [Fact]
    public void Reads_a_pasted_column_with_any_separator_and_decimal_mark()
    {
        var data = FitData.Parse("1,5\n2.5\t3;4 5\r\n\r\n");
        Assert.Equal([1.5, 2.5, 3, 4, 5], data.Sorted);
        Assert.Equal(5, data.Count);
        Assert.Equal(3.2, data.Mean, 12);
        Assert.Equal(Math.Sqrt((2.89 + 0.49 + 0.04 + 0.64 + 3.24) / 4), data.StandardDeviation, 12);
        Assert.Equal(1.5, data.Minimum);
        Assert.Equal(5, data.Maximum);
        Assert.False(data.HasZeros);
        Assert.False(data.AllIntegers);
        Assert.False(data.AllEqual);
    }

    [Fact]
    public void Sorts_and_reports_integers_zeros_and_exponents()
    {
        var data = FitData.Parse("3 0 1e1 +2 2");
        Assert.Equal([0, 2, 2, 3, 10], data.Sorted);
        Assert.True(data.HasZeros);
        Assert.True(data.AllIntegers);
        Assert.True(FitData.From([4, 4, 4, 4, 4]).AllEqual);
    }

    [Theory]
    [InlineData("1.234,5 1 2 3 4", "1.234,5")]
    [InlineData("1,2,3 4 5 6 7", "1,2,3")]
    [InlineData("1 2 3 abc 5", "abc")]
    [InlineData("1 2 3 4 ∞", "∞")]
    public void Explains_text_that_is_not_a_number(string text, string culprit)
    {
        var error = Assert.Throws<ArgumentException>(() => FitData.Parse(text));
        Assert.Contains($"«{culprit}»", error.Message);
        Assert.Contains("separa los valores con saltos de línea, tabuladores, punto y coma o espacios", error.Message);
    }

    [Theory]
    [InlineData("1 2 3 4 NaN", "«NaN» no es un número finito.")]
    [InlineData("1 2 3 4 Infinity", "«Infinity» no es un número finito.")]
    [InlineData("1 2 -3 4 5", "«-3» es negativo: los tiempos no pueden ser negativos.")]
    [InlineData("1 2 3 4", "Pega entre 5 y 100 000 valores; hay 4.")]
    [InlineData("", "Pega entre 5 y 100 000 valores; hay 0.")]
    public void Rejects_values_a_time_cannot_take(string text, string message) =>
        Assert.Equal(message, Assert.Throws<ArgumentException>(() => FitData.Parse(text)).Message);

    [Fact]
    public void Accepts_at_most_one_hundred_thousand_values()
    {
        Assert.Equal(100_000, FitData.From(Enumerable.Repeat(1.0, 100_000)).Count);
        var error = Assert.Throws<ArgumentException>(() => FitData.From(Enumerable.Repeat(1.0, 100_001)));
        Assert.StartsWith("Pega entre 5 y 100 000 valores; hay 100", error.Message);
    }
}
