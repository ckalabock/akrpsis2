using System.Collections.ObjectModel;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace NetworkConnectionAnalyzer;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<InterfaceEntry> _interfaces = [];
    private readonly ObservableCollection<string> _historyEntries = [];
    private readonly string _historyFilePath = Path.Combine(AppContext.BaseDirectory, "url-history.txt");

    public MainWindow()
    {
        InitializeComponent();
        InterfaceListBox.ItemsSource = _interfaces;
        HistoryListBox.ItemsSource = _historyEntries;
        LoadInterfaces();
        LoadHistory();

        if (_interfaces.Count > 0)
        {
            InterfaceListBox.SelectedIndex = 0;
        }
    }

    private void LoadInterfaces()
    {
        _interfaces.Clear();

        foreach (NetworkInterface networkInterface in NetworkInterface.GetAllNetworkInterfaces().OrderBy(item => item.Name))
        {
            _interfaces.Add(new InterfaceEntry(networkInterface));
        }

        if (_interfaces.Count == 0)
        {
            InterfaceInfoTextBox.Text = "No network interfaces were found.";
        }
    }

    private void LoadHistory()
    {
        if (!File.Exists(_historyFilePath))
        {
            return;
        }

        foreach (string line in File.ReadAllLines(_historyFilePath, Encoding.UTF8).Reverse())
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                _historyEntries.Add(line);
            }
        }
    }

    private void InterfaceListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (InterfaceListBox.SelectedItem is not InterfaceEntry entry)
        {
            InterfaceInfoTextBox.Clear();
            return;
        }

        InterfaceInfoTextBox.Text = BuildInterfaceDetails(entry.NetworkInterface);
    }

    private async void AnalyzeUrlButton_Click(object sender, RoutedEventArgs e)
    {
        string input = UrlTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(input))
        {
            UrlResultTextBox.Text = "Enter a URL to analyze.";
            return;
        }

        if (!Uri.TryCreate(input, UriKind.Absolute, out Uri? uri))
        {
            UrlResultTextBox.Text = "The entered value is not a valid absolute URL.";
            return;
        }

        UrlResultTextBox.Text = "Analysis is in progress...";
        UrlResultTextBox.Text = await AnalyzeUriAsync(uri);
        SaveHistory(input);
    }

    private async Task<string> AnalyzeUriAsync(Uri uri)
    {
        StringBuilder builder = new();
        builder.AppendLine($"Original URL: {uri.AbsoluteUri}");
        builder.AppendLine($"Scheme: {uri.Scheme}");
        builder.AppendLine($"Host: {uri.Host}");
        builder.AppendLine($"Port: {uri.Port}");
        builder.AppendLine($"Path: {uri.AbsolutePath}");
        builder.AppendLine($"Query: {FormatOptionalValue(uri.Query)}");
        builder.AppendLine($"Fragment: {FormatOptionalValue(uri.Fragment)}");
        builder.AppendLine();

        try
        {
            IPHostEntry hostEntry = await Dns.GetHostEntryAsync(uri.Host);
            builder.AppendLine($"DNS host name: {hostEntry.HostName}");
            builder.AppendLine("DNS addresses:");

            foreach (IPAddress address in hostEntry.AddressList)
            {
                builder.AppendLine($"- {address} ({GetAddressType(address)})");
            }
        }
        catch (Exception exception)
        {
            builder.AppendLine($"DNS information error ({exception.Message})");
        }

        builder.AppendLine();
        builder.AppendLine($"Host availability (ping): {await PingHostAsync(uri.Host)}");
        return builder.ToString();
    }

    private void SaveHistory(string url)
    {
        string entry = $"{DateTime.Now:dd.MM.yyyy HH:mm:ss} | {url}";
        File.AppendAllLines(_historyFilePath, [entry], Encoding.UTF8);
        _historyEntries.Insert(0, entry);
    }

    private static string BuildInterfaceDetails(NetworkInterface networkInterface)
    {
        IPInterfaceProperties properties = networkInterface.GetIPProperties();
        StringBuilder builder = new();
        builder.AppendLine($"Name: {networkInterface.Name}");
        builder.AppendLine($"Description: {networkInterface.Description}");
        builder.AppendLine($"IP addresses: {BuildAddressList(properties.UnicastAddresses)}");
        builder.AppendLine($"Subnet masks: {BuildMaskList(properties.UnicastAddresses)}");
        builder.AppendLine($"MAC address: {FormatMacAddress(networkInterface.GetPhysicalAddress())}");
        builder.AppendLine($"Connection status: {networkInterface.OperationalStatus}");
        builder.AppendLine($"Connection speed: {networkInterface.Speed / 1_000_000} Mbps");
        builder.AppendLine($"Interface type: {networkInterface.NetworkInterfaceType}");
        return builder.ToString();
    }

    private static string BuildAddressList(UnicastIPAddressInformationCollection addresses)
    {
        if (addresses.Count == 0)
        {
            return "Not available";
        }

        return string.Join(", ", addresses.Select(item => item.Address.ToString()));
    }

    private static string BuildMaskList(UnicastIPAddressInformationCollection addresses)
    {
        if (addresses.Count == 0)
        {
            return "Not available";
        }

        return string.Join(", ", addresses.Select(item => item.IPv4Mask is null ? "Not applicable" : item.IPv4Mask.ToString()));
    }

    private static string FormatMacAddress(PhysicalAddress physicalAddress)
    {
        byte[] bytes = physicalAddress.GetAddressBytes();
        return bytes.Length == 0 ? "Not available" : string.Join("-", bytes.Select(item => item.ToString("X2")));
    }

    private static string FormatOptionalValue(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? "Not available" : value;
    }

    private static async Task<string> PingHostAsync(string host)
    {
        using Ping ping = new();

        try
        {
            PingReply reply = await ping.SendPingAsync(host, 2000);
            return reply.Status == IPStatus.Success
                ? $"host is reachable, round-trip time {reply.RoundtripTime} ms"
                : $"host is unreachable, status {reply.Status}";
        }
        catch (Exception exception)
        {
            return $"check failed ({exception.Message})";
        }
    }

    private static string GetAddressType(IPAddress address)
    {
        if (IPAddress.IsLoopback(address))
        {
            return "loopback";
        }

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            byte[] bytes = address.GetAddressBytes();

            if (bytes[0] == 10 ||
                bytes[0] == 127 ||
                bytes[0] == 169 && bytes[1] == 254 ||
                bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31 ||
                bytes[0] == 192 && bytes[1] == 168)
            {
                return "local";
            }
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6 &&
            (address.IsIPv6LinkLocal || address.IsIPv6SiteLocal || address.IsIPv6UniqueLocal))
        {
            return "local";
        }

        return "public";
    }

    private sealed class InterfaceEntry(NetworkInterface networkInterface)
    {
        public string DisplayName { get; } = $"{networkInterface.Name} ({networkInterface.NetworkInterfaceType})";

        public NetworkInterface NetworkInterface { get; } = networkInterface;
    }
}
