using MudBlazor.Services;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Servers;

namespace TemplateOverride.Core;

[Injectable]
public class RouteOutput(
    ModLogger modLogger,
    HttpServer httpServer,
    WebApplicationBuilder builder): IOnLoad
{
    public Task OnLoad()
    {
        builder.Services.AddMudServices();
        
        modLogger.Info($"WeiUI run at {httpServer.ListeningUrl()}/TemplateOverride");
        return Task.CompletedTask;
    }
}