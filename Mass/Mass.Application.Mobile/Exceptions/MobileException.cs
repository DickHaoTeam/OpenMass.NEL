using Mass.Application.Exceptions;
using Mass.Domain.Entities.Netease;

namespace Mass.Application.Mobile.Exceptions;

public class MobileException(EntityResponse response) : NeteaseException(response)
{
}
