using Simulador.Application.Editing;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class ShiftTextTests
{
    private const double Day = 86400;

    [Fact]
    public void Periods_are_clock_times_within_the_cycle()
    {
        Assert.Equal([new WorkPeriod(6 * 3600, 14 * 3600), new WorkPeriod(14.5 * 3600, 22 * 3600)],
            ShiftText.Parse("6:00-14:00; 14:30-22:00", Day));
        // Bare hours, seconds, spaces, line breaks, a trailing separator and the end of the day.
        Assert.Equal([new WorkPeriod(0, 6 * 3600 + 30), new WorkPeriod(22 * 3600, Day)],
            ShiftText.Parse(" 0 - 6:00:30 ;\n22-24:00; ", Day));
        // Hours past 24 in a cycle of a week.
        Assert.Equal([new WorkPeriod(30 * 3600, 38 * 3600)], ShiftText.Parse("30:00-38:00", 7 * Day));
    }

    [Theory]
    [InlineData("", "al menos un periodo")]
    [InlineData(" ; ", "al menos un periodo")]
    [InlineData("6:00", "inicio-fin")]
    [InlineData("6:00-10:00-12:00", "inicio-fin")]
    [InlineData("6.30-10:00", "«6.30» no es una hora")]
    [InlineData("6:60-10:00", "«6:60» no es una hora")]
    [InlineData("6:-10:00", "«6:» no es una hora")]
    [InlineData(":30-10:00", "«:30» no es una hora")]
    [InlineData("6:00:00:00-10:00", "no es una hora")]
    [InlineData("22:00-6:00", "Para pasar la medianoche, divídelo")]
    [InlineData("6:00-6:00", "termina antes de empezar")]
    [InlineData("20:00-25:00", "pasa del final del ciclo (24:00)")]
    [InlineData("6:00-14:00; 13:00-20:00", "revisa 6:00-14:00 y 13:00-20:00")]
    [InlineData("14:00-20:00; 6:00-10:00", "en orden y sin solaparse")]
    public void Mistakes_are_explained_with_the_field_label(string text, string expected)
    {
        var message = Assert.Throws<ArgumentException>(() => ShiftText.Parse(text, Day)).Message;
        Assert.StartsWith("Horario de trabajo: ", message);
        Assert.Contains(expected, message);
    }

    [Fact]
    public void Too_many_periods_are_refused()
    {
        var text = string.Join("; ", Enumerable.Range(0, ShiftDefinition.MaxPeriods + 1).Select(i => $"0:{i / 60:00}:{i % 60:00}-0:{i / 60:00}:{i % 60:00}"));
        Assert.Contains("como máximo", Assert.Throws<ArgumentException>(() => ShiftText.Parse(text, Day)).Message);
    }

    [Fact]
    public void Periods_are_written_back_as_clock_times()
    {
        Assert.Equal("6:00-14:00; 14:30-22:00", ShiftText.Format([new WorkPeriod(21600, 50400), new WorkPeriod(52200, 79200)]));
        Assert.Equal("0:00:30-30:05", ShiftText.Format([new WorkPeriod(30, 30 * 3600 + 300)]));
        Assert.Equal("24:00", ShiftText.Clock(Day));
        Assert.Equal("1:01:01", ShiftText.Clock(3661));
        var periods = ShiftText.Parse("0:00:30-6:15; 7-23:59:59", Day);
        Assert.Equal(periods, ShiftText.Parse(ShiftText.Format(periods), Day));
    }
}
