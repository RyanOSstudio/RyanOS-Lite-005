using System;
using RyanOS.Engine.Shared.Tasks;

namespace RyanOS.Engine.Shared.Exceptions
{
    public class ErrorHandlingException : Exception
    {
        public ErrorHandlingException(TaskAction.ExitCodeAction action, string message) => (Action, Message) = (action, message);
        public TaskAction.ExitCodeAction Action { get; set; }
        public new string Message { get; set; }
    }
}
