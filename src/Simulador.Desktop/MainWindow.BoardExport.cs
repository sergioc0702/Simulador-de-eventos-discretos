using System.IO;
using System.Net;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Simulador.Desktop.Controls;
using Simulador.Desktop.ViewModels;

namespace Simulador.Desktop;

public partial class MainWindow
{
    private void ExportBoard(CardReading? row)
    {
        var dialog = new SaveFileDialog
        {
            Filter = row == null ? "Informe HTML|*.html" : "Imagen PNG|*.png",
            FileName = row == null ? "Tablero" : "Indicador"
        };
        if (dialog.ShowDialog(this) != true) return;
        if (row == null) File.WriteAllText(dialog.FileName, BoardReport(), Encoding.UTF8);
        else File.WriteAllBytes(dialog.FileName, TileImage(row));
        _viewModel.Inform("Archivo guardado en " + dialog.FileName);
    }

    internal string BoardReport()
    {
        var name = WebUtility.HtmlEncode(_viewModel.ActiveBoard);
        var html = new StringBuilder($"<!doctype html><html lang='es'><meta charset='utf-8'><title>{name}</title>" +
            "<style>body{font:16px system-ui;color:#003841;background:#eff4f6;margin:4%}main{display:flex;flex-wrap:wrap;gap:16px}" +
            "img{width:450px;max-width:100%;border-radius:8px;break-inside:avoid}</style>" +
            $"<h1>{name}</h1><p>{WebUtility.HtmlEncode(_viewModel.Project.Name)} · {WebUtility.HtmlEncode(_viewModel.BoardCaption)}</p><main>");
        foreach (var row in _viewModel.CardValues)
        {
            var alt = WebUtility.HtmlEncode($"{row.Card.NodeId} · {row.Card.Title} · {row.Value}");
            html.Append($"<img alt='{alt}' src='data:image/png;base64,{Convert.ToBase64String(TileImage(row))}'>");
        }
        return html.Append("</main></html>").ToString();
    }

    private static byte[] TileImage(CardReading row)
    {
        var content = new StackPanel { Width = 450, Background = Brushes.White };
        void Label(string value, double size) => content.Children.Add(new TextBlock
        {
            Text = value, FontSize = size, Foreground = Brushes.DarkSlateGray,
            Margin = new Thickness(16, 6, 16, 6), TextWrapping = TextWrapping.Wrap
        });
        Label(row.Card.NodeId + " · " + row.Card.Title, 16);
        Label(row.Value, 25);
        if (row.HasChart)
        {
            content.Children.Add(new DashboardPlot { Height = row.Card.Height, Card = row.Card, Samples = row.Samples, Margin = new Thickness(16,0,16,0) });
            Label(row.ChartNote, 12);
        }
        content.Measure(new Size(450, double.PositiveInfinity));
        content.Arrange(new Rect(content.DesiredSize));
        content.UpdateLayout();
        var image = new RenderTargetBitmap(900, (int)Math.Ceiling(content.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32);
        image.Render(content);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var output = new MemoryStream();
        encoder.Save(output);
        return output.ToArray();
    }
}
