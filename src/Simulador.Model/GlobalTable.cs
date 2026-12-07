using Simulador.Model.Expressions;

namespace Simulador.Model;

public sealed class GlobalTable
{
    public GlobalTable(string name, IReadOnlyList<IReadOnlyList<double>> rows)
    {
        if (string.IsNullOrWhiteSpace(name) || !ExpressionParser.IsIdentifier(name))
            throw new ArgumentException("Usa un nombre de tabla que sea un identificador.");
        if (rows is null || rows.Count == 0 || rows[0] is not { Count: > 0 } first ||
            rows.Any(row => row is null || row.Count != first.Count || row.Any(value => !double.IsFinite(value))))
            throw new ArgumentException("La tabla debe contener filas del mismo ancho con números finitos.");
        Name = name;
        Rows = Array.AsReadOnly(rows.Select(row => (IReadOnlyList<double>)Array.AsReadOnly(row.ToArray())).ToArray());
    }

    public string Name { get; }
    public IReadOnlyList<IReadOnlyList<double>> Rows { get; }

    public double Read(double row, double column)
    {
        if (!(row >= 1 && row <= Rows.Count && row == Math.Truncate(row) &&
            column >= 1 && column <= Rows[0].Count && column == Math.Truncate(column))) return double.NaN;
        return Rows[(int)row - 1][(int)column - 1];
    }

    public ArrivalTable AsArrivals()
    {
        if (Rows[0].Count is not (2 or 3))
            throw new ArgumentException($"La tabla «{Name}» necesita tiempo y cantidad, y admite el tipo como tercera columna.");
        var previous = 0d;
        var arrivals = new List<ArrivalRow>(Rows.Count);
        foreach (var row in Rows)
        {
            if (row[0] < previous || row[1] != Math.Truncate(row[1]) || row[1] is < 1 or > ArrivalTable.MaxQuantity)
                throw new ArgumentException($"Revisa la fila {arrivals.Count + 1} de «{Name}». Usa tiempos ordenados y cantidades enteras positivas.");
            int? type = null;
            if (row.Count == 3)
            {
                if (row[2] != Math.Truncate(row[2]) || row[2] is < 1 or > int.MaxValue)
                    throw new ArgumentException($"Revisa el tipo en la fila {arrivals.Count + 1} de «{Name}».");
                type = (int)row[2];
            }
            arrivals.Add(new(row[0], (int)row[1], type));
            previous = row[0];
        }
        var table = new ArrivalTable(arrivals);
        table.Validate();
        return table;
    }
}
