using System.Globalization;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using FotoDuzenleyici.Desktop.Shell;

namespace FotoDuzenleyici.Tests;

public class ConvertersTests
{
    public sealed class Box { public int N { get; set; } }

    [AvaloniaFact]
    public void Converters_TurkishCulture()
    {
        var old = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
            Assert.Equal("214,2 GB", new BytesConverter().Convert(230_000_000_000L, typeof(string), null, CultureInfo.CurrentCulture));
            var tb = new TextBlock { DataContext = new Box { N = 12458 } };
            tb.Bind(TextBlock.TextProperty, new Binding(nameof(Box.N)) { StringFormat = "{0:N0}" });
            var w = Ui.Show(new Window { Content = tb });
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("12.458", tb.Text);
            w.Close();
        }
        finally { CultureInfo.CurrentCulture = old; }
    }

    [AvaloniaFact]
    public void HasValue_EmptyStringAndZeroAreFalse()
    {
        var c = new HasValueConverter();
        Assert.Equal(false, c.Convert("", typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.Equal(false, c.Convert(0, typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.Equal(true, c.Convert("x", typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.Equal(true, c.Convert(null, typeof(bool), "!", CultureInfo.InvariantCulture));
    }

    [AvaloniaFact]
    public void Equals_NotPrefixInverts()
    {
        var c = new EqualsConverter();
        Assert.Equal(true, c.Convert("Review", typeof(bool), "Review", CultureInfo.InvariantCulture));
        Assert.Equal(false, c.Convert("Review", typeof(bool), "!Review", CultureInfo.InvariantCulture));
    }
}
