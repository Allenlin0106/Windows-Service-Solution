using System;
using System.Collections.Generic;
using System.IO;
using RemoteControl.Common.Dtos;
using RemoteControl.DataAccess;

namespace RemoteControl.Business.Files
{
    public sealed class FileService : IFileService
    {
        private readonly IFileStorage _storage;

        public FileService(IFileStorage storage)
        {
            if (storage == null) throw new ArgumentNullException("storage");
            _storage = storage;
        }

        public IEnumerable<FileMetadata> List()
        {
            return _storage.List();
        }

        public FileMetadata GetMetadata(string name)
        {
            return _storage.GetMetadata(name);
        }

        public Stream OpenRead(string name)
        {
            return _storage.OpenRead(name);
        }

        public FileMetadata Upload(string name, Stream content, long? expectedLength)
        {
            _storage.Save(name, content, expectedLength);
            return _storage.GetMetadata(name);
        }

        public void Delete(string name)
        {
            _storage.Delete(name);
        }
    }
}
