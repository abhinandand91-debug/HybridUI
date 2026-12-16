using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HybridUI.Tests
{
    // Installed for one test: the first error log throws instead of logging, which makes an exception escape
    // HybridUI's step guards at a point no guard covers. Restores the previous handler on Dispose.
    internal sealed class ThrowOnceLogHandler : ILogHandler, IDisposable
    {
        private readonly ILogHandler m_Inner;

        public ThrowOnceLogHandler()
        {
            m_Inner = Debug.unityLogger.logHandler;
            Debug.unityLogger.logHandler = this;
        }

        public InvalidOperationException Thrown { get; private set; }

        public void LogFormat(LogType logType, Object context, string format, params object[] args)
        {
            if (logType == LogType.Error && Thrown == null)
            {
                Thrown = new InvalidOperationException("log handler boom");
                throw Thrown;
            }

            m_Inner.LogFormat(logType, context, format, args);
        }

        public void LogException(Exception exception, Object context)
        {
            m_Inner.LogException(exception, context);
        }

        public void Dispose()
        {
            Debug.unityLogger.logHandler = m_Inner;
        }
    }
}
