using Simulador.Application.Editing;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class ArrivalTableTextTests
{
    private const double Day = 86400;

    [Fact]
    public void Arrivals_are_a_time_a_quantity_and_an_optional_type()
    {
        Assert.Equal([new ArrivalRow(6 * 3600, 20), new ArrivalRow(10 * 3600, 15, 2), new ArrivalRow(14 * 3600 + 30, 5, 3)],
            ArrivalTableText.Parse("6:00 20\r\n10:00  15 tipo 2\n\n14:00:30\t5 3", Day));
        // Semicolons work too, and rows go in order of time, keeping the order of those at the same time.
        Assert.Equal([new ArrivalRow(0, 1, 7), new ArrivalRow(0, 2), new ArrivalRow(30 * 3600, 4)],
            ArrivalTableText.Parse("30 4; 0 1 TIPO 7; 0:00 2", null));
    }

    [Theory]
    [InlineData("", null, "al menos una llegada")]
    [InlineData("6:00", null, "hora cantidad")]
    [InlineData("6:00 20 clase 2", null, "hora cantidad")]
    [InlineData("6:00 20 tipo 2 3", null, "hora cantidad")]
    [InlineData("6.00 20", null, "«6.00» no es una hora")]
    [InlineData("6:00 0", null, "en «6:00 0» la cantidad es un entero entre 1 y")]
    [InlineData("6:00 2,5", null, "la cantidad es un entero")]
    [InlineData("6:00 100001", null, "la cantidad es un entero")]
    [InlineData("6:00 5 tipo 0", null, "el tipo es un entero mayor o igual a 1")]
    [InlineData("6:00 5 x", null, "el tipo es un entero")]
    [InlineData("24:00 5", Day, "24:00 no está dentro del ciclo; las horas van de 0:00 hasta antes de 24:00")]
    public void Mistakes_are_explained_with_the_field_label(string text, double? cycle, string expected)
    {
        var message = Assert.Throws<ArgumentException>(() => ArrivalTableText.Parse(text, cycle)).Message;
        Assert.StartsWith("Tabla de llegadas: ", message);
        Assert.Contains(expected, message);
    }

    [Fact]
    public void Tables_are_written_back_one_arrival_per_line()
    {
        var rows = new[] { new ArrivalRow(6 * 3600, 20), new ArrivalRow(10 * 3600 + 5, 15, 2) };
        var text = ArrivalTableText.Format(rows);
        Assert.Equal($"6:00 20{Environment.NewLine}10:00:05 15 tipo 2", text);
        Assert.Equal(rows, ArrivalTableText.Parse(text, Day));
    }

    [Fact]
    public void A_source_schedule_names_its_own_field()
    {
        var message = Assert.Throws<ArgumentException>(() => ShiftText.Parse("9:00", Day, "Horario de llegadas")).Message;
        Assert.StartsWith("Horario de llegadas: ", message);
    }
}
