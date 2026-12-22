using CommunityToolkit.Mvvm.Messaging;
using Magehelper.Messages;
using Magehelper.Models;
using Magehelper.ViewModels.Controls;
using Magehelper.ViewModels.Dialogs;
using NUnit.Framework;

namespace Magehelper.Tests;

[TestFixture]
[NonParallelizable]
public class ArtifactSpellDialogTests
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
        Core core = Core.Instance;
        core.ResetTool();
        core.Staff = null;
        core.BoneCub = null;
        core.CrystalBall = null;
    }

    [TestCase("Geist der Keule", true, true, false)]
    [TestCase("Kraft der Keule", true, false, false)]
    [TestCase("Gespür der Keule", false, false, true)]
    [TestCase("Hilfe der Keule", false, false, false)]
    public void BoneClubDialogShowsSpellSpecificInputs(string name, bool points, bool spirit, bool senseMagic)
    {
        BoneCub club = new() { Type = "Kleine Knochenkeule" };
        AddBoneCubSpellDialogViewModel dialog = new(club) { SelectedSpellName = name };
        AddBoneCubSpellControlViewModel control = (AddBoneCubSpellControlViewModel) dialog.AddArtifactSpellControlViewModel!;

        Assert.That(control.IsPointsVisible, Is.EqualTo(points));
        Assert.That(control.IsEnsoulEntitySelected, Is.EqualTo(spirit));
        Assert.That(control.IsSenseMagicSelected, Is.EqualTo(senseMagic));
    }

    [Test]
    public void BoneClubSpiritDialogSendsNameLoyaltyAndPoints()
    {
        BoneCub club = new() { Type = "Kleine Knochenkeule" };
        AddBoneCubSpellDialogViewModel dialog = new(club) { SelectedSpellName = "Geist der Keule" };
        AddBoneCubSpellControlViewModel control = (AddBoneCubSpellControlViewModel) dialog.AddArtifactSpellControlViewModel!;
        control.EnsoulEntityName = "Spirit";
        control.EnsoulEntityLoyalty = 10;
        control.Points = 3;
        object recipient = new();
        AddArtifactSpellDialogMessage? received = null;
        WeakReferenceMessenger.Default.Register<AddArtifactSpellDialogMessage>(recipient, (_, message) => received = message);

        try
        {
            dialog.AddSpellCommand.Execute(null);

            Assert.That(received, Is.Not.Null);
            Assert.That(received!.SpellName, Is.EqualTo("Geist der Keule"));
            Assert.That(received.AdditionalValues["ensoulEntityName"], Is.EqualTo("Spirit"));
            Assert.That(received.AdditionalValues["ensoulEntityLoyalty"], Is.EqualTo("10"));
            Assert.That(received.AdditionalValues["points"], Is.EqualTo("3"));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(recipient);
        }
    }

    [Test]
    public void BoneClubSpiritDialogDoesNotSubmitBlankName()
    {
        BoneCub club = new() { Type = "Kleine Knochenkeule" };
        AddBoneCubSpellDialogViewModel dialog = new(club) { SelectedSpellName = "Geist der Keule" };
        object recipient = new();
        bool sent = false;
        WeakReferenceMessenger.Default.Register<AddArtifactSpellDialogMessage>(recipient, (_, _) => sent = true);

        try
        {
            dialog.AddSpellCommand.Execute(null);

            Assert.That(dialog.IsErrorVisible, Is.True);
            Assert.That(sent, Is.False);
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(recipient);
        }
    }

    [TestCase(21, 10, false)]
    [TestCase(0, 0, true)]
    public void LoyaltyRollHandlesGuaranteedSuccessAndFailure(int loyalty, int modifier, bool failure)
    {
        BoneCub club = new() { Type = "Kleine Knochenkeule", EnsoulEntityLoyalty = loyalty };
        (int actualModifier, int? failureResult) = club.RollLoyalty();

        Assert.That(actualModifier, Is.EqualTo(modifier));
        Assert.That(failureResult.HasValue, Is.EqualTo(failure));

        if (failure)
        {
            Assert.That(failureResult, Is.InRange(1, 20));
        }
    }

    [Test]
    public void BoneClubRollCommandsRejectMissingCharacter()
    {
        Character character = new();
        BoneCub club = new() { Type = "Kleine Knochenkeule" };
        AddBoneCubSpellControlViewModel control = new(club);

        Assert.That(character.IsLoaded, Is.False);
        Assert.Throws<ArgumentException>(() => control.RollEnsoulEntityCommand.Execute(null));
        Assert.Throws<ArgumentException>(() => control.RollSenseMagicCommand.Execute(null));
    }

    [Test]
    public void StaffDialogShowsCustomPointsAndCharacteristics()
    {
        Staff staff = new();
        staff.AfvTotal();
        staff.AddSpell("Kraftfokus", characteristic: null);
        AddStaffSpellDialogViewModel dialog = new(staff) { SelectedSpellName = "Zauberspeicher" };
        AddStaffSpellControlViewModel control = (AddStaffSpellControlViewModel) dialog.AddArtifactSpellControlViewModel!;

        Assert.That(control.IsSpellPointsVisible, Is.True);
        Assert.That(control.MinSpellPoints, Is.EqualTo(1));
        Assert.That(control.MaxSpellPoints, Is.EqualTo(5));

        dialog.SelectedSpellName = "Merkmalsfokus";

        Assert.That(control.IsCharacteristicVisible, Is.True);
        Assert.That(control.IsSpellPointsVisible, Is.False);
    }

    [Test]
    public void StaffControlManualFailureSelectsCorrectDiceResult()
    {
        Staff staff = new();
        AddStaffSpellControlViewModel control = new(staff);
        control.IsFlameSwordFourChecked = true;

        Assert.That(control.FlameSwordFailure, Is.EqualTo(4));

        control.IsFlameSwordFiveChecked = true;

        Assert.That(control.FlameSwordFailure, Is.EqualTo(5));
    }

    [Test]
    public void CrystalBallDialogSendsSelectedVariant()
    {
        CrystalBall ball = new();
        AddCrystalBallSpellDialogViewModel dialog = new(ball);

        AddCrystalBallSpellControlViewModel control =
            (AddCrystalBallSpellControlViewModel) dialog.AddArtifactSpellControlViewModel!;

        dialog.SelectedSpellName = "Bilderspiel";
        dialog.SelectedSpellName = "Bildergalerie";
        control.SelectedSpellVariant = "Variante 2";
        object recipient = new();
        AddArtifactSpellDialogMessage? received = null;
        WeakReferenceMessenger.Default.Register<AddArtifactSpellDialogMessage>(recipient, (_, message) => received = message);

        try
        {
            dialog.AddSpellCommand.Execute(null);

            Assert.That(control.IsSpellVariantVisible, Is.True);
            Assert.That(received, Is.Not.Null);
            Assert.That(received!.AdditionalValues["variant"], Is.EqualTo("Variante 2"));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(recipient);
        }
    }

    [Test]
    public void BaseArtifactDialogChecksRequirementsAndSendsSpellRequest()
    {
        CrystalBall ball = new();
        ball.AddSpell("Warnendes Leuchten", variant: null);
        AddArtifactSpellDialogViewModel dialog = new(ball) { SelectedSpellName = "Farben des Geistes" };
        object recipient = new();
        AddArtifactSpellDialogMessage? received = null;
        WeakReferenceMessenger.Default.Register<AddArtifactSpellDialogMessage>(recipient, (_, message) => received = message);

        try
        {
            Assert.That(dialog.AddSpellCommand.CanExecute(null), Is.True);

            dialog.AddSpellCommand.Execute(null);

            Assert.That(received, Is.Not.Null);
            Assert.That(received!.ArtifactName, Is.EqualTo(ball.Name));
            Assert.That(received.SpellName, Is.EqualTo("Farben des Geistes"));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(recipient);
        }
    }
}
