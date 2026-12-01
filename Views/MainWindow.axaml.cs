// TODO: Some other Links exist that I haven't used myself, look into these and add ways to test them.
    // EnergyLink (looking into the docs for this only managed to confuse me.) | Uses DataStorage rather than a Bounce Packet.
    // Gifting (probably too specialised to really test here?) | Uses DataStorage rather than a Bounce Packet.
    // MoveLink (this was apparently an April Fools thing, but might be worth having for the hell of it?)
    // Grouped DeathLink (would probably be incorporated into the standard DeathLink tester?)
    // BreathLink (probably have the same empty/null string test as DeathLink, as the cause is a string.)
using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.BounceFeatures.DeathLink;
using Archipelago.MultiClient.Net.Packets;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;

namespace Archipelago_Link_Tester.Views;

public partial class MainWindow : Window
{
    private readonly Settings settings = new();

    // Set up the session and DeathLink variables.
    public ArchipelagoSession session;
    public DeathLinkService deathLink;

    public MainWindow()
    {
        // Load the settings JSON if it exists.
        if (File.Exists($@"{AppContext.BaseDirectory}\settings.json"))
            settings = JsonConvert.DeserializeObject<Settings>(File.ReadAllText($@"{AppContext.BaseDirectory}\settings.json"));

        InitializeComponent();

        // Fill in the connection settings text boxes.
        TextBox_Connection_Address.Text = settings.ServerAddress;
        TextBox_Connection_Slot.Text = settings.SlotName;
        TextBox_Connection_Password.Text = settings.Password;
    }

