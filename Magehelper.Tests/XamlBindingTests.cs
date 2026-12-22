using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Magehelper.Models;
using Microsoft.UI.Xaml;
using NUnit.Framework;

namespace Magehelper.Tests;

[TestFixture]
public class XamlBindingTests
{
    private static readonly XNamespace _xamlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";

    public static IEnumerable<string> ViewFiles => Directory
        .GetFiles(Path.Combine(AppContext.BaseDirectory, "ViewSources"), "*.xaml", SearchOption.AllDirectories)
        .Select(path => Path.GetRelativePath(Path.Combine(AppContext.BaseDirectory, "ViewSources"), path));

    [TestCaseSource(nameof(ViewFiles))]
    public void ViewClassAndRootBindingsExist(string relativePath)
    {
        XElement root = XElement.Load(Path.Combine(AppContext.BaseDirectory, "ViewSources", relativePath));
        string? className = (string?) root.Attribute(_xamlNamespace + "Class");

        Assert.That(className, Is.Not.Null, relativePath);

        Assembly assembly = typeof(Core).Assembly;
        Type? viewType = assembly.GetType(className!);

        Assert.That(viewType, Is.Not.Null, className);
        Assert.That(typeof(FrameworkElement).IsAssignableFrom(viewType), Is.True, className);

        XElement? context = root.Elements()
            .FirstOrDefault(element => element.Name.LocalName.EndsWith(".DataContext", StringComparison.Ordinal));

        XElement? model = context?.Elements().SingleOrDefault();
        Type? viewModelType;

        if (model is not null && model.Name.NamespaceName.StartsWith("using:", StringComparison.Ordinal))
        {
            viewModelType = assembly.GetType(model.Name.NamespaceName[6..] + "." + model.Name.LocalName);

            Assert.That(viewModelType, Is.Not.Null, model.Name.ToString());
        }
        else
        {
            string conventionalName = className!.Replace(".Views.", ".ViewModels.") + "ViewModel";
            viewModelType = assembly.GetType(conventionalName);
        }

        if (viewModelType is null)
        {
            return;
        }

        List<string> missingBindings = [];

        foreach (XElement element in root.DescendantsAndSelf())
        {
            if (element.Ancestors().Any(ancestor => ancestor.Name.LocalName is "DataTemplate" or "ControlTemplate") ||
                element.AncestorsAndSelf().Any(ancestor => ancestor != root &&
                    ancestor.Attributes().Any(attribute => attribute.Name.LocalName == "DataContext")))
            {
                continue;
            }

            foreach (XAttribute attribute in element.Attributes())
            {
                Match binding = Regex.Match(attribute.Value, @"^\{Binding\s+(?:Path=)?([A-Za-z_][\w.]*)\s*(?:[,}])");

                if (!binding.Success || attribute.Value.Contains("ElementName=") || attribute.Value.Contains("RelativeSource="))
                {
                    continue;
                }

                string path = binding.Groups[1].Value;
                Type? propertyType = viewModelType;

                XElement? columns = element.Ancestors()
                    .FirstOrDefault(ancestor => ancestor.Name.LocalName == "TableView.Columns");

                if (columns is not null)
                {
                    string? itemsSource = (string?) columns.Parent?.Attribute("ItemsSource");
                    Match source = Regex.Match(itemsSource ?? string.Empty, @"^\{Binding\s+([A-Za-z_]\w*)\s*(?:[,}])");
                    Type? collectionType = viewModelType.GetProperty(source.Groups[1].Value)?.PropertyType;

                    propertyType = collectionType?.GetInterfaces().Append(collectionType)
                        .FirstOrDefault(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEnumerable<>))
                        ?.GetGenericArguments()[0];
                }

                foreach (string part in path.Split('.'))
                {
                    propertyType = propertyType?.GetProperty(part)?.PropertyType;
                }

                if (propertyType is null)
                {
                    missingBindings.Add(path);
                }
            }
        }

        Assert.That(missingBindings.Distinct(), Is.Empty, $"Missing root bindings on {viewModelType.Name}");
    }

    [TestCaseSource(nameof(ViewFiles))]
    public void EveryDeclaredEventHandlerExistsOnItsView(string relativePath)
    {
        XElement root = XElement.Load(Path.Combine(AppContext.BaseDirectory, "ViewSources", relativePath));
        string className = (string) root.Attribute(_xamlNamespace + "Class")!;
        Type view = typeof(Core).Assembly.GetType(className, throwOnError: true)!;

        string[] eventNames = ["Click", "Checked", "Unchecked", "Loaded", "Unloaded", "KeyDown", "SelectionChanged",
            "ValueChanged", "Toggled", "DataContextChanged", "PrimaryButtonClick"];

        string[] handlers = [.. root.DescendantsAndSelf().Attributes()
            .Where(attribute => eventNames.Contains(attribute.Name.LocalName) &&
                !attribute.Value.StartsWith('{'))
            .Select(attribute => attribute.Value).Distinct()];

        MethodInfo[] methods = view.GetMethods(
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

        string[] missing = [.. handlers.Where(handler => !methods.Any(method => method.Name == handler))];

        Assert.That(missing, Is.Empty, $"Missing event handlers on {view.Name}");
    }
}
