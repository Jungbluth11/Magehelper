using System.Text.Json;
using CommunityToolkit.Mvvm.Messaging;
using Magehelper.Helper;
using Magehelper.Messages;
using Magehelper.Models;
using Magehelper.ViewModels.Controls;
using Magehelper.ViewModels.Dialogs;
using Magehelper.ViewModels.Pages;
using Magehelper.ViewModels.Tabs;
using Microsoft.UI.Xaml;
using NUnit.Framework;
using Windows.Storage;

namespace Magehelper.Tests;

[TestFixture]
[NonParallelizable]
public class SettingsIntegrationTests
{
    [SetUp]
    public void SetUp()
    {
#if !DEBUG
        Assert.Ignore("Settings uses the real local application directory outside Debug builds.");
#endif
        Core.Instance.ResetTool();
        Settings settings = Settings.Instance;

        Assert.That(settings.BaseSettingsPath, Is.EqualTo(Path.Combine(AppContext.BaseDirectory, "BaseSettings")));

        settings.LoadConfig(string.Empty);
        settings.Theme = ElementTheme.Light;
        settings.SettingsChanged = false;
    }

    [TearDown]
    public void TearDown()
    {
#if DEBUG
        Settings settings = Settings.Instance;
        settings.LoadConfig(string.Empty);
        settings.SetCurrentConfig();
        settings.Theme = ElementTheme.Light;
        settings.SettingsChanged = false;
        settings.ChangeTraditionArtifactTabName = false;
        Core.Instance.ResetTool();
        _configDirectory?.Delete(true);
        _configDirectory = null;
#endif
    }

    private DirectoryInfo? _configDirectory;

    [Test]
    public void BaseConfigLoadsAllArtifactAndTabSettings()
    {
        Settings settings = Settings.Instance;

        Assert.That(settings.ArtifactFiles, Has.Length.EqualTo(6));
        Assert.That(SettingsHelper.ArtifactSpells.Values.All(spells => spells.Length > 0), Is.True);
        Assert.That(settings.GetTabSettings().Select(tab => tab.TabName), Is.EqualTo(settings.DefaultTabs));
        Assert.That(settings.DefaultTabs, Has.Length.EqualTo(9));
        Assert.That(settings.SpellStoragePoints, Is.EqualTo(20));
        Assert.That(settings.UseHeldentoolNames, Is.False);
    }

    [Test]
    public void NewConfigCopiesAllRequiredFiles()
    {
        Settings settings = Settings.Instance;
        string name = $"Test-{Guid.NewGuid():N}";
        _configDirectory = new(settings.AddConfig(name));

        Assert.That(_configDirectory.GetFiles().Select(file => file.Name),
            Is.EquivalentTo(settings.ArtifactFiles.Append("appSettings.json").Append("tabSettings.json")));

        Assert.That(settings.ConfigNames, Does.Contain(name));
    }

    [Test]
    public void SaveConfigPersistsFlagsSpellCostAndTabSelections()
    {
        Settings settings = Settings.Instance;
        _configDirectory = new(settings.AddConfig($"Test-{Guid.NewGuid():N}"));
        settings.CurrentSettingsPath = _configDirectory.FullName;
        settings.SpellStoragePoints = 30;
        settings.AllowRemoveSpells = true;
        settings.AutoInstallUpdates = true;
        settings.StaffSpells[0].Cost = 9;
        settings.TabSettings[0].ShowTab = false;
        settings.SettingsChanged = true;
        settings.SaveConfigFile();

        AppSettings persisted = JsonSerializer.Deserialize<AppSettings>(
            File.ReadAllText(Path.Combine(_configDirectory.FullName, "appSettings.json")));

        ArtifactSpell[] spells = JsonSerializer.Deserialize<ArtifactSpell[]>(
            File.ReadAllText(Path.Combine(_configDirectory.FullName, "staff.json")))!;

        Assert.That(persisted.SpellStoragePoints, Is.EqualTo(30));
        Assert.That(persisted.AllowRemoveSpells, Is.True);
        Assert.That(persisted.AutoInstallUpdates, Is.True);
        Assert.That(spells[0].Cost, Is.EqualTo(9));
        Assert.That(settings.GetTabSettings()[0].ShowTab, Is.False);
        Assert.That(settings.SettingsChanged, Is.False);

        settings.SetCurrentConfig();

        Assert.That(settings.CurrentConfigName, Is.EqualTo(_configDirectory.Name));
        Assert.That(ApplicationData.Current.LocalSettings.Values["CurrentSettingsPath"], Is.EqualTo(_configDirectory.FullName));
    }

