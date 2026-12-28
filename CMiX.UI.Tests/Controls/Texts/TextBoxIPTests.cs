// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using Xunit;

namespace CMiX.UI.Tests.Controls.Texts;

// TextBoxIP is one TextBox with IpAddressOnly. A full address goes to IPAddress, an address that is not full is refused on LostFocus.
public class TextBoxIPTests
{
    private sealed class Connection : INotifyPropertyChanged
    {
        private string ip = "127.0.0.1";

        public event PropertyChangedEventHandler? PropertyChanged;

        public string Ip
        {
            get => ip;
            set
            {
                ip = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Ip)));
            }
        }
    }

    private sealed class Shown
    {
        public required Window Window { get; init; }
        public required TextBoxIP Ip { get; init; }
        public required TextBox Address { get; init; }
        public required TextBox Other { get; init; }
        public required Connection Connection { get; init; }
    }

    private static Shown Show()
    {
        var connection = new Connection();
        var ip = new TextBoxIP();
        ip.Bind(TextBoxIP.IPAddressProperty, new Binding(nameof(Connection.Ip)) { Mode = BindingMode.TwoWay });
        var other = new TextBox();
        var panel = new StackPanel { DataContext = connection, Width = 200 };
        panel.Children.Add(ip);
        panel.Children.Add(new ContentCaptioned { Caption = "Port", Content = other });
        var window = TestWindow.Show(panel, 300, 200);
        var address = Assert.Single(ip.GetVisualDescendants().OfType<TextBox>());
        return new Shown { Window = window, Ip = ip, Address = address, Other = other, Connection = connection };
    }

    private static void Focus(Control control)
    {
        control.Focus();
        Dispatcher.UIThread.RunJobs();
    }

    // Each key goes in alone, as the user types it.
    private static void Type(Window window, string keys)
    {
        foreach (var key in keys)
            window.KeyTextInput(key.ToString());
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Show_AnAddress_ShowsItInTheOneTextBox()
    {
        var shown = Show();
        Assert.Equal("127.0.0.1", shown.Address.Text);
    }

    [AvaloniaFact]
    public void IPAddress_ChangesInTheSource_ShowsTheNewAddress()
    {
        var shown = Show();
        shown.Connection.Ip = "10.0.0.2";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("10.0.0.2", shown.Address.Text);
    }

    [AvaloniaFact]
    public void Type_AFullAddress_GoesToTheSource()
    {
        var shown = Show();
        Focus(shown.Address);
        shown.Address.SelectAll();
        Type(shown.Window, "192.168.1.10");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("192.168.1.10", shown.Address.Text);
        Assert.Equal("192.168.1.10", shown.Connection.Ip);
    }

    [AvaloniaFact]
    public void Type_AKeyThatBreaksTheAddress_IsRefused()
    {
        var shown = Show();
        Focus(shown.Address);
        shown.Address.SelectAll();
        Type(shown.Window, "192.1a68 ");
        Type(shown.Window, ".300");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("192.168.30", shown.Address.Text);
    }

    // An error of an async void reaches the dispatcher only when a job of the dispatcher starts it.
    private static void Paste(TextBox address)
    {
        Dispatcher.UIThread.Post(address.Paste);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Paste_AClipboardThatFailsTwice_KeepsTheAddressAndTheNextPasteWorks()
    {
        var shown = Show();
        var clipboard = new FakeClipboard { Text = "10.0.0.2", Error = new TimeoutException("busy") };
        ClipboardText.SetClipboard(shown.Window, clipboard);
        var errors = new List<string>();
        shown.Window.AddHandler(ClipboardText.FailedEvent, (_, e) => errors.Add(e.Error));
        Focus(shown.Address);
        shown.Address.SelectAll();

        Paste(shown.Address);
        Paste(shown.Address);
        Assert.Equal(["busy", "busy"], errors);
        Assert.Equal("127.0.0.1", shown.Address.Text);

        clipboard.Error = null;
        Paste(shown.Address);

        Assert.Equal("10.0.0.2", shown.Address.Text);
        Assert.Equal(2, errors.Count);
    }

    [AvaloniaFact]
    public void LostFocus_AnAddressThatIsNotFull_PutsBackTheLastFullAddress()
    {
        var shown = Show();
        Focus(shown.Address);
        shown.Address.Text = "192.168.";
        Focus(shown.Other);
        Assert.Equal("127.0.0.1", shown.Address.Text);
        Assert.Equal("127.0.0.1", shown.Connection.Ip);
    }

    [AvaloniaFact]
    public void Show_TheOneTextBox_HasTheHeightOfATextBox()
    {
        var shown = Show();
        Assert.Equal(shown.Other.Bounds.Height, shown.Address.Bounds.Height);
    }
}
