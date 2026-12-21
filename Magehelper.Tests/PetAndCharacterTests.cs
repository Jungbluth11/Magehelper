using Magehelper.Models;
using NUnit.Framework;

namespace Magehelper.Tests;

[TestFixture]
[NonParallelizable]
public class PetAndCharacterTests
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

    [TestCase("Katze", 7, 80, false)]
    [TestCase("Kröte", 5, 100, false)]
    [TestCase("Falke", 6, 80, true)]
    public void GeneratorLoadsSpeciesDefaults(string species, int courage, int price, bool flying)
    {
        Pet pet = new();
        PetGenerator generator = new() { Species = species };

        Assert.That(generator.MU, Is.EqualTo(courage));
        Assert.That(generator.Cost, Is.EqualTo(price));
        Assert.That(generator.PointsRemain, Is.EqualTo(20));

        generator.AddPet();

        Assert.That(pet.Species, Is.EqualTo(species));
        Assert.That(pet.IsFlying, Is.EqualTo(flying));
        Assert.That(pet.KnownSpells.Select(spell => spell.Name), Does.Contain("Zwiegespräch"));
        Assert.That(Core.Instance.HasPet, Is.True);
    }

    [Test]
    public void GeneratorPricesAttributesAndMightyCompanions()
    {
        Pet pet = new();
        PetGenerator generator = new() { Species = "Katze" };
        generator.MU += 2;
        generator.LE += 3;

        Assert.That(generator.PointsRemain, Is.EqualTo(15));
        Assert.That(generator.Cost, Is.EqualTo(99));

        generator.MU -= 1;

        Assert.That(generator.Cost, Is.EqualTo(97));

        generator.IsMightyCompanion = true;

        Assert.That(generator.PointsRemain, Is.EqualTo(36));
        Assert.That(generator.Cost, Is.EqualTo(137));

        generator.AddPet();

        Assert.That(pet.Mu, Is.EqualTo(8));
        Assert.That(pet.Le, Is.EqualTo(14));
        Assert.That(pet.IsMightyCompanion, Is.True);
    }

    [Test]
    public void PetResourcesResetAndAttributeIncreaseIsLimited()
    {
        Pet pet = new();
        PetGenerator generator = new() { Species = "Katze" };
        generator.AddPet();
        pet.LeP = 1;
        pet.AuP = 2;
        pet.AsP = 0;
        pet.ResetLeP();
        pet.ResetAuP();
        pet.ResetAsP();

        Assert.That(pet.LeP, Is.EqualTo(pet.Le));
        Assert.That(pet.AuP, Is.EqualTo(pet.Au));
        Assert.That(pet.AsP, Is.EqualTo(pet.Ae));

        pet.Mu = 9;
        pet.IncreaseAttribute("MU");

        Assert.That(pet.Mu, Is.EqualTo(10));
        Assert.Throws<Exception>(() => pet.IncreaseAttribute("MU"));
        Assert.That(pet.Mu, Is.EqualTo(10));
    }

    [Test]
    public void GeneratorRejectsOverBudgetPet()
    {
        Pet pet = new();
        PetGenerator generator = new();
        generator.LE += 21;

        Assert.That(generator.PointsRemain, Is.EqualTo(-1));

        generator.AddPet();

        Assert.That(Core.Instance.HasPet, Is.False);
        Assert.That(pet.Species, Is.Null);
    }

    [Test]
    public void CharacterResetClearsResourcesAndLink()
    {
        Character character = new() { Mu = 12, LeP = 10, AuP = 15, AsP = 20, LinkedCharacterType = Character.CharacterType.File };
        character.ResetLeP();
        character.ResetAuP();
        character.ResetAsP();

        Assert.That(character.LeP, Is.Zero);
        Assert.That(character.AuP, Is.Zero);
        Assert.That(character.AsP, Is.Zero);

        character.ToggleLinkCharacterToFile();

        Assert.That(character.LinkedCharacterType, Is.EqualTo(Character.CharacterType.None));

        Core.Instance.ResetTool();

        Assert.That(character.Mu, Is.Zero);
        Assert.That(character.IsLoaded, Is.False);
    }

    [Test]
    public void SpellAttributesRetainOrder()
    {
        CharacterSpell character = new() { Attributes = ["MU", "KL", "IN"] };
        PetSpell pet = new() { Attributes = ["CH", "GE", "KO"] };

        Assert.That(character.AttributeString, Is.EqualTo("MU/KL/IN"));
        Assert.That(pet.AttributeString, Is.EqualTo("CH/GE/KO"));
    }
}
