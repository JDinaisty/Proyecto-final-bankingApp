using Microsoft.AspNetCore.Mvc;

namespace RealEstateApi.Controllers
{
    [Route("api/v{version:apiVersion}/[controller]")] // api/v1/controller/
    [ApiController]
    public abstract class BaseApiController : ControllerBase
    {
    }
}