    [Test]
    public void SettingsPageUpdatesModelAndCustomCosts()
    {
        Settings settings = Settings.Instance;
        SettingsPageViewModel page = new();

        try
        {
            Assert.That(page.HomeBrewTabs, Has.Count.EqualTo(6));

            page.AllowRemoveSpells = true;
            page.AutoinstallUpdates = true;
            page.CheckForUpdates = false;
            page.WarnOtherVersionFiles = true;
            page.IsDarkTheme = true;

            Assert.That(settings.AllowRemoveSpells, Is.True);
            Assert.That(settings.AutoInstallUpdates, Is.True);
            Assert.That(settings.CheckForUpdates, Is.False);
            Assert.That(settings.WarnOtherVersionFiles, Is.True);
            Assert.That(settings.Theme, Is.EqualTo(ElementTheme.Dark));

            page.SetSpellCost(settings.StaffSpells[0].Name, 13);

            Assert.That(settings.StaffSpells[0].Cost, Is.EqualTo(13));

            page.SetTabSetting(settings.TabSettings[0].TabName, false);

            Assert.That(settings.TabSettings[0].ShowTab, Is.False);
            Assert.That(settings.SettingsChanged, Is.True);
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(page);
        }
    }

    [Test]
    public void ConfigDialogValidatesNameAndSendsCreationMessage()
    {
        Settings settings = Settings.Instance;
        AddConfigDialogViewModel dialog = new();

        Assert.That(dialog.AddCommand.CanExecute(null), Is.False);

        dialog.ConfigName = " ";

        Assert.That(dialog.AddCommand.CanExecute(null), Is.False);

        string configName = $"Test-{Guid.NewGuid():N}";
        dialog.ConfigName = configName;
        object recipient = new();
        string? received = null;
        WeakReferenceMessenger.Default.Register<ConfigAddedMessage>(recipient, (_, message) => received = message.Value);

        try
        {
            Assert.That(dialog.AddCommand.CanExecute(null), Is.True);

            dialog.AddCommand.Execute(null);
            _configDirectory = new(Path.Combine(settings.BaseSettingsPath, configName));

            Assert.That(received, Is.EqualTo(configName));
            Assert.That(_configDirectory.Exists, Is.True);
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(recipient);
        }
    }

