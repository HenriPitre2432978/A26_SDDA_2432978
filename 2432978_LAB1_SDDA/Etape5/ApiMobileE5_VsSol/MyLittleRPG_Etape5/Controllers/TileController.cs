using Microsoft.AspNetCore.Mvc;
using MyLittleRPG_Etape5.Data.Context;
using MyLittleRPG_Etape5.Helpers;
using MyLittleRPG_Etape5.Models;
using MyLittleRPG_Etape5.Models.DTO;

namespace MyLittleRPG_Etape5.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TileController : ControllerBase
    {
        private readonly RPGContext _context;
        public TileController(RPGContext context) => _context = context;

        //GET api/Tile/5/5
        [HttpGet("{x}/{y}")]
        public async Task<ActionResult<TuileAvecInfosDto>> GetTile(int x, int y)
        {
            if (!WorldConfig.IsValid(x, y))
                return NotFound();

            //tuile + monstre 
            return await TileHelper.GetTuileAvecInfos(_context, x, y);
        }

    }

}
