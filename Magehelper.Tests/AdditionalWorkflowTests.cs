using CommunityToolkit.Mvvm.Messaging;
using Magehelper.Messages;
using Magehelper.Models;
using Magehelper.ViewModels.Controls;
using Magehelper.ViewModels.Dialogs;
using Magehelper.ViewModels.Pages;
using Magehelper.ViewModels.Tabs;
using NUnit.Framework;

namespace Magehelper.Tests;

[TestFixture]
[NonParallelizable]
public class AdditionalWorkflowTests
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
        Core.Instance.Staff = null;
        Core.Instance.CrystalBall = null;
    }

    [Test]
    public void PetSpellDialogMovesSelectionsAndLearnsOnlySubmittedSpells()
    {
        Pet pet = new();
        PetGenerator generator = new() { Species = "Katze" };
        generator.AddPet();
        AddPetSpellDialogViewModel dialog = new();
        PetSpell spell = dialog.SpellsAvailable.First();

        Assert.That(dialog.SubmitCommand.CanExecute(null), Is.False);
        Assert.That(dialog.SpellsAvailable.Select(item => item.Name), Does.Not.Contain("Zwiegespräch"));

        dialog.AddSpellCommand.Execute(spell);

        Assert.That(dialog.SpellsAvailable, Does.Not.Contain(spell));
        Assert.That(dialog.SubmitCommand.CanExecute(null), Is.True);

        dialog.RemoveSpellCommand.Execute(spell);

        Assert.That(dialog.SubmitCommand.CanExecute(null), Is.False);

        dialog.AddSpellCommand.Execute(spell);
        dialog.SubmitCommand.Execute(null);

        Assert.That(pet.KnownSpells, Does.Contain(spell));
    }

    [Test]
    public void PetPageUpdatesCostWhenCourageChanges()
    {
        Pet pet = new();
        PetGeneratorPageViewModel page = new() { Species = "Katze" };
        int originalCost = page.Cost;
        page.Mu += 1;

        Assert.That(page.PointsRemain, Is.EqualTo(19));
        Assert.That(page.Cost, Is.EqualTo(originalCost + 2));

        page.Submit();

        Assert.That(pet.Mu, Is.EqualTo(page.Mu));
    }

    [Test]
    public void ArtifactTabReflectsAddActivationRechargeAndDeletion()
    {
        Artifacts artifacts = new();
        TabArtifactViewModel tab = new();

        try
        {
            AddArtifactDialogViewModel dialog = new()
            {
                Name = "Ring",
                Description = "Description",
                CurrentType = "Wiederaufladbar",
                Charges = 1
            };

            dialog.AddArtifactCommand.Execute(null);
            ArtifactControlViewModel control = tab.Artifacts.Single();

            Assert.That(control.IsRechargeButtonVisible, Is.True);

            control.ActivateArtifactCommand.Execute(null);

            Assert.That(control.IsActivateButtonEnabled, Is.False);
            Assert.That(artifacts.Single().CurrentCharges, Is.Zero);

            control.RechargeArtifactCommand.Execute(null);

            Assert.That(control.IsActivateButtonEnabled, Is.True);
            Assert.That(artifacts.Single().CurrentCharges, Is.EqualTo(1));

            control.DeleteArtifactCommand.Execute(null);

            Assert.That(tab.Artifacts, Is.Empty);
            Assert.That(artifacts, Is.Empty);
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);
        }
    }

    [Test]
    public void GlyphDetailsReactivateExpiredGlyphAndNotifyListItem()
    {
        ArcaneGlyphs glyphs = new();
        ArcaneGlyph glyph = glyphs.Add("Leuchtendes Zeichen", "Door", [], 4, 8, 3, 3, 4, 0);
        ArcaneGlyphControlViewModel details = new(glyph);
        ArcaneGlyphListItemControlViewModel listItem = new(glyph);

        try
        {
            Assert.That(details.IsReactivateButtonEnabled, Is.True);
            Assert.That(listItem.Duration, Is.EqualTo("(Erloschen)"));

            details.ReactivateCommand.Execute(null);

            Assert.That(glyphs[glyph.Guid].RemainingDuration, Is.EqualTo(4));
            Assert.That(details.IsReactivateButtonEnabled, Is.False);
            Assert.That(listItem.Duration, Is.EqualTo("(4 Tage verbleibend)"));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(details);
            WeakReferenceMessenger.Default.UnregisterAll(listItem);
        }
    }

    [Test]
    public void NextDayUpdatesAllTimedGlyphs()
    {
        ArcaneGlyphs glyphs = new();
        ArcaneGlyph first = glyphs.Add("Leuchtendes Zeichen", "Door", [], 4, 8, 3, 3, 4, 3);
        ArcaneGlyph second = glyphs.Add("Leuchtendes Zeichen", "Wall", [], 4, 8, 3, 3, 4, 2);
        TabArcaneGlyphsViewModel tab = new();

        try
        {
            tab.ToNextDayCommand.Execute(null);

            Assert.That(glyphs[first.Guid].RemainingDuration, Is.EqualTo(2));
            Assert.That(glyphs[second.Guid].RemainingDuration, Is.EqualTo(1));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);

            foreach (ArcaneGlyphListItemControlViewModel item in tab.ArcaneGlyphs)
            {
                WeakReferenceMessenger.Default.UnregisterAll(item);
            }
        }
    }

    [Test]
    public void PermanentGlyphRemainsActiveWhenAdvancingDay()
    {
        ArcaneGlyphs glyphs = new();
        ArcaneGlyph glyph = glyphs.Add("Leuchtendes Zeichen", "Door", [], 4, 8, 3, 3, null, null);
        TabArcaneGlyphsViewModel tab = new();

        try
        {
            tab.ToNextDayCommand.Execute(null);

            Assert.That(glyphs[glyph.Guid].RemainingDuration, Is.Null);
            Assert.That(tab.ArcaneGlyphs.Single().Duration, Is.EqualTo("(Permanent aktiv)"));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);
            WeakReferenceMessenger.Default.UnregisterAll(tab.ArcaneGlyphs.Single());
        }
    }

    [Test]
    public void SpellStorageTabLoadsExistingStoragesAndResets()
    {
        SpellStorage storage = new();
        storage.EnableStorage([10, 15]);
        TabSpellStorageViewModel tab = new();
        SpellStorageControlViewModel[] controls = [.. tab.SpellStorageList];

        try
        {
            Assert.That(tab.IsSpellStorageEnabled, Is.True);
            Assert.That(tab.ShowNoSpellStorageText, Is.False);
            Assert.That(controls.Select(control => control.AspRemain), Is.EqualTo(new[] {10, 15}));

            tab.Receive(new FileActionMessage(FileAction.New));

            Assert.That(tab.SpellStorageList, Is.Empty);
            Assert.That(tab.IsSpellStorageEnabled, Is.False);
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);

            foreach (SpellStorageControlViewModel control in controls)
            {
                WeakReferenceMessenger.Default.UnregisterAll(control);
            }
        }
    }

    [Test]
    public void CrystalBallDialogRejectsMissingSpellPrerequisite()
    {
        CrystalBall ball = new();
        AddCrystalBallSpellDialogViewModel dialog = new(ball) { SelectedSpellName = "Farben des Geistes" };

        Assert.That(dialog.IsErrorVisible, Is.True);
        Assert.That(dialog.AddSpellCommand.CanExecute(null), Is.False);
    }

    [Test]
    public void StaffDialogRejectsSpellWhenCapacityIsInsufficient()
    {
        Staff staff = new() { LostPoints = 23 };
        staff.AfvTotal();
        AddStaffSpellDialogViewModel dialog = new(staff) { SelectedSpellName = "Ewige Flamme" };

        Assert.That(dialog.IsErrorVisible, Is.True);
        Assert.That(dialog.AddSpellCommand.CanExecute(null), Is.False);
    }
}
