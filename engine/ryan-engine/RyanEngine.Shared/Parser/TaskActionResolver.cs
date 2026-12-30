
using System;
using RyanOS.Engine.Shared.Actions;
using RyanOS.Engine.Shared.Tasks;
using YamlDotNet.Core.Events;
using YamlDotNet.Serialization;
using TaskAction = RyanOS.Engine.Shared.Actions.TaskAction;

namespace RyanOS.Engine.Shared.Parser
{
    internal class TaskActionResolver : INodeTypeResolver
    {
        public bool Resolve(NodeEvent? nodeEvent, ref Type currentType)
        {
            if (!currentType.IsInterface || currentType != typeof(ITaskAction))
            {
                return false;
            }

            switch (nodeEvent?.Tag.Value)
            {
                case "!files:":
                    currentType = typeof(FileAction);
                    return true;
                case "!svc:":
                    currentType = typeof(ServiceAction);
                    return true;
                //case "!user:":
                //    currentType = typeof(UserAction);
                //    return true;
                case "!exec:":
                    currentType = typeof(RunAction);
                    return true;
                case "!ps:":
                    currentType = typeof(PowerShellAction);
                    return true;
                //case "!shortcut:":
                //    currentType = typeof(ShortcutAction);
                //    return true;
                case "!shell:":
                    currentType = typeof(CmdAction);
                    return true;
                case "!schedule:":
                    currentType = typeof(ScheduledTaskAction);
                    return true;
                //case "!lineInFile:":
                //    currentType = typeof(LineInFileAction);
                //    return true;
                case "!regkey:":
                    currentType = typeof(RegistryKeyAction);
                    return true;
                case "!regval:":
                    currentType = typeof(RegistryValueAction);
                    return true;
                case "!storeapp:":
                    currentType = typeof(AppxAction);
                    return true;
                case "!syspkg:":
                    currentType = typeof(SystemPackageAction);
                    return true;
                case "!kill:":
                    currentType = typeof(TaskKillAction);
                    return true;
                case "!pkg:":
                    currentType = typeof(SoftwareAction);
                    return true;
                case "!fetch:":
                    currentType = typeof(DownloadAction);
                    return true;
                //case "!update:":
                //    currentType = typeof(UpdateAction);
                //    return true;
                case "!stage:":
                    currentType = typeof(WriteStatusAction);
                    return true;
                case "!job:":
                    currentType = typeof(TaskAction);
                    return true;
                default:
                    return false;
            }
        }
    }
}