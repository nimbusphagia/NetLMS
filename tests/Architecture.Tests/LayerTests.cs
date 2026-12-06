using System.Reflection;
using NetArchTest.Rules;

namespace Architecture.Tests;

public class LayerTests
{
    [Theory]
    [InlineData("NetLMS.Domain", new[] { "NetLMS.Application", "NetLMS.Infrastructure", "NetLMS.Api" })]
    [InlineData("NetLMS.Application", new[] { "NetLMS.Infrastructure", "NetLMS.Api" })]
    [InlineData("NetLMS.Infrastructure", new[] { "NetLMS.Api" })]
    public void Layer_does_not_depend_on_outer_layers(string layer, string[] outerLayers)
    {
        var result = Types.InAssembly(Assembly.Load(layer))
            .ShouldNot()
            .HaveDependencyOnAny(outerLayers)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(string.Join(", ", result.FailingTypeNames ?? []));
    }
}
