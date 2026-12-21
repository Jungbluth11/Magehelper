using CommunityToolkit.Mvvm.Messaging;
using Magehelper.Messages;
using Magehelper.Models;
using Magehelper.ViewModels.Dialogs;
using NUnit.Framework;

namespace Magehelper.Tests;

[TestFixture]
[NonParallelizable]
public class DialogViewModelTests
{
    [SetUp]
    public void SetUp()
    {
        Core.Instance.ResetTool();
    }

    [TearDown]
    public void TearDown()
    {
        Core.Instance.ResetTool();
    }

    [TestCase("", 1, false)]
    [TestCase(" ", 1, false)]
    [TestCase("Timer", 0, false)]
    [TestCase("Timer", -1, false)]
    [TestCase("Timer", 1, true)]
    public void TimerSubmitRequiresNameAndPositiveDuration(string name, int duration, bool canSubmit)
    {
        AddTimerDialogViewModel viewModel = new() { Name = name, DurationValue = duration };

        Assert.That(viewModel.SubmitCommand.CanExecute(null), Is.EqualTo(canSubmit));
    }

    [TestCase("KR", 2)]
    [TestCase("SR", 200)]
    [TestCase("Tage", 57600)]
    public void TimerSubmitConvertsDurationAndSendsMessage(string unit, int expected)
    {
        AddTimerDialogViewModel viewModel = new() { Name = "Timer", DurationValue = 2, DurationUnit = unit };
        object recipient = new();
        AddTimerMessage? message = null;
        WeakReferenceMessenger.Default.Register<AddTimerMessage>(recipient, (_, received) => message = received);

        try
        {
            viewModel.SubmitCommand.Execute(null);

            Assert.That(message, Is.Not.Null);
            Assert.That(message!.Name, Is.EqualTo("Timer"));
            Assert.That(message.Duration, Is.EqualTo(expected));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(recipient);
        }
    }

    [TestCase("Einmalig", false, false)]
    [TestCase("Wiederaufladbar", true, false)]
    [TestCase("Semipermanent", false, true)]
    [TestCase("Permanent", false, false)]
    public void ArtifactTypeDeterminesVisibleFields(string type, bool chargesVisible, bool intervalVisible)
    {
        AddArtifactDialogViewModel viewModel = new() { CurrentType = type };

        Assert.That(viewModel.IsChargesVisible, Is.EqualTo(chargesVisible));
        Assert.That(viewModel.IsIntervalVisible, Is.EqualTo(intervalVisible));
    }

    [Test]
    public void ArtifactSubmitCreatesSemipermanentArtifact()
    {
        Artifacts artifacts = new();

        AddArtifactDialogViewModel viewModel = new()
        {
            Name = "Amulet",
            Description = "Description",
            CurrentType = "Semipermanent",
            CurrentInterval = "Woche"
        };

        Assert.That(viewModel.AddArtifactCommand.CanExecute(null), Is.True);

        viewModel.AddArtifactCommand.Execute(null);

        Artifact artifact = artifacts.Single();

        Assert.That(artifact.Name, Is.EqualTo("Amulet"));
        Assert.That(artifact.Description, Is.EqualTo("Description"));
        Assert.That(artifact.Type, Is.EqualTo(ArtifactType.Semipermanent));
        Assert.That(artifact.Interval, Is.EqualTo(ArtifactInterval.Week));
    }
}
