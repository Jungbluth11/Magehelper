using System.Runtime.ExceptionServices;
using CommunityToolkit.WinUI.UI.Converters;
using Magehelper.Helper;
using Magehelper.Models;
using Magehelper.ViewModels.Controls;
using Magehelper.ViewModels.Dialogs;
using Magehelper.Views.Controls;
using Magehelper.Views.Dialogs;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using NUnit.Framework;
using Uno.UI.Hosting;
using Timer = Magehelper.Models.Timer;

namespace Magehelper.Tests;

[TestFixture]
[NonParallelizable]
public class XamlRuntimeTests
{
    [Test]
    public void DesktopViewsUseCompiledBindings()
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Ignore("The test starts the Win32 Uno host.");
        }

        if (Environment.GetEnvironmentVariable("MAGEHELPER_RUN_DESKTOP_TESTS") != "1")
        {
            Assert.Ignore("Set MAGEHELPER_RUN_DESKTOP_TESTS=1 to run the dedicated Win32 UI host.");
        }

        Exception? failure = null;

        Thread uiThread = new(() =>
        {
            try
            {
                UnoPlatformHost host = UnoPlatformHostBuilder.Create()
                    .App(() => new DesktopTestApplication(async root =>
                    {
                        try
                        {
                            await VerifyDesktopScenariosAsync(root);
                        }
                        catch (Exception exception)
                        {
                            failure = exception;
                        }
                    }))
                    .UseWin32()
                    .Build();

                host.Run();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };

        if (OperatingSystem.IsWindows())
        {
            uiThread.SetApartmentState(ApartmentState.STA);
        }

        uiThread.Start();

        Assert.That(uiThread.Join(TimeSpan.FromSeconds(30)), Is.True, "Uno desktop host did not exit.");

        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }

    private static async Task VerifyDesktopScenariosAsync(XamlRoot root)
    {
        List<Exception> failures = [];

        Func<Task>[] scenarios =
        [
            VerifyTimerControlAsync, () => VerifyTimerDialogAsync(root), () => VerifyArtifactDialogAsync(root),
            () => VerifyStoredSpellDialogAsync(root), VerifyAttributeControlAsync, VerifyDiceResultDialogAsync,
            VerifyNumberDialogAsync, VerifySelectAttributeDialogAsync, VerifyAboutDialogAsync, () => VerifyErrorDialogAsync(root)
        ];

        foreach (Func<Task> scenario in scenarios)
        {
            try
            {
                await scenario();
            }
            catch (Exception exception)
            {
                failures.Add(exception);
            }
        }

        if (failures.Count > 0)
        {
            throw new AggregateException("One or more desktop view scenarios failed.", failures);
        }
    }

    private static Task VerifyTimerControlAsync()
    {
        Timers timers = new();
        Timer timer = timers.Add("Test timer", 3);
        TimerControlViewModel model = new(timer);
        TimerControl control = new() { DataContext = model };
        Grid grid = (Grid) control.Content;
        TextBlock name = grid.Children.OfType<TextBlock>().First();
        Button decrease = grid.Children.OfType<Button>().First();

        Assert.That(name.Text, Is.EqualTo("Test timer"));
        Assert.That(decrease.Command, Is.SameAs(model.DecreaseCommand));

        decrease.Command.Execute(null);

        Assert.That(timers[timer.Guid].Duration, Is.EqualTo(2));

        return Task.CompletedTask;
    }

    private static Task VerifyTimerDialogAsync(XamlRoot root)
    {
        AddTimerDialog dialog = new();

        return WithDialogAsync(dialog, root, async () =>
        {
            AddTimerDialogViewModel model = (AddTimerDialogViewModel) dialog.DataContext;
            Grid grid = (Grid) dialog.Content;
            TextBox name = grid.Children.OfType<TextBox>().Single();
            NumberBox duration = grid.Children.OfType<NumberBox>().Single();
            name.Text = "Timer from view";
            duration.Value = 5;
            await Task.Yield();

            Assert.That(model.Name, Is.EqualTo("Timer from view"));
            Assert.That(model.DurationValue, Is.EqualTo(5));
            Assert.That(dialog.PrimaryButtonCommand, Is.SameAs(model.SubmitCommand));
            Assert.That(dialog.PrimaryButtonCommand.CanExecute(null), Is.True);
        });
    }

    private static Task VerifyArtifactDialogAsync(XamlRoot root)
    {
        Artifacts artifacts = new();
        AddArtifactDialog dialog = new();

        return WithDialogAsync(dialog, root, async () =>
        {
            AddArtifactDialogViewModel model = (AddArtifactDialogViewModel) dialog.DataContext;
            Grid grid = (Grid) dialog.Content;
            ComboBox type = grid.Children.OfType<ComboBox>().First();
            TextBox[] textBoxes = [.. grid.Children.OfType<TextBox>()];
            NumberBox charges = grid.Children.OfType<NumberBox>().Single();
            type.SelectedItem = "Wiederaufladbar";
            textBoxes[0].Text = "Test artifact";
            textBoxes[1].Text = "Description";
            charges.Value = 3;
            await Task.Yield();

            Assert.That(model.CurrentType, Is.EqualTo("Wiederaufladbar"));
            Assert.That(model.Charges, Is.EqualTo(3));
            Assert.That(dialog.PrimaryButtonCommand, Is.SameAs(model.AddArtifactCommand));
            Assert.That(dialog.PrimaryButtonCommand.CanExecute(null), Is.True);

            dialog.PrimaryButtonCommand.Execute(null);
            Artifact artifact = artifacts.Single();

            Assert.That(artifact.Name, Is.EqualTo("Test artifact"));
            Assert.That(artifact.Type, Is.EqualTo(ArtifactType.Rechargeable));
            Assert.That(artifact.CurrentCharges, Is.EqualTo(3));
        });
    }

    private static Task VerifyStoredSpellDialogAsync(XamlRoot root)
    {
        SpellStorage storage = new();
        storage.EnableStorage([10, 20]);
        AddStoragedSpellDialog dialog = new();

        return WithDialogAsync(dialog, root, async () =>
        {
            AddSpellDialogViewModel model = (AddSpellDialogViewModel) dialog.DataContext;
            Grid grid = (Grid) dialog.Content;
            TextBox name = grid.Children.OfType<TextBox>().Single();
            NumberBox[] values = [.. grid.Children.OfType<NumberBox>()];
            ComboBox storageSelector = grid.Children.OfType<ComboBox>().Last();
            name.Text = "Test spell";
            values[0].Value = 4;
            values[1].Value = 3;
            storageSelector.SelectedIndex = 1;
            await Task.Yield();

            Assert.That(model.SpellstorageNumber, Is.EqualTo(1));
            Assert.That(dialog.PrimaryButtonCommand, Is.SameAs(model.SubmitCommand));
            Assert.That(dialog.PrimaryButtonCommand.CanExecute(null), Is.True);

            dialog.PrimaryButtonCommand.Execute(null);
            StoragedSpell spell = storage.Spells.Single();

            Assert.That(spell.Name, Is.EqualTo("Test spell"));
            Assert.That(spell.Zfp, Is.EqualTo(3));
            Assert.That(storage.PointsRemain, Is.EqualTo(new[] {10, 16}));
        });
    }

    private static Task VerifyAttributeControlAsync()
    {
        AttributeControl control = new() { Text = "Attribute", Value = 12, ShowIncreaseButton = true };
        Grid grid = (Grid) control.Content;
        StackPanel fields = grid.Children.OfType<StackPanel>().Single();
        TextBlock label = fields.Children.OfType<TextBlock>().Single();
        NumberBox input = fields.Children.OfType<NumberBox>().Single();
        Button button = grid.Children.OfType<Button>().Single();

        Assert.That(label.Text, Is.EqualTo("Attribute"));
        Assert.That(input.Value, Is.EqualTo(12));
        Assert.That(button.Visibility, Is.EqualTo(Visibility.Visible));

        input.Value = 15;

        Assert.That(control.Value, Is.EqualTo(15));

        control.IsEnabled = false;

        Assert.That(input.IsEnabled, Is.False);
        Assert.That(button.IsEnabled, Is.False);

        control.ShowIncreaseButton = false;

        Assert.That(button.Visibility, Is.EqualTo(Visibility.Collapsed));

        return Task.CompletedTask;
    }

    private static Task VerifyDiceResultDialogAsync()
    {
        DiceResultDialog dialog = new() { DiceResults = [2, 4, 6], AddResults = true, AdditionalText = "Test result" };
        TextBlock results = (TextBlock) dialog.FindName("TextDiceResults");
        TextBlock additional = (TextBlock) dialog.FindName("TextAdditionalText");

        Assert.That(results.Text, Is.EqualTo("12"));
        Assert.That(additional.Text, Is.EqualTo("Test result"));

        return Task.CompletedTask;
    }

    private static Task VerifyNumberDialogAsync()
    {
        Character character = new();
        NumberDialog dialog = new() { RollFunc = () => (5, "Test result") };
        Button roll = (Button) dialog.FindName("BtnRoll");

        Assert.That(character.IsLoaded, Is.False);
        Assert.That(roll.Visibility, Is.EqualTo(Visibility.Visible));

        return Task.CompletedTask;
    }

    private static Task VerifySelectAttributeDialogAsync()
    {
        SelectAttributeDialog dialog = new() { AttributeList = ["MU", "KL"] };
        ComboBox attributes = (ComboBox) dialog.FindName("ComboBoxAttributes");

        Assert.That(attributes.ItemsSource, Is.EqualTo(new[] {"MU", "KL"}));
        Assert.That(attributes.SelectedIndex, Is.Zero);

        return Task.CompletedTask;
    }

    private static Task VerifyAboutDialogAsync()
    {
        AboutDialog dialog = new();
        TextBlock title = (TextBlock) dialog.FindName("ProgramNameAndVersion");
        System.Version version = typeof(Core).Assembly.GetName().Version!;

        Assert.That(title.Text, Is.EqualTo($"Magehelper {version.Major}.{version.Minor}.{version.Build}"));

        return Task.CompletedTask;
    }

    private static async Task VerifyErrorDialogAsync(XamlRoot root)
    {
        Task operation = ErrorMessageHelper.ShowErrorDialog("Test error", root);
        ContentDialog? dialog = null;

        for (int attempt = 0; attempt < 20 && dialog is null; attempt++)
        {
            dialog = VisualTreeHelper.GetOpenPopupsForXamlRoot(root)
                .Select(popup => FindContentDialog(popup.Child))
                .FirstOrDefault(candidate => candidate is not null);

            if (dialog is null)
            {
                await Task.Delay(25);
            }
        }

        Assert.That(dialog, Is.Not.Null);

        try
        {
            Assert.That(dialog!.Content, Is.EqualTo("Test error"));
            Assert.That(dialog.CloseButtonText, Is.EqualTo("OK"));
        }
        finally
        {
            dialog!.Hide();
            await operation;
        }
    }

    private static ContentDialog? FindContentDialog(DependencyObject? element)
    {
        if (element is ContentDialog dialog)
        {
            return dialog;
        }

        if (element is null)
        {
            return null;
        }

        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
        {
            ContentDialog? result = FindContentDialog(VisualTreeHelper.GetChild(element, i));

            if (result is not null)
            {
                return result;
            }
        }

        return null;
    }

    private static async Task WithDialogAsync(ContentDialog dialog, XamlRoot root, Func<Task> verify)
    {
        dialog.XamlRoot = root;
        TaskCompletionSource opened = new();
        dialog.Opened += (_, _) => opened.TrySetResult();
        Windows.Foundation.IAsyncOperation<ContentDialogResult> dialogOperation = dialog.ShowAsync();
        await opened.Task;

        try
        {
            await verify();
        }
        finally
        {
            dialog.Hide();
            await dialogOperation;
        }
    }

    private sealed class DesktopTestApplication(Func<XamlRoot, Task> runTests) : Application
    {
        private Window? _window;

        protected override async void OnLaunched(LaunchActivatedEventArgs args)
        {
            try
            {
                Resources.MergedDictionaries.Add(new XamlControlsResources());
                Resources["BoolToVisibilityConverter"] = new BoolToVisibilityConverter();
                Grid root = new();
                TaskCompletionSource loaded = new();
                root.Loaded += (_, _) => loaded.TrySetResult();
                _window = new() { Content = root };
                _window.Activate();
                await loaded.Task;
                await runTests(root.XamlRoot!);
            }
            finally
            {
                _window?.Close();
                Exit();
            }
        }
    }
}
