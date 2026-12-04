using System.Collections.ObjectModel;

namespace Simulador.Model;

/// <summary>
/// Immutable description of a random duration in seconds. It holds parameters only: sampling and
/// random numbers belong to the engine. A plain number converts implicitly to a constant.
/// </summary>
public abstract record Distribution
{
    private protected Distribution() { }

    public static implicit operator Distribution(double value) => new ConstantDistribution(value);

    internal abstract void Validate(string name);

    private protected static void Nonnegative(double value, string name, string parameter)
    {
        if (!double.IsFinite(value) || value < 0)
            throw new ArgumentOutOfRangeException(name, value, $"{parameter} must be finite and nonnegative seconds.");
    }

    private protected static void Positive(double value, string name, string parameter)
    {
        if (!double.IsFinite(value) || value <= 0)
            throw new ArgumentOutOfRangeException(name, value, $"{parameter} must be finite and greater than zero.");
    }
}

public sealed record ExpressionDistribution(string Text) : Distribution
{
    internal override void Validate(string name) =>
        throw new ArgumentException("Usa una expresión solo en el tiempo de proceso de una máquina.", name);
}

public sealed record ConstantDistribution(double Value) : Distribution
{
    internal override void Validate(string name) => Nonnegative(Value, name, nameof(Value));
}

public sealed record UniformDistribution(double Minimum, double Maximum) : Distribution
{
    internal override void Validate(string name)
    {
        Nonnegative(Minimum, name, nameof(Minimum));
        Nonnegative(Maximum, name, nameof(Maximum));
        if (Minimum > Maximum) throw new ArgumentOutOfRangeException(name, "Minimum must not exceed Maximum.");
    }
}

public sealed record ExponentialDistribution(double Mean) : Distribution
{
    internal override void Validate(string name) => Positive(Mean, name, nameof(Mean));
}

public sealed record TriangularDistribution(double Minimum, double Mode, double Maximum) : Distribution
{
    internal override void Validate(string name)
    {
        Nonnegative(Minimum, name, nameof(Minimum));
        Nonnegative(Mode, name, nameof(Mode));
        Nonnegative(Maximum, name, nameof(Maximum));
        if (Minimum > Mode || Mode > Maximum || Minimum >= Maximum)
            throw new ArgumentOutOfRangeException(name, "Expected Minimum <= Mode <= Maximum and Minimum < Maximum.");
    }
}

/// <summary>Normal distribution truncated at zero by resampling negative draws.</summary>
public sealed record NormalDistribution(double Mean, double StandardDeviation) : Distribution
{
    internal override void Validate(string name)
    {
        // A positive mean accepts at least half of the draws, so resampling always terminates.
        Positive(Mean, name, nameof(Mean));
        Nonnegative(StandardDeviation, name, nameof(StandardDeviation));
    }
}

public sealed record EmpiricalPoint(double Value, double Weight);

/// <summary>Discrete distribution: each value is drawn with probability proportional to its weight.</summary>
public sealed record EmpiricalDistribution : Distribution
{
    public EmpiricalDistribution(params EmpiricalPoint[] points)
    {
        ArgumentNullException.ThrowIfNull(points);
        Points = Array.AsReadOnly((EmpiricalPoint[])points.Clone());
    }

    public ReadOnlyCollection<EmpiricalPoint> Points { get; }

    internal override void Validate(string name)
    {
        if (Points.Count == 0) throw new ArgumentException("An empirical distribution needs at least one point.", name);
        var total = 0d;
        foreach (var point in Points)
        {
            if (point is null) throw new ArgumentException("Empirical points cannot be null.", name);
            Nonnegative(point.Value, name, nameof(point.Value));
            if (!double.IsFinite(point.Weight) || point.Weight < 0)
                throw new ArgumentOutOfRangeException(name, point.Weight, "Weights must be finite and nonnegative.");
            total += point.Weight;
        }
        if (!double.IsFinite(total) || total <= 0)
            throw new ArgumentOutOfRangeException(name, total, "Weights must add up to a finite value greater than zero.");
    }

    public bool Equals(EmpiricalDistribution? other) =>
        other is not null && Points.SequenceEqual(other.Points);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var point in Points) hash.Add(point);
        return hash.ToHashCode();
    }
}
