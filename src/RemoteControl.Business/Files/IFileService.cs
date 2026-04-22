using System.Collections.Generic;
using System.IO;
using RemoteControl.Common.Dtos;

namespace RemoteControl.Business.Files
{
    public interface IFileService
    {
        IEnumerable<FileMetadata> List();
        FileMetadata GetMetadata(string name);
        Stream OpenRead(string name);
        FileMetadata Upload(string name, Stream content, long? expectedLength);
        void Delete(string name);
    }
}
