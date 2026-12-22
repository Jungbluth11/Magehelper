using Magehelper.Models;
using NUnit.Framework;

namespace Magehelper.Tests;

[TestFixture]
public class ModificationTests
{
    [TestCase("Borbarad", 2)]
    [TestCase("Gildenmagier", 2)]
    [TestCase("Scharlatan", 2)]
    [TestCase("Druide", 5)]
    [TestCase("Elf", 5)]
    [TestCase("Geode", 5)]
    [TestCase("Kristallomant", 5)]
    [TestCase("sonstige", 5)]
    public void CalculationUsesRepresentationSpecificRounding(string representation, int expected)
    {
        Mod calculator = new();
        calculator.SetRepresentation(representation);
        calculator.Add(7);
        calculator.Add(-2);

        Assert.That(calculator.Calculate(), Is.EqualTo(expected));
        Assert.That(calculator.Data, Has.Count.EqualTo(14));
        Assert.That(calculator.CurrentRepresentation, Is.EqualTo(representation));
    }

    [Test]
    public void RemovalMagicResistanceAndResetUpdateTotal()
    {
        Mod calculator = new() { Mr = 5, UseMr = true };
        calculator.Add(7);
        calculator.Add(3);
        calculator.Add(-4);

        Assert.That(calculator.Calculate(), Is.EqualTo(11));

        calculator.Remove(3);
        calculator.Remove(-4);

        Assert.That(calculator.Calculate(), Is.EqualTo(12));

        calculator.UseMr = false;

        Assert.That(calculator.Calculate(), Is.EqualTo(7));

        calculator.Reset();

        Assert.That(calculator.Calculate(), Is.Zero);
        Assert.That(calculator.Mr, Is.Zero);
        Assert.That(calculator.UseMr, Is.False);
    }

    [TestCase("Gildenmagier", 6, -4)]
    [TestCase("Geode", 3, 1)]
    [TestCase("Geode", 8, 3)]
    [TestCase("Elf", 10, 4)]
    [TestCase("Kristallomant", 0, 14)]
    public void RepresentationSuppliesAdjustedModificationAmounts(string representation, int index, int amount)
    {
        Mod calculator = new();
        calculator.SetRepresentation(representation);

        Assert.That(calculator.Data![index].Amount, Is.EqualTo(amount));
    }

    [Test]
    public void SwitchingRepresentationRestoresUnmodifiedBaseValues()
    {
        Mod calculator = new();
        calculator.SetRepresentation("Geode");
        calculator.SetRepresentation("sonstige");

        Assert.That(calculator.Data![3].Amount, Is.EqualTo(3));
        Assert.That(calculator.Data[8].Amount, Is.EqualTo(5));
    }

    [TestCase(null, "Description", "name")]
    [TestCase("Name", null, "description")]
    public void ModificationRejectsNullRequiredText(string? name, string? description, string parameter)
    {
        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() => new Modification(name!, description!, 1));

        Assert.That(exception!.ParamName, Is.EqualTo(parameter));
    }
}