    // Update the settings when they're changed in the UI.
    private void UpdateServerAddress(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => settings.ServerAddress = TextBox_Connection_Address.Text;
    private void UpdateSlotName(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => settings.SlotName = TextBox_Connection_Slot.Text;
    private void UpdatePassword(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => settings.Password = TextBox_Connection_Password.Text;

    private void Connect(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        // Create the session and try to log in to it.
        session = ArchipelagoSessionFactory.CreateSession(settings.ServerAddress);
        LoginResult connectionResult = session.TryConnectAndLogin("Link Tester", settings.SlotName, Archipelago.MultiClient.Net.Enums.ItemsHandlingFlags.AllItems, null, null, null, settings.Password, true);

        // If we fail to connect, then display the errors and return.
        // TODO: Avalonia doesn't have a fucking message box for some reason. Put something in to the display the errors...
        if (!connectionResult.Successful)
        {
            return;
        }

        // Save the settings JSON.
        File.WriteAllText($@"{AppContext.BaseDirectory}\settings.json", JsonConvert.SerializeObject(settings, Formatting.Indented));
        
        // Create the DeathLink service.
        deathLink = session.CreateDeathLinkService();

        // Set our tags.
        session.ConnectionInfo.UpdateConnectionOptions(
        [
            .. session.ConnectionInfo.Tags,
            .. new string[5] { "TrapLink", "DeathLink", "RingLink", "SharedDamage", "KnockbackLink" }
        ]);

        // Create the event handler for packet receives.
        session.Socket.PacketReceived += Socket_PacketReceived;

        // Disable the connection settings tab and open the side bar.
        UI_ConnectionSettings.IsEnabled = false;
        UI_Sidebar.IsEnabled = true;
        UI_Sidebar.IsExpanded = true;

        // Change the window title to show our connection.
        Title = $"Connected to {settings.ServerAddress} as {settings.SlotName}.";
    }

    // Listen for packets, specifically Bounce Packets.
    private void Socket_PacketReceived(ArchipelagoPacketBase packet)
    {
        try
        {
            switch (packet)
            {
                case BouncedPacket bouncedPacket:
                    // Compile the keys and their respective values into a string array.
                    List<string> packetData = [];
                    foreach (var data in bouncedPacket.Data)
                        packetData.Add($"\t{data.Key}: {data.Value}");

                    string packetContents = $"Packet with tags: '{String.Join(", ", bouncedPacket.Tags)}' has the following data:\r\n" + String.Join("\r\n", packetData);

                    // Add an entry to the ListBox in the Bounce Viewer tab with our information and select it so the UI scrolls to it.
                    this.Dispatcher.Invoke(() =>
                    {
                        ListBox_Bounce_Viewer.Items.Add(packetContents);
                        ListBox_Bounce_Viewer.SelectedItem = packetContents;
                    });
                    break;
            }
        }
        catch
        {

        }
    }

    private void Sidebar_Button_Clicked(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        static void TogglePanel(Control panel, bool visible)
        {
            panel.IsVisible = visible;
            panel.IsEnabled = visible;
        }

        TogglePanel(UI_ConnectionSettings, false);
        TogglePanel(UI_DeathLink, false);
        TogglePanel(UI_RingLink, false);
        TogglePanel(UI_TrapLink, false);
        TogglePanel(UI_DamageLink, false);
        TogglePanel(UI_KnockbackLink, false);
        TogglePanel(UI_BounceViewer, false);

        var _sender = (sender as Control).Name;

        switch (_sender)
        {
            case "Sidebar_ConnectionSettings": UI_ConnectionSettings.IsVisible = true; break;
            case "Sidebar_DeathLink": TogglePanel(UI_DeathLink, true); break;
            case "Sidebar_RingLink": TogglePanel(UI_RingLink, true); break;
            case "Sidebar_TrapLink": TogglePanel(UI_TrapLink, true); break;
            case "Sidebar_DamageLink": TogglePanel(UI_DamageLink, true); break;
            case "Sidebar_KnockbackLink": TogglePanel(UI_KnockbackLink, true); break;
            case "Sidebar_Viewer": TogglePanel(UI_BounceViewer, true); break;
            default: throw new NotImplementedException();
        }

        UI_Sidebar.IsExpanded = false;
    }

    private void DeathLinkNullToggle(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (CheckBox_DeathLink_Null.IsChecked.Value) TextBox_DeathLink_Cause.IsEnabled = false;
        else TextBox_DeathLink_Cause.IsEnabled = true;
    }
    private void SendDeathLink(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (!CheckBox_DeathLink_Null.IsChecked.Value) deathLink.SendDeathLink(new DeathLink(session.Players.GetPlayerName(session.ConnectionInfo.Slot), TextBox_DeathLink_Cause.Text));
        else deathLink.SendDeathLink(new DeathLink(session.Players.GetPlayerName(session.ConnectionInfo.Slot), null));
    }

    private void SendRingLink(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        BouncePacket packet = new()
        {
            Tags = ["RingLink"],
            Data = new()
            {
                { "time", (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds },
                { "source", session.ConnectionInfo.Slot },
                { "amount", Numeric_RingLink_Count.Value }
            }
        };
        session.Socket.SendPacket(packet);
    }

    // TODO: Maybe not do anything if the trap name textbox is left empty?
    private void SendTrapLink(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        BouncePacket packet = new()
        {
            Tags = ["TrapLink"],
            Data = new()
            {
                { "time", (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds },
                { "source", session.Players.GetPlayerName(session.ConnectionInfo.Slot) },
                { "trap_name", TextBox_TrapLink_Name.Text }
            }
        };
        session.Socket.SendPacket(packet);
    }

    private void SendDamageLink(object sender, RoutedEventArgs e)
    {
        BouncePacket packet = new()
        {
            Tags = ["SharedDamage"],
            Data = new()
            {
                { "time", (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds },
                { "source", session.Players.GetPlayerName(session.ConnectionInfo.Slot) },
                { "uuid", Guid.NewGuid() },
                { "damage_points", Numeric_DamageLink_Amount.Value }
            }
        };
        session.Socket.SendPacket(packet);
    }

    private void SendKnockbackLink(object sender, RoutedEventArgs e)
    {
        string? cause = TextBox_KnockbackLink_Cause.Text;
        if (CheckBox_KnockbackLink_Null.IsChecked.Value)
            cause = null;

        BouncePacket packet = new()
        {
            Tags = ["KnockbackLink"],
            Data = new()
            {
                { "time", (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds },
                { "source", session.Players.GetPlayerName(session.ConnectionInfo.Slot) },
                { "uuid", Guid.NewGuid() },
                { "cause", cause },
                { "value", JToken.FromObject(new Dictionary<string, float>
                    {
                        { "x", (float)Numeric_KnockbackLink_X.Value },
                        { "y", (float)Numeric_KnockbackLink_Y.Value },
                        { "z", (float)Numeric_KnockbackLink_Z.Value }
                    })
                }
            }
        };
        session.Socket.SendPacket(packet);
    }
}