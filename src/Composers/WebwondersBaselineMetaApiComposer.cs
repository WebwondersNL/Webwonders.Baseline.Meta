using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Web.Common.ApplicationBuilder;
using Umbraco.Cms.Web.Common.Routing;
using Webwonders.Baseline.Meta.Controllers;
using Webwonders.Baseline.Meta.Infrastructure;
using Webwonders.Baseline.Meta.Options;
using Webwonders.Baseline.Meta.Services;

namespace Webwonders.Baseline.Meta.Composers
{
    public class WebwondersBaselineMetaComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.AddOptions<WebwondersMetaSettings>().Bind(builder.Config.GetSection(WebwondersMetaSettings.ConfigurationName));

            var sitemapEnabled = builder.Config.GetValue($"{WebwondersMetaSettings.ConfigurationName}:Sitemap:Enabled", true);
            
            builder.Services.Configure<UmbracoRequestOptions>(options =>
            {
                string[] allowList = new[] {"/sitemap.xml", "/robots.txt", "/llms.txt"};
                var existing = options.HandleAsServerSideRequest;
                options.HandleAsServerSideRequest = httpRequest =>
                {
                    foreach (string route in allowList)
                    {
                        if (httpRequest.Path.Value != null && httpRequest.Path.Value.Contains(route))
                        {
                            return true;
                        }
                    }
                    return existing(httpRequest);
                };
            });
            
            builder.Services.Configure<UmbracoPipelineOptions>(options =>
            {
                options.AddFilter(new UmbracoPipelineFilter("WebwondersContentSignal")
                {
                    PrePipeline = app => app.Use(async (context, next) =>
                    {
                        var signal = context.RequestServices
                            .GetRequiredService<IOptions<WebwondersMetaSettings>>().Value.ContentSignal;
                        if (signal is { Enabled: true, SendHeaders: true })
                        {
                            context.Response.OnStarting(() =>
                            {
                                context.Response.Headers[Constants.Headers.ContentSignal] = signal.ToSignalValue();
                                context.Response.Headers[Constants.Headers.ContentUsage] = signal.ToUsageValue();
                                return Task.CompletedTask;
                            });
                        }
                        await next();
                    })
                });
            });

            builder.Services.Configure<UmbracoPipelineOptions>(options =>
            {
                options.AddFilter(new UmbracoPipelineFilter(nameof(RobotsController))
                {
                    Endpoints = app => app.UseEndpoints(endpoints =>
                    {
                        endpoints.MapControllerRoute(
                            "Robots Controller",
                            "/robots.txt",
                            new { Controller = "Robots", Action = "Robots" });
                    })
                });
            });
            
            if (sitemapEnabled)
            {
                builder.Services.Configure<UmbracoPipelineOptions>(options =>
                {
                    options.AddFilter(new UmbracoPipelineFilter(nameof(SitemapController))
                    {
                        Endpoints = app => app.UseEndpoints(endpoints =>
                        {
                            endpoints.MapControllerRoute(
                                "Sitemap Controller",
                                "/sitemap.xml",
                                new { Controller = "Sitemap", Action = "Sitemap" });

                            endpoints.MapControllerRoute(
                                "Sitemap Controller with culture",
                                "/{culture}/sitemap.xml",
                                new { Controller = "Sitemap", Action = "Sitemap" }
                            );
                        })
                    });
                });
            }
            else
            {
                builder.Services.AddMvcCore().ConfigureApplicationPartManager(manager =>
                    manager.FeatureProviders.Add(new ExcludeControllersFeatureProvider(typeof(SitemapController))));
            }
            
            builder.Services.Configure<UmbracoPipelineOptions>(options =>
            {
                options.AddFilter(new UmbracoPipelineFilter(nameof(LlmsTxtController))
                {
                    Endpoints = app => app.UseEndpoints(endpoints =>
                    {
                        endpoints.MapControllerRoute(
                            "LlmsTxt Controller",
                            "/llms.txt",
                            new { Controller = "LlmsTxt", Action = "LlmsTxt" });

                        endpoints.MapControllerRoute(
                            "LlmsTxt Controller with culture",
                            "/{culture}/llms.txt",
                            new { Controller = "LlmsTxt", Action = "LlmsTxt" });
                    })
                });
            });

            builder.Services.AddScoped<ILanguageService, LanguageService>();
        }
    }
}
