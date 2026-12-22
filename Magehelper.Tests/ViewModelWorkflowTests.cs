using CommunityToolkit.Mvvm.Messaging;
using Magehelper.Messages;
using Magehelper.Models;
using Magehelper.ViewModels.Controls;
using Magehelper.ViewModels.Dialogs;
using Magehelper.ViewModels.Pages;
using Magehelper.ViewModels.Tabs;
using NUnit.Framework;
using Timer = Magehelper.Models.Timer;

namespace Magehelper.Tests;

[TestFixture]
[NonParallelizable]
public class ViewModelWorkflowTests
{
    [SetUp]
    public void SetUp()
    {
        Core.Instance.ResetTool();
        Core.Instance.SettingsPath = Path.Combine(AppContext.BaseDirectory, "BaseSettings");
    }

    [TearDown]
    public void TearDown()
    {
        Core.Instance.ResetTool();
    }

    [TestCase("Variante 1", false)]
    [TestCase("Variante 2", false)]
    [TestCase("Beschreibung eingeben", true)]
    public void CrystalBallVariantControlsCustomDescription(string variant, bool visible)
    {
        AddCrystalBallSpellControlViewModel viewModel = new() { VariantDescription = "Custom" };
        viewModel.SelectedSpellVariant = variant;

        Assert.That(viewModel.IsVariantDescriptionVisible, Is.EqualTo(visible));
        Assert.That(viewModel.VariantDescription, Is.EqualTo(visible ? "Custom" : string.Empty));
    }

    [TestCase("Magierstab", true, false, false, false)]
    [TestCase("Kristallkugel", false, true, false, false)]
    [TestCase("Alchemistenschale", false, false, true, false)]
    [TestCase("Knochenkeule", false, false, false, true)]
    [TestCase("Ring des Lebens", false, false, false, false)]
    public void ArtifactSelectionShowsRelevantConfiguration(string name, bool staff, bool ball, bool bowl, bool club)
    {
        AddTraditionArtifactDialogViewModel viewModel = new() { CurrentArtifact = name };

        Assert.That(viewModel.IsStaffSelected, Is.EqualTo(staff));
        Assert.That(viewModel.IsCrystalBallSelected, Is.EqualTo(ball));
        Assert.That(viewModel.IsBowlSelected, Is.EqualTo(bowl));
        Assert.That(viewModel.IsBoneCubSelected, Is.EqualTo(club));
    }

    [Test]
    public void StaffWithCrystalBallShowsBothConfigurations()
    {
        AddTraditionArtifactDialogViewModel viewModel = new()
        {
            CurrentArtifact = "Magierstab",
            CurrentStaffLength = "Magierstab m. Kristallkugel"
        };

        Assert.That(viewModel.IsStaffSelected, Is.True);
        Assert.That(viewModel.IsCrystalBallSelected, Is.True);
    }

