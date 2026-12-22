using CommunityToolkit.Mvvm.Messaging;
using Magehelper.Models;
using Magehelper.ViewModels.Tabs;
using NUnit.Framework;

namespace Magehelper.Tests;

[TestFixture]
[NonParallelizable]
public class CharacterTabTests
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

    [Test]
    public void CharacterTabUpdatesModelResourcesAndResets()
    {
        Character character = new();
        TabCharacterViewModel tab = new();

        try
        {
            tab.Mu = 11;
            tab.Kl = 13;
            tab.Lep = 15;
            tab.Asp = 18;

            Assert.That(character.Mu, Is.EqualTo(11));
            Assert.That(character.Kl, Is.EqualTo(13));
            Assert.That(character.LeP, Is.EqualTo(15));
            Assert.That(character.AsP, Is.EqualTo(18));

            tab.ResetAspCommand.Execute(null);

            Assert.That(tab.Asp, Is.Zero);

            tab.ResetTab();

            Assert.That(tab.Lep, Is.Zero);
            Assert.That(tab.Spells, Is.Empty);
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);
        }
    }

    [TestCase("Katze", "11", "11")]
    [TestCase("Falke", "5/15", "4/7")]
    public void PetTabDisplaysMovementAndCombatAttributes(string species, string attack, string parry)
    {
        Pet pet = new();
        PetGenerator generator = new() { Species = species };
        generator.AddPet();
        TabPetViewModel tab = new();

        try
        {
            Assert.That(tab.IsPetLoaded, Is.True);
            Assert.That(tab.Attack, Is.EqualTo(attack));
            Assert.That(tab.Parry, Is.EqualTo(parry));
            Assert.That(tab.Spells.Select(spell => spell.Name), Does.Contain("Zwiegespräch"));

            tab.Aup = 1;
            tab.Lep = 2;
            tab.Asp = 0;

            Assert.That(pet.AuP, Is.EqualTo(1));
            Assert.That(pet.LeP, Is.EqualTo(2));
            Assert.That(pet.AsP, Is.Zero);

            tab.ResetLepCommand.Execute(null);
            tab.ResetAspCommand.Execute(null);

            Assert.That(tab.Lep, Is.EqualTo(pet.Le));
            Assert.That(tab.Asp, Is.EqualTo(pet.Ae));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);
        }
    }

    [Test]
    public void PetTabResetStaminaUsesStaminaMaximum()
    {
        Pet pet = new();
        PetGenerator generator = new() { Species = "Katze" };
        generator.AddPet();
        TabPetViewModel tab = new();

        try
        {
            tab.Aup = 1;
            tab.ResetAupCommand.Execute(null);

            Assert.That(tab.Aup, Is.EqualTo(pet.Au));
            Assert.That(pet.AuP, Is.EqualTo(pet.Au));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);
        }
    }
}
