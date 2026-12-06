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

/// <summary>
/// Exponential with an optional location: each draw is <see cref="Location"/> plus an exponential of mean
/// <see cref="Mean"/> (FlexSim's exponential(location, scale)), so the expected value is Location + Mean.
/// </summary>
public sealed record ExponentialDistribution(double Mean) : Distribution
{
    public double Location { get; init; }

    internal override void Validate(string name)
    {
        Positive(Mean, name, nameof(Mean));
        Nonnegative(Location, name, nameof(Location));
    }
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

/// <summary>How a table of values and weights turns into draws (FlexSim's dempirical, empirical, cempirical).</summary>
public enum EmpiricalInterpolation
{
    /// <summary>Exactly one of the listed values.</summary>
    None,
    /// <summary>Uniform from each value to the next one; the last row gives its value exactly.</summary>
    ToNext,
    /// <summary>Uniform from the previous value (zero before the first row) to each value.</summary>
    FromPrevious
}

/// <summary>
/// Table of values with weights. By default each value is drawn with probability proportional to its
/// weight; <see cref="Interpolation"/> spreads each weight uniformly over a stretch instead, and then the
/// values must go from smaller to larger.
/// </summary>
public sealed record EmpiricalDistribution : Distribution
{
    public EmpiricalDistribution(params EmpiricalPoint[] points)
    {
        ArgumentNullException.ThrowIfNull(points);
        Points = Array.AsReadOnly((EmpiricalPoint[])points.Clone());
    }

    public ReadOnlyCollection<EmpiricalPoint> Points { get; }

    public EmpiricalInterpolation Interpolation { get; init; }

    internal override void Validate(string name)
    {
        if (!Enum.IsDefined(Interpolation))
            throw new ArgumentOutOfRangeException(name, Interpolation, "Unknown empirical interpolation.");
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
        if (Interpolation != EmpiricalInterpolation.None)
            for (var i = 1; i < Points.Count; i++)
                if (Points[i].Value < Points[i - 1].Value)
                    throw new ArgumentException(
                        "En una tabla empírica continua los valores van de menor a mayor: ordena las filas.", name);
    }

    public bool Equals(EmpiricalDistribution? other) =>
        other is not null && Interpolation == other.Interpolation && Points.SequenceEqual(other.Points);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Interpolation);
        foreach (var point in Points) hash.Add(point);
        return hash.ToHashCode();
    }
}

/// <summary>
/// One of the families in <see cref="DistributionFamilies"/>, with its parameters in FlexSim's order.
/// Families unbounded below are redrawn while the value is negative, like the normal.
/// </summary>
public sealed record ParametricDistribution : Distribution
{
    private readonly double[] _parameters;

    public ParametricDistribution(DistributionFamily family, params double[] parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var info = DistributionFamilies.Info(family);
        if (parameters.Length != info.Parameters.Length)
            throw new ArgumentException($"{info.Label} needs {info.Parameters.Length} parameters.", nameof(parameters));
        Family = family;
        _parameters = (double[])parameters.Clone();
        Parameters = Array.AsReadOnly(_parameters);
    }

    public DistributionFamily Family { get; }

    public ReadOnlyCollection<double> Parameters { get; }

    public ReadOnlySpan<double> AsSpan() => _parameters;

    internal override void Validate(string name)
    {
        if (DistributionFamilies.Problem(Family, _parameters, forTimes: true) is { } problem)
            throw new ArgumentException($"{DistributionFamilies.Info(Family).Label}: {problem}", name);
    }

    public bool Equals(ParametricDistribution? other) =>
        other is not null && Family == other.Family && _parameters.AsSpan().SequenceEqual(other._parameters);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Family);
        foreach (var value in _parameters) hash.Add(value);
        return hash.ToHashCode();
    }
}
