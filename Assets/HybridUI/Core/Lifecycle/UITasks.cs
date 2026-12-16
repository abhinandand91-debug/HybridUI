using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace HybridUI.Core
{
    // Supervised fire-and-forget: a task nobody awaits still has its fault logged instead of lost.
    internal static class UITasks
    {
        public static void Forget(Task task, string operation)
        {
            if (task.IsCompleted)
            {
                LogIfFaulted(task, operation);
                return;
            }

            task.ContinueWith(completed => LogIfFaulted(completed, operation), CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        }

        private static void LogIfFaulted(Task task, string operation)
        {
            if (task.IsFaulted)
            {
                Debug.LogError("HybridUI " + operation + " failed: " + task.Exception);
            }
        }
    }
}
