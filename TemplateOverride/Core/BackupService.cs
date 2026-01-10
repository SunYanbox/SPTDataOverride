using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Services;
using SPTarkov.Server.Core.Utils.Cloners;

namespace TemplateOverride.Core;

/// <summary>
/// 对数据库内倒数第加载， 备份已有数据
/// </summary>
[Injectable(InjectionType.Singleton, TypePriority = OnLoadOrder.TraderRegistration - 3)]
public class BackupService(DatabaseService databaseService, ModLogger modLogger, ICloner cloner): IOnLoad
{
    private readonly Dictionary<MongoId, TemplateItem> _backups = new();
    
    public IReadOnlyDictionary<MongoId, TemplateItem> Backups => _backups;
    
    public Task OnLoad()
    {
        foreach ((MongoId id, TemplateItem templateItem) in databaseService.GetTemplates().Items)
        {
            TemplateItem? clone = cloner.Clone(templateItem);
            if (clone is null) continue;
            _backups.Add(id, clone);
        }
        modLogger.Debug($"已备份{_backups.Count}条物品模板");
        return Task.CompletedTask;
    }
}