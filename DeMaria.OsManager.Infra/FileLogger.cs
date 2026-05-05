using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace DeMaria.OsManager.Infra
{
    public class FileLogger
    {
        private readonly string _directoryPath;

        public FileLogger(string directoryPath)
        {
            _directoryPath = Path.GetFullPath(directoryPath);
            Directory.CreateDirectory(_directoryPath);
        }

        public void LogError(string message, Exception exception)
        {
            var filePath = Path.Combine(_directoryPath, "app-" + DateTime.Now.ToString("yyyyMMdd") + ".log");
            var builder = new StringBuilder();
            builder.AppendLine("[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] ERROR");
            builder.AppendLine(message);
            builder.AppendLine(exception.ToString());
            builder.AppendLine(new string('-', 80));
            File.AppendAllText(filePath, builder.ToString(), Encoding.UTF8);
            Trace.WriteLine(builder.ToString());
        }
    }
}
