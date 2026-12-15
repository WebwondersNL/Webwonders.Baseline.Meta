using System.Reflection;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace Webwonders.Baseline.Meta.Infrastructure;

/// <summary>Removes controllers that are switched off in configuration, including their attribute routes.</summary>
internal sealed class ExcludeControllersFeatureProvider(params Type[] excluded) : IApplicationFeatureProvider<ControllerFeature>
{
    public void PopulateFeature(IEnumerable<ApplicationPart> parts, ControllerFeature feature)
    {
        foreach (var controller in feature.Controllers.Where(c => excluded.Contains(c.AsType())).ToList())
        {
            feature.Controllers.Remove(controller);
        }
    }
}
