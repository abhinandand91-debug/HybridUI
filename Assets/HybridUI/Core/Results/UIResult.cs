using System;
using System.Collections.Generic;

namespace HybridUI.Core
{
    // Outcome of one UI instance. Value is meaningful for Completed only; Exception for Failed only.
    // CleanupErrors is null unless cleanup threw; it never changes the status, value or primary exception (ADR-0007).
    public readonly struct UIResult<T>
    {
        public UIResult(UIResultStatus status, T value, Exception exception, IReadOnlyList<Exception> cleanupErrors)
        {
            Status = status;
            Value = value;
            Exception = exception;
            CleanupErrors = cleanupErrors;
        }

        public UIResultStatus Status { get; }

        public T Value { get; }

        public Exception Exception { get; }

        public IReadOnlyList<Exception> CleanupErrors { get; }

        public bool IsCompleted
        {
            get
            {
                return Status == UIResultStatus.Completed;
            }
        }

        public override string ToString()
        {
            if (Status == UIResultStatus.Completed)
            {
                return "Completed: " + Value;
            }

            return Status.ToString();
        }
    }
}