    [Test]
    public void TimerTabRoutesTimersByDurationAndRemovesSelectedTimer()
    {
        Timers timers = new();
        TabTimerViewModel tab = new();

        try
        {
            tab.AddTimer("Short", 10);
            tab.AddTimer("Long", 28800);

            Assert.That(tab.TimersLeft.Single().Text, Is.EqualTo("Short"));
            Assert.That(tab.TimersRight.Single().Text, Is.EqualTo("Long"));

            tab.TimersLeft[0].RemoveTimerCommand.Execute(null);

            Assert.That(tab.TimersLeft, Is.Empty);
            Assert.That(timers.Single().Text, Is.EqualTo("Long"));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);
        }
    }

    [Test]
    public void ExpiringTimerIsRemovedFromModelAndTab()
    {
        Timers timers = new();
        TabTimerViewModel tab = new();

        try
        {
            tab.AddTimer("Short", 1);
            tab.TimersLeft.Single().DecreaseCommand.Execute(null);

            Assert.That(timers, Is.Empty);
            Assert.That(tab.TimersLeft, Is.Empty);
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);
        }
    }

    [TestCase(3, "2 KR")]
    [TestCase(57600, "1 Tage")]
    public void TimerControlUsesConfiguredCountdownUnit(int duration, string expected)
    {
        Timers timers = new();
        Timer timer = timers.Add("Timer", duration);
        TimerControlViewModel viewModel = new(timer);
        viewModel.DecreaseCommand.Execute(null);

        Assert.That(viewModel.DurationString, Is.EqualTo(expected));
    }

    [Test]
    public void ModificationTabAddsRemovesAndResetsModifiers()
    {
        TabModViewModel tab = new();
        Modification modifier = new("Test", "Description", 5);

        try
        {
            tab.AddModCommand.Execute(modifier);
            tab.AddMr(3);

            Assert.That(tab.ModValueTotal, Is.EqualTo("8"));

            tab.RemoveModCommand.Execute(modifier);

            Assert.That(tab.ModValueTotal, Is.EqualTo("3"));

            tab.ResetCommand.Execute(null);

            Assert.That(tab.ModList, Is.Empty);
            Assert.That(tab.ModValueTotal, Is.Empty);
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);
        }
    }

    [Test]
    public void FlameSwordTabReflectsAllocationsAndDeactivation()
    {
        TabFlameSwordViewModel tab = new();

        try
        {
            tab.Activate(12);
            tab.AttackRkp = 4;
            tab.ParryRkp = 2;

            Assert.That(tab.AttackValue, Is.EqualTo(16));
            Assert.That(tab.ParryValue, Is.EqualTo(4));
            Assert.That(tab.RkpValue, Is.EqualTo(6));

            tab.Deactivate();

            Assert.That(tab.RkpValue, Is.Zero);
            Assert.That(tab.AttackValue, Is.EqualTo(12));
            Assert.That(tab.IsEnabled, Is.False);
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);
        }
    }

    [Test]
    public void SpellDialogAddsSpellAndUpdatesStorageControlThroughMessenger()
    {
        SpellStorage storage = new();
        storage.EnableStorage([10, 20]);
        SpellStorageControlViewModel first = new(0, storage);
        SpellStorageControlViewModel second = new(1, storage);

        try
        {
            AddSpellDialogViewModel dialog = new() { Name = "Spell", Cost = 6, Zfp = 4, SpellstorageNumber = 1 };

            Assert.That(dialog.SubmitCommand.CanExecute(null), Is.True);

            dialog.SubmitCommand.Execute(null);

            Assert.That(first.Spells, Is.Empty);
            Assert.That(second.Spells.Single().Text, Is.EqualTo("Spell (4 ZfP)"));
            Assert.That(second.AspRemain, Is.EqualTo(14));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(first);
            WeakReferenceMessenger.Default.UnregisterAll(second);
        }
    }

    [Test]
    public void EnablingSpellStorageKeepsAllAllocatedStorages()
    {
        SpellStorage storage = new();
        EnableSpellStorageDialogViewModel dialog = new() { PointsTotal = 10 };
        dialog.AddSpellStorageCommand.Execute(4);

        Assert.That(dialog.SubmitCommand.CanExecute(null), Is.False);

        dialog.AddSpellStorageCommand.Execute(6);

        Assert.That(dialog.SubmitCommand.CanExecute(null), Is.True);
        Assert.That(dialog.SpellStorages, Has.Count.EqualTo(2));

        dialog.SubmitCommand.Execute(null);

        Assert.That(storage.PointsTotal, Is.EqualTo(new[] {4, 6}));
    }

    [Test]
    public void GlyphGeneratorAddsAndRemovesAdditionalGlyphsAndUpdatesCalculation()
    {
        _ = new Character();
        _ = new ArcaneGlyphs();
        ArcaneGlyphGeneratorPageViewModel page = new() { Rkw = 8, CurrentMainGlyphName = "Leuchtendes Zeichen" };

        try
        {
            page.CurrentAdditionalGlyphName = "Zusatzzeichen Verkleinerung";
            page.AddAdditionalGlyphCommand.Execute(null);
            page.AddAdditionalGlyphCommand.Execute(null);

            Assert.That(page.AdditionalGlyphs, Has.Count.EqualTo(1));
            Assert.That(page.ComplexityString, Is.EqualTo("Komplexität: 2"));

            page.AdditionalGlyphs.Single().DeleteCommand.Execute(null);

            Assert.That(page.AdditionalGlyphs, Is.Empty);
            Assert.That(page.ComplexityString, Is.EqualTo("Komplexität: 1"));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(page);
        }
    }
}
