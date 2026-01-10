using System.Reflection;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Utils;
using TemplateOverride.Core.Models;

namespace TemplateOverride.Core;

// ReSharper disable once ClassNeverInstantiated.Global
[Injectable(InjectionType = InjectionType.Singleton, TypePriority = OnLoadOrder.PostDBModLoader + 1)]
public sealed class ModLogger(ModHelper modHelper,
    ISptLogger<ModLogger> logger,
    JsonUtil jsonUtil,
    ModMetadata modMetadata): IOnLoad
{
    private StreamWriter? _logFile;
    public ModConfigData Config { get; private set; } = null!;

    public string PathToModFolder { get; private set; } = string.Empty;
    
    /// <summary>
    /// 本模组元数据
    /// </summary>
    public readonly ModMetadata Metadata = modMetadata;

    private readonly Lock _logLock = new();

    public async Task OnLoad()
    {
        PathToModFolder = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());
        PathToModFolder = Path.Combine(PathToModFolder, "data");
        
        // logger.Info($"pathToMod: {pathToMod}");
        string logPath = Path.Combine(PathToModFolder, "log.log");
        
        Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
        
        try
        {
            if (!File.Exists(logPath))
            {
                File.CreateText(logPath).Close();
            }
            lock (_logLock)
            {
                _logFile = new StreamWriter(logPath);
            }
        }
        catch (Exception ex)
        {
            _logFile = null;
            logger.Error($"由于{ex.Message}, 无法获取模组日志流");
        }
        
        string configPath = Path.Combine(PathToModFolder, "config.json");

        if (File.Exists(configPath))
        {
            ModConfigData? configData = null;
            try
            {
                configData = await jsonUtil.DeserializeFromFileAsync<ModConfigData>(configPath);
            }
            catch (Exception e)
            {
                Error("加载模组配置文件时出现错误", e);
            }
            Config = configData ?? new ModConfigData();
        }
        
        await File.WriteAllTextAsync(configPath, jsonUtil.Serialize(Config, true));
        
        Debug("TemplateOverride模组日志与配置加载完毕");

        // logger.Info($"读取到的配置: {jsonUtil.Serialize(_configs)}");
    }

    private void Log(string mode, string message)
    {
        if (_logFile == null)
        {

        }
        else
        {
            lock (_logLock)
            {
                using StreamWriter sw = new(_logFile.BaseStream, _logFile.Encoding, 1024, true);
                sw.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {mode} - {message}");
                // using 语句结束时自动调用 Dispose 和 Flush
            }
        }
    }

    public void Info(string message)
    {
        Log("Info", message);
        logger.Info($"[TemplateOverride] {message}");
    }

    public void Debug(string message)
    {
        Log("Debug", message);
        logger.Debug($"[TemplateOverride] {message}");
    }

    public void Warn(string message)
    {
        Log("Warn", message);
        logger.Warning($"[TemplateOverride] {message}");
    }

    public void Error(string message, Exception? ex = null)
    {
        string logMessage = message;
        if (ex != null)
        {
            // 可以控制堆栈信息的详细程度
            logMessage += $"\n\tException Type: {ex.GetType().Name}";
            logMessage += $"\n\tMessage: {ex.Message}";
            logMessage += $"\n\tStack Trace: {ex.StackTrace}";

            // 如果有内部异常
            if (ex.InnerException != null)
            {
                logMessage += $"\n\tInner Exception: {ex.InnerException.Message}";
            }
        }
        else
        {
            logMessage += $"\n\tStack Trace: {Environment.StackTrace}";
        }
        Log("Error", logMessage);
        logger.Error($"[TemplateOverride] {logMessage}");
    }

    public void LogError(Exception e, string where, string? message = null)
    {
        Log("Error", $"where: {where}\nmessage: {e.GetType().Name}({e.Message})\nstack: {e.StackTrace}\nLogMessage: {message}\n");
    }
}