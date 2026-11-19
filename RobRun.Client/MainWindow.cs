using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RobRun.Client.Features.Me.UI;

namespace RobRun.Client;

public sealed class MainWindow : Window
{
    public MainWindow()
    {
        Title = "RobRun — эталон П1–П3";
        Width = 1280;
        Height = 900;
        Background = new SolidColorBrush(Color.Parse("#121212"));
        Content = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,*"),
            Children =
            {
                new PlayerColumn("Игрок слева", "hikkanikita"),
                Column(new PlayerColumn("Игрок справа", "gribnarik"), 1)
            }
        };
    }

    private static Control Column(Control control, int column)
    {
        Grid.SetColumn(control, column);
        return control;
    }
}