    [Test]
    public void TraditionArtifactTabCreatesAllArtifactTypesAndUpdatesTabTitle()
    {
        Core core = Core.Instance;
        core.Bowl = null;
        core.BoneCub = null;
        core.CrystalBall = null;
        core.Staff = null;
        core.RingOfLife = null;
        core.ObsidianDagger = null;
        Settings.Instance.ChangeTraditionArtifactTabName = true;
        TabTraditionArtifactViewModel tab = new();

        try
        {
            tab.Receive(new AddTraditionArtifactMessage("Magierstab", new()
            {
                ["StaffLength"] = "Magierstab als Stab", ["StaffMaterial"] = "Normal", ["AdditionalPasp"] = "3"
            }));

            Assert.That(tab.TabName, Is.EqualTo("Magierstab"));
            Assert.That(core.Staff!.AfvRemain, Is.EqualTo(25));

            tab.Receive(new AddTraditionArtifactMessage("Kristallkugel",
                new() { ["CrystalBallMaterial"] = "Natürlicher Kristall" }));

            tab.Receive(new AddTraditionArtifactMessage("Alchemistenschale", new() { ["BowlMaterial"] = "Mondsilber" }));
            tab.Receive(new AddTraditionArtifactMessage("Knochenkeule", new() { ["BoneCubType"] = "Große Knochenkeule" }));
            tab.Receive(new AddTraditionArtifactMessage("Ring des Lebens", []));
            tab.Receive(new AddTraditionArtifactMessage("Vulkanglasdolch", []));

            Assert.That(tab.ArtifactControls, Has.Count.EqualTo(6));
            Assert.That(tab.CanAddArtifact, Is.False);
            Assert.That(tab.TabName, Is.EqualTo("Traditionsartefakte"));
            Assert.That(core.CrystalBall!.Material, Is.EqualTo(CrystalBallMaterial.NaturalCrystal));
            Assert.That(core.Bowl!.Material, Is.EqualTo(BowlMaterial.Mondsilber));
            Assert.That(core.BoneCub!.Type, Is.EqualTo("Große Knochenkeule"));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);

            foreach (TraditionArtifactControlViewModel control in tab.ArtifactControls)
            {
                WeakReferenceMessenger.Default.UnregisterAll(control);
            }

            core.Bowl = null;
            core.BoneCub = null;
            core.CrystalBall = null;
            core.Staff = null;
            core.RingOfLife = null;
            core.ObsidianDagger = null;
        }
    }

    [Test]
    public void SettingsPageSavesSelectedConfigurationAndPublishesNewConfigurationName()
    {
        Settings settings = Settings.Instance;
        string name = $"Test-{Guid.NewGuid():N}";
        _configDirectory = new(settings.AddConfig(name));
        SettingsPageViewModel page = new();

        try
        {
            page.Receive(new(name));

            Assert.That(page.ConfigNames, Does.Contain(name));

            page.CurrentConfigName = name;
            page.AllowRemoveSpells = true;
            page.SetTabSetting(settings.TabSettings[0].TabName, false);
            page.Save();

            AppSettings config = JsonSerializer.Deserialize<AppSettings>(
                File.ReadAllText(Path.Combine(_configDirectory.FullName, "appSettings.json")));

            Assert.That(config.AllowRemoveSpells, Is.True);
            Assert.That(settings.CurrentConfigName, Is.EqualTo(name));
            Assert.That(settings.GetTabSettings()[0].ShowTab, Is.False);
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(page);
        }
    }

    [Test]
    public void DeletingTraditionArtifactRemovesControlAndCoreInstance()
    {
        Core core = Core.Instance;
        core.Bowl = null;
        core.BoneCub = null;
        core.CrystalBall = null;
        core.Staff = null;
        core.RingOfLife = null;
        core.ObsidianDagger = null;
        TabTraditionArtifactViewModel tab = new();
        TraditionArtifactControlViewModel? control = null;

        try
        {
            tab.Receive(new AddTraditionArtifactMessage("Kristallkugel", new() { ["CrystalBallMaterial"] = "Glas" }));
            control = tab.ArtifactControls.Single();
            control.DeleteCommand.Execute(null);

            Assert.That(tab.ArtifactControls, Is.Empty);
            Assert.That(core.CrystalBall, Is.Null);
            Assert.That(tab.CanAddArtifact, Is.True);
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);

            if (control is not null)
            {
                WeakReferenceMessenger.Default.UnregisterAll(control);
            }

            core.CrystalBall = null;
        }
    }

    [Test]
    public void ForceUpdateInUninstalledApplicationDoesNotCrashSettings()
    {
        if (!OperatingSystem.IsWindows() || Velopack.Locators.VelopackLocator.Current.CurrentlyInstalledVersion is not null)
        {
            Assert.Ignore("This test requires an unpackaged Windows application to avoid downloading or applying updates.");
        }

        SettingsPageViewModel page = new();

        try
        {
            Assert.DoesNotThrow(() => page.ForceUpdateCommand.Execute(null));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(page);
        }
    }
}
