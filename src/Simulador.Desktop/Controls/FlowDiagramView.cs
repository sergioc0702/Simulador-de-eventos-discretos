using System.Windows;
using System.Windows.Media;
using Simulador.Application.Analysis;

namespace Simulador.Desktop.Controls;

public sealed class FlowDiagramView : CourseDrawing
{
    protected override void Draw(DrawingContext context)
    {
        if (Data is not FlowDiagram { Links.Count: > 0 } diagram) return;
        var columns = diagram.Nodes.GroupBy(node => node.Depth).ToArray();
        var last = Math.Max(1, columns.Max(column => column.Key));
        var maximum = Math.Max(1, diagram.Nodes.Max(node => node.Count));
        var sharedScale = Math.Min(50, (ActualHeight - 25) / columns.Max(column => column.Count()) * 0.65) / maximum;
        var track = Math.Max(0, ActualWidth - 175);
        var boxes = new Dictionary<string, Rect>(StringComparer.Ordinal);
        foreach (var column in columns)
        {
            var gap = (ActualHeight - 18) / column.Count();
            var index = 0;
            foreach (var node in column)
            {
                var midpoint = 9 + (index++ + 0.5) * gap;
                var height = Math.Max(2, node.Count * sharedScale);
                boxes[node.Id] = new Rect(28 + track * column.Key / last, midpoint - height / 2, 10, height);
            }
        }

        var counts = diagram.Nodes.ToDictionary(node => node.Id, node => node.Count, StringComparer.Ordinal);
        var outgoing = diagram.Links.GroupBy(link => link.From).ToDictionary(group => group.Key, group => group.Sum(link => link.Count));
        var outgoingUsed = new Dictionary<string, long>();
        var incomingUsed = new Dictionary<string, long>();
        foreach (var link in diagram.Links)
        {
            var from = boxes[link.From];
            var to = boxes[link.To];
            var y1 = from.Top + from.Height * (outgoingUsed.GetValueOrDefault(link.From) + link.Count / 2.0) / outgoing[link.From];
            var y2 = to.Top + to.Height * (incomingUsed.GetValueOrDefault(link.To) + link.Count / 2.0) / Math.Max(1, counts[link.To]);
            outgoingUsed[link.From] = outgoingUsed.GetValueOrDefault(link.From) + link.Count;
            incomingUsed[link.To] = incomingUsed.GetValueOrDefault(link.To) + link.Count;
            var middle = (from.Right + to.Left) / 2;
            var curve = new StreamGeometry();
            using (var path = curve.Open())
            {
                path.BeginFigure(new(from.Right, y1), isFilled: false, isClosed: false);
                path.BezierTo(new(middle, y1), new(middle, y2), new(to.Left, y2), isStroked: true, isSmoothJoin: true);
            }
            var ribbon = Math.Max(1, link.Count * sharedScale);
            context.DrawGeometry(null, Stroke("#A7BDCA", ribbon), curve);
            Hit(new Rect(middle - 6, (y1 + y2) / 2 - Math.Max(5, ribbon / 2), 12, Math.Max(10, ribbon)),
                $"{link.From} → {link.To}\n{link.Count:N0} piezas");
        }

        foreach (var node in diagram.Nodes)
        {
            var box = boxes[node.Id];
            context.DrawRectangle(SeriesBrush("#1F6FB2"), null, box);
            var width = track / last - 14;
            if (node.Depth == last) width = ActualWidth - box.Right - 10;
            Text(context, node.Id, box.Right + 4, box.Top + box.Height / 2 - 8, width);
            Hit(box, $"{node.Id} · {node.Count:N0} piezas");
        }
    }
}
