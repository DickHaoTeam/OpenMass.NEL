using Mass.Application.Exceptions;
using Mass.Domain.Entities.Netease;

namespace Mass.Application.Desktop.Exceptions;

public class DesktopException(EntityResponse response) : NeteaseException(response)
{
}
