using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

namespace RemoteControl.DataAccess.Logging
{
    public sealed class FileLogger : IDisposable
    {
        private readonly string _directory;
        private readonly string _filePrefix;
        private readonly BlockingCollection<string> _queue;
        private readonly Thread _worker;
        private readonly CancellationTokenSource _cts;
        private readonly object _fileLock = new object();

        public FileLogger(string directory, string filePrefix)
        {
            if (string.IsNullOrEmpty(directory)) throw new ArgumentNullException("directory");
            if (string.IsNullOrEmpty(filePrefix)) throw new ArgumentNullException("filePrefix");

            _directory = directory;
            _filePrefix = filePrefix;
            _queue = new BlockingCollection<string>(new ConcurrentQueue<string>(), 10000);
            _cts = new CancellationTokenSource();

            Directory.CreateDirectory(_directory);

            _worker = new Thread(ProcessLoop)
            {
                IsBackground = true,
                Name = "FileLogger-" + filePrefix
            };
            _worker.Start();
        }

        public void Enqueue(string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            if (_queue.IsAddingCompleted) return;

            try
            {
                _queue.TryAdd(line, 0);
            }
            catch (InvalidOperationException)
            {
                /* collection completed */
            }
        }

        private void ProcessLoop()
        {
            List<string> batch = new List<string>(64);
            CancellationToken token = _cts.Token;

            try
            {
                foreach (string line in _queue.GetConsumingEnumerable(token))
                {
                    batch.Add(line);

                    while (batch.Count < 64 && _queue.TryTake(out string next))
                    {
                        batch.Add(next);
                    }

                    WriteBatch(batch);
                    batch.Clear();
                }
            }
            catch (OperationCanceledException)
            {
                /* shutdown */
            }
            finally
            {
                if (batch.Count > 0)
                {
                    WriteBatch(batch);
                }
            }
        }

        private void WriteBatch(List<string> batch)
        {
            string path = Path.Combine(_directory,
                _filePrefix + "-" + DateTime.UtcNow.ToString("yyyyMMdd") + ".log");

            StringBuilder sb = new StringBuilder(batch.Count * 256);
            foreach (string line in batch)
            {
                sb.AppendLine(line);
            }

            lock (_fileLock)
            {
                try
                {
                    File.AppendAllText(path, sb.ToString(), Encoding.UTF8);
                }
                catch (IOException)
                {
                    /* best-effort; avoid cascading failures */
                }
                catch (UnauthorizedAccessException)
                {
                    /* best-effort */
                }
            }
        }

        public void Dispose()
        {
            try
            {
                _queue.CompleteAdding();
                if (!_worker.Join(TimeSpan.FromSeconds(5)))
                {
                    _cts.Cancel();
                    _worker.Join(TimeSpan.FromSeconds(2));
                }
            }
            finally
            {
                _cts.Dispose();
                _queue.Dispose();
            }
        }
    }
}
