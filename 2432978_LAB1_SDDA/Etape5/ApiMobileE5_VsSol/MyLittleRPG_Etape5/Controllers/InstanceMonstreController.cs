using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyLittleRPG_Etape5.Data.Context;
using MyLittleRPG_Etape5.Helpers;
using MyLittleRPG_Etape5.Models.DTO;

namespace MyLittleRPG_Etape5.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class InstanceMonstreController(RPGContext context) : ControllerBase
    {
        private readonly RPGContext _context = context;

        // GET api/InstanceMonstre/5/5
        [HttpGet("{x}/{y}")]
        public async Task<ActionResult<InstanceMonstreDto>> GetMonstre(int x, int y)
        {
            var monstre = await _context.InstanceMonstre
                .Include(m => m.Monstre)
                .FirstOrDefaultAsync(m => m.PositionX == x && m.PositionY == y);

            if (monstre == null)
                return NotFound(new { message = "Aucun monstre sur cette tuile." });

            return Ok(TileHelper.ConvertirInstanceMonstreVersDto(monstre));
        }
    }
}
