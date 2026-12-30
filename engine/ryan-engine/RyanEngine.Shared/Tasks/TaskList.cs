using System.Collections.Generic;

namespace RyanOS.Engine.Shared.Tasks
{
    public class TaskList
    {
        public List<UninstallTask> uninstallTasks { get; set; } = new List<UninstallTask> { };
    }
}
