#nullable enable
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Application.CommonFiles
{
    public interface IFileFormatHandler
    {
        bool CanHandle(FileDataFormat format);

        Task<FileTableData> ReadAsync(
            FileReadOptions options,
            CancellationToken ct = default);

        Task WriteAsync(
            FileWriteOptions options,
            CancellationToken ct = default);
    }
}