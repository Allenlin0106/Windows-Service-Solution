using System.Collections.Generic;
using System.IO;
using RemoteControl.Common.Dtos;

namespace RemoteControl.DataAccess
{
    public interface IFileStorage
    {
        IEnumerable<FileMetadata> List();
        bool Exists(string name);
        FileMetadata GetMetadata(string name);
        Stream OpenRead(string name);
        void Save(string name, Stream source, long? expectedLength);
        void Delete(string name);
    }
}
