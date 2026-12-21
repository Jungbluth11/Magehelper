using CommunityToolkit.Mvvm.Messaging;
using Magehelper.Helper;
using Magehelper.Messages;
using Magehelper.Models;
using Magehelper.ViewModels.Controls;
using Magehelper.ViewModels.Tabs;
using NUnit.Framework;

namespace Magehelper.Tests;

[TestFixture]
[NonParallelizable]
public class ArtifactControlTests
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
        core.Bowl = null;
        core.CrystalBall = null;
        core.RingOfLife = null;
        core.ObsidianDagger = null;
    }

    [Test]
    public void BowlControlUpdatesTemperatureCostAndBindsSpell()
    {
        Bowl bowl = new() { Material = BowlMaterial.Mondsilber };
        BowlControlViewModel control = new();

        try
        {
            Assert.That(control.Material, Is.EqualTo("Mondsilber"));

            control.Receive(new(bowl.Name, "Feuer und Eis", []));

            Assert.That(control.FireAndIceVisibility, Is.True);
            Assert.That(bowl.HasFireAndIce, Is.True);

            control.CurrentTemperatureCategoryTarget = "Backofen";
            control.FireAndIceDuration = 2;

            Assert.That(control.FireAndIceCost, Is.EqualTo(6));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(control);
        }
    }

    [Test]
    public void BoneClubControlUpdatesDamageAndBreakFactor()
    {
        BoneCub club = new() { Type = "Kleine Knochenkeule" };
        BoneCubControlViewModel control = new();

        try
        {
            control.Receive(new(club.Name, "Kraft der Keule", new() { ["points"] = "6" }));

            Assert.That(control.Tp, Is.EqualTo("1W6+4"));
            Assert.That(control.Mtp, Is.EqualTo("1W6+8"));

            control.Receive(new(club.Name, "Härte der Keule", new() { ["points"] = "2" }));

            Assert.That(control.Bf, Is.EqualTo("2"));
            Assert.That(club.BoundSpells, Has.Count.EqualTo(2));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(control);
        }
    }

    [Test]
    public void CrystalBallControlBindsSpellWithCustomVariant()
    {
        CrystalBall ball = new() { Material = CrystalBallMaterial.NaturalCrystal };
        CrystalBallControlViewModel control = new();

        try
        {
            Assert.That(control.Material, Is.EqualTo("Natürlicher Kristall"));

            control.Receive(new(ball.Name, "Bildergalerie", new() { ["variantDescription"] = "Custom" }));

            Assert.That(ball.BoundSpells.Single().DisplayText, Does.Contain("Custom"));
            Assert.That(ball.SpellsRemain, Is.EqualTo(6));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(control);
        }
    }

    [Test]
    public void RingAndDaggerControlsIgnoreMessagesForOtherArtifacts()
    {
        RingOfLife ring = new();
        ObsidianDagger dagger = new();
        RingOfLifeControlViewModel ringControl = new();
        ObsidianDaggerControlViewModel daggerControl = new();

        try
        {
            ArtifactSpell spell = ring.SpellsAvailable.First();
            WeakReferenceMessenger.Default.Send(new AddArtifactSpellDialogMessage(ring.Name, spell.Name, []));

            Assert.That(ring.BoundSpells.Single().Name, Is.EqualTo(spell.Name));
            Assert.That(dagger.BoundSpells, Is.Empty);

            spell = dagger.SpellsAvailable.First();
            WeakReferenceMessenger.Default.Send(new AddArtifactSpellDialogMessage(dagger.Name, spell.Name, []));

            Assert.That(dagger.BoundSpells.Single().Name, Is.EqualTo(spell.Name));
            Assert.That(ring.BoundSpells, Has.Count.EqualTo(1));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(ringControl);
            WeakReferenceMessenger.Default.UnregisterAll(daggerControl);
        }
    }

    [TestCase(4, 7, false)]
    [TestCase(5, 0, true)]
    public void StaffControlRecordsFlameSwordFailure(int result, int lostPoints, bool blocked)
    {
        Staff staff = new();
        staff.AfvTotal();
        StaffControlViewModel control = new();

        try
        {
            control.Receive(new(staff.Name, "Flammenschwert", new() { ["flameSwordFailure"] = result.ToString() }));

            Assert.That(staff.LostPoints, Is.EqualTo(lostPoints));
            Assert.That(staff.IsFlameSwordFive, Is.EqualTo(blocked));
            Assert.That(staff.BoundSpells, Is.Empty);
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(control);
        }
    }

    [Test]
    public void TraditionArtifactControlUpdatesCounterWhenSpellIsAddedAndRemoved()
    {
        CrystalBall ball = new();
        TraditionArtifactControlViewModel control = new(ball);

        try
        {
            Assert.That(control.ArtifactSpellCounterValue, Is.EqualTo("4"));

            ArtifactSpell spell = ball.AddSpell("Bilderspiel", variant: null);
            control.Receive(new(spell, typeof(CrystalBall)));
            control.SetSpellCounter();

            Assert.That(control.ArtifactSpellCounterValue, Is.EqualTo("3"));

            control.RemoveArtifactSpellCommand.Execute(spell);

            Assert.That(control.Spells, Is.Empty);
            Assert.That(ball.BoundSpells, Is.Empty);
            Assert.That(control.ArtifactSpellCounterValue, Is.EqualTo("4"));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(control);
        }
    }

    [Test]
    public void ArtifactHelperResolvesLiveCoreInstances()
    {
        Core.Instance.Staff = null;

        Assert.That(TraditionalArtifactHelper.IsInitialized[TraditionalArtifactHelper.ArtifactNames.Staff], Is.False);

        Staff staff = new();

        Assert.That(TraditionalArtifactHelper.IsInitialized[staff.Name], Is.True);
        Assert.That(TraditionalArtifactHelper.GetArtifact[staff.Name], Is.SameAs(staff));
    }
}
