#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;
using RyanOS.Engine.Shared.Actions;
using RyanOS.Engine.Shared.Tasks;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;
using YamlDotNet.Serialization.TypeResolvers;
using TaskAction = RyanOS.Engine.Shared.Actions.TaskAction;

namespace RyanOS.Engine.Shared.Parser
{
    public static class PlaybookParser
    {
        public static IDeserializer Deserializer { get; } = new DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .WithTagMapping("!job", typeof(TaskAction))
            .WithTagMapping("!files", typeof(FileAction))
            .WithTagMapping("!svc", typeof(ServiceAction))
            .WithTagMapping("!regkey", typeof(RegistryKeyAction))
            .WithTagMapping("!regval", typeof(RegistryValueAction))
            .WithTagMapping("!storeapp", typeof(AppxAction))
            .WithTagMapping("!syspkg", typeof(SystemPackageAction))
            //.WithTagMapping("!lineInFile", typeof(LineInFileAction))
            .WithTagMapping("!schedule", typeof(ScheduledTaskAction))
            //.WithTagMapping("!user", typeof(UserAction))
            .WithTagMapping("!exec", typeof(RunAction))
            .WithTagMapping("!ps", typeof(PowerShellAction))
            //.WithTagMapping("!shortcut", typeof(ShortcutAction))
            .WithTagMapping("!shell", typeof(CmdAction))
            .WithTagMapping("!kill", typeof(TaskKillAction))
            .WithTagMapping("!pkg", typeof(SoftwareAction))
            .WithTagMapping("!fetch", typeof(DownloadAction))
            //.WithTagMapping("!update", typeof(UpdateAction))
            .WithTagMapping("!stage", typeof(WriteStatusAction))
            .WithNodeTypeResolver(new TaskActionResolver())
            .Build();

        /*
        private ISerializer Serializer { get; } = new SerializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .WithTagMapping("!files", typeof(FileAction))
            .WithTagMapping("!svc", typeof(ServiceAction))
            .WithTagMapping("!regkey", typeof(RegistryKeyAction))
            .WithTagMapping("!regval", typeof(RegistryValueAction))
            .WithTagMapping("!storeapp", typeof(AppxAction))
            .WithTagMapping("!syspkg", typeof(SystemPackageAction))
            .WithTagMapping("!lineInFile", typeof(LineInFileAction))
            .WithTagMapping("!schedule", typeof(ScheduledTaskAction))
            .WithTagMapping("!user", typeof(UserAction))
            .WithTagMapping("!exec", typeof(RunAction))
            .WithTagMapping("!ps", typeof(PowerShellAction))
            .WithTagMapping("!shortcut", typeof(ShortcutAction))
            .WithTagMapping("!shell", typeof(CmdAction))
            .WithTagMapping("!uninstallTask", typeof(UninstallTask))
            .WithTagMapping("!kill", typeof(TaskKillAction))
            .WithTagMapping("!update", typeof(UpdateAction))
            .WithTagMapping("!stage", typeof(WriteStatusAction))
            .WithTypeResolver(new DynamicTypeResolver())
            .EnsureRoundtrip()
            .Build();
            */
    }
}
