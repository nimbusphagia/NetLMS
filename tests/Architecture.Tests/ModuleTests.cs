using System.Reflection;
using NetArchTest.Rules;

namespace Architecture.Tests;

public class ModuleTests
{
    private const string Application = "NetLMS.Application";

    // A module may read another one's entities, but changes them only through its I*Api interface:
    // never through its services or the class behind that interface
    [Fact]
    public void Modules_change_each_other_only_through_their_api()
    {
        Type[] types = Assembly.Load(Application).GetTypes();
        string[] modules = [.. types
            .Select(type => type.Namespace)
            .OfType<string>()
            .Where(name => name.StartsWith($"{Application}.", StringComparison.Ordinal) && !name.StartsWith($"{Application}.Common", StringComparison.Ordinal))
            .Distinct()];

        List<string> failures = [];
        foreach (string module in modules)
        {
            string[] internals = [.. types
                .Where(type => type.Namespace == module && type.IsClass)
                .Where(type => type.Name.EndsWith("Service", StringComparison.Ordinal)
                    || type.GetInterfaces().Any(contract => contract.Name.StartsWith('I') && contract.Name.EndsWith("Api", StringComparison.Ordinal)))
                .Select(type => type.FullName!)];
            foreach (string other in modules.Where(other => other != module))
            {
                var result = Types.InAssembly(Assembly.Load(Application))
                    .That()
                    .ResideInNamespace(other)
                    .ShouldNot()
                    .HaveDependencyOnAny(internals)
                    .GetResult();
                failures.AddRange(result.FailingTypeNames ?? []);
            }
        }

        modules.ShouldNotBeEmpty();
        failures.ShouldBeEmpty();
    }
}
