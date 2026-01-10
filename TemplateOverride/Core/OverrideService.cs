using System.Reflection;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Services;
using SPTarkov.Server.Core.Utils;
using Path = System.IO.Path;

namespace TemplateOverride.Core;

/// <summary>
/// 加载模组数据并覆写已有数据库
/// </summary>
[Injectable(InjectionType.Singleton, TypePriority = OnLoadOrder.TraderRegistration - 2)]
public sealed class OverrideService(
    ModLogger modLogger,
    DatabaseService databaseService,
    BackupService backupService,
    JsonUtil jsonUtil): IOnLoad
{
    public Dictionary<MongoId, TemplateItem?> Override { get; private set; } = new();
    
    private readonly string _modDataPath = Path.Combine(modLogger.PathToModFolder, "items.json");

    public async Task LoadOverrideAsync()
    {
        if (!File.Exists(_modDataPath))
        {
            await File.WriteAllTextAsync(_modDataPath, jsonUtil.Serialize(Override));
        }
        Dictionary<MongoId, TemplateItem?>? load;
        try
        {
            load = await jsonUtil.DeserializeFromFileAsync<Dictionary<MongoId, TemplateItem?>>(_modDataPath);
            if (load is not null)
            {
                modLogger.Debug($"已加载{load.Values.Count(x => x is not null)}条覆盖数据");
            }
        }
        catch (Exception e)
        {
            modLogger.Error($"从{_modDataPath}加载数据时出错:", e);
            load = null;
        }
        Override = load ?? Override;
        if (load == null)
        {
            modLogger.Error($"无法从{_modDataPath}加载到有效数据");
        }
    }
    
    public async Task SaveOverrideAsync()
    {
        await File.WriteAllTextAsync(_modDataPath, jsonUtil.Serialize(Override));
    }
    
    public void ClearOverride(MongoId tplId)
    {
        Override[tplId] = null;
    }
    
    public async Task OnLoad()
    {
        await LoadOverrideAsync();
        OverrideSptData();
    }
    
    /// <summary>
    /// 负责根据模组已保存的数据覆写模板
    /// </summary>
    private void OverrideSptData()
    {
        Dictionary<MongoId,TemplateItem> items = databaseService.GetTemplates().Items;
        int overridesCount = 0, jump = 0;
        foreach ((MongoId id, TemplateItem? overrideProperties) in Override)
        {
            TemplateItem? item = items.GetValueOrDefault(id);
            if (overrideProperties is null || item?.Properties is null)
            {
                jump++;
                continue;
            }

            TemplateItemProperties? target = item.Properties;
            Type targetType = target.GetType();

            foreach (MemberInfo member in overrideProperties.GetType().GetMembers())
            {
                object? value = member.MemberType switch
                {
                    MemberTypes.Property => ((PropertyInfo)member).GetValue(overrideProperties),
                    MemberTypes.Field => ((FieldInfo)member).GetValue(overrideProperties),
                    _ => null,
                };

                if (value is null)
                {
                    continue;
                }

                MemberInfo? targetMember = targetType.GetMember(member.Name).FirstOrDefault();
                if (targetMember is null)
                {
                    continue;
                }

                switch (targetMember.MemberType)
                {
                    case MemberTypes.Property:
                        PropertyInfo prop = (PropertyInfo)targetMember;
                        if (prop.CanWrite)
                        {
                            prop.SetValue(target, value);
                        }

                        break;

                    case MemberTypes.Field:
                        FieldInfo field = (FieldInfo)targetMember;
                        if (!field.IsInitOnly)
                        {
                            field.SetValue(target, value);
                        }

                        break;
                }
            }

            overridesCount++;
        }
        
        modLogger.Info($"覆盖了{overridesCount}个物品模板，跳过{jump}个");
    }
}