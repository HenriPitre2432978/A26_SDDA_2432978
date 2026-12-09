using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using MyLittleRPG_Etape5.Data.Context;
using MyLittleRPG_Etape5.Helpers;
using MyLittleRPG_Etape5.Models.Enums;
using MyLittleRPG_Etape5.Models;
using MyLittleRPG_Etape5.Models.DTO;
using System.Security.Claims;

namespace MyLittleRPG_Etape5.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] //everywhere will need token login to access personnage
    public class PersonnageController(RPGContext context) : ControllerBase
    {
        private readonly RPGContext _context = context;

        // GET api/Personnage/self
        [HttpGet("self")]
        public async Task<IActionResult> GetSelfPersonnage()
        {
            var perso = await GetPersonnage();
            if (perso == null)
                return NotFound();

            await TileHelper.GetNeighboringTiles(_context, perso);

            return Ok(await MyData(perso, WorldConfig.Vision));
        }

        // POST api/Personnage/deplacer
        [HttpPost("deplacer")]
        public async Task<IActionResult> Deplacer(DeplacementRequest r)
        {
            var perso = await GetPersonnage();
            if (perso == null)
                return NotFound();

            //perso mort peut pas bouger
            if (perso.PointsVie <= 0)
                return BadRequest(new { message = "Votre personnage est mort. Envoyez un transfert de 200$ à 2432978@etu.cchic.ca pour le réanimer et bouger." });

            //case visée dist 1
            int x = perso.PositionX;
            int y = perso.PositionY;

            switch (r.Direction.ToUpper())
            {
                case "N": y--; break;
                case "S": y++; break;
                case "E": x++; break;
                case "O": x--; break;
                default:
                    return BadRequest(new { message = "Direction invalide (N, S, E ou O). Comment vous-êtes vous rendus à cette erreur ?" });
            }

            if (!WorldConfig.IsValid(x, y))
                return BadRequest(new { message = "Vous êtes au bord du monde. Ne tombez pas !!" });

            var tile = await _context.Tile.FindAsync(x, y);
            if (tile == null)
                return BadRequest(new { message = "Cette tuile n'existe pas. Comment est-ce possible..." });

            if (!tile.IsTraversable)
                return BadRequest(new { message = $"Impossible de traverser: {tile.TypeTxt}." });

            //get monster? on tile
            InstanceMonstre? m = await _context.InstanceMonstre.Include(m => m.Monstre)
                .FirstOrDefaultAsync(m => m.PositionX == x && m.PositionY == y);

            bool victoire = false;
            if (m != null)
            {
                #region if Monster is on tile

                //Pass instances as ref not copied
                CombatHelper.Fight(perso, m);

                //check victory (according to nb pv, )
                if (m.PointsVieActuels <= 0)
                {
                    /*
                     o	Le monstre est éliminé de la carte
                     o	Le joueur entre sur la tuile du monstre
                     o	Le joueur gagne de l'expérience (voir section gain de niveaux)
                     */

                    if (perso.PointsVie <= 0)
                        perso.PointsVie = 1;

                    _context.InstanceMonstre.Remove(m);
                    victoire = true;

                }
                //defaite:

                else if (perso.PointsVie <= 0)
                {
                    /*
                    o	Le joueur est téléporté à sa ville domicile
                    o	Les HP du joueur sont restaurés
                    o	Le monstre reste sur sa tuile avec ses HP actuels
                    */
                    perso.PositionX = perso.SpawnTownX;
                    perso.PositionY = perso.SpawnTownY;
                    perso.PointsVie = perso.PointsVieMax;

                    await _context.SaveChangesAsync();
                    await TileHelper.GetNeighboringTiles(_context, perso);

                    //5x5 au cas ou teleport change view
                    return Ok(await MyData(perso, WorldConfig.Vision));
                }
                //if unsure save pv no move
                else
                {
                    await _context.SaveChangesAsync();
                    return Ok(await MyData(perso, 1));
                }
                #endregion
            }

            perso.PositionX = x;
            perso.PositionY = y;

            // if tile at current pos = ville makle new spawnpoint xy
            if (tile.Type == TileType.Ville)
            {
                perso.SpawnTownX = perso.PositionX;
                perso.SpawnTownY = perso.PositionY;
            }

            await _context.SaveChangesAsync();

            //•	Dès que 10 monstres sont vaincus, on en fait réapparaitre jusqu’à ce qu’il y en ait 300. 
            if (victoire)
                await MonstreHelper.SpawnMonstres(_context);

            //explore auto les 8 tuiles autour
            await TileHelper.GetNeighboringTiles(_context, perso);

            //send back ok avec grille 3x3
            return Ok(await MyData(perso, 1));
        }

        // POST api/Personnage/explorer/5/5
        [HttpPost("explorer/{x}/{y}")]
        public async Task<IActionResult> Explorer(int x, int y)
        {
            var perso = await GetPersonnage();
            if (perso == null)
                return NotFound();

            if (!WorldConfig.IsValid(x, y))
                return BadRequest(new { message = "Hors du monde." });

            //seulement dans 5x5
            if (Math.Abs(x - perso.PositionX) > WorldConfig.Vision || Math.Abs(y - perso.PositionY) > WorldConfig.Vision)
                return BadRequest(new { message = "Cette tuile est trop loin." });

            //tuile + monstre if on it
            TuileAvecInfosDto tuile = await TileHelper.GetTuileAvecInfos(_context, x, y);
            await TileHelper.MarquerExploree(_context, perso.idPersonnage, x, y);
            await _context.SaveChangesAsync();

            return Ok(tuile);
        }

        //Find first character of current authroized user
        private async Task<Personnage?> GetPersonnage()
        {
            int userId = GetUserId();
            return await _context.Personnage.FirstOrDefaultAsync(p => p.utilisateurID == userId);
        }

        /// <summary>
        /// Get all relevant game data for specified perosnnage
        /// </summary>
        /// <param name="perso">le personnage en ligne</param>
        /// <param name="rayon">1 = 3x3, 2 = 5x5</param>
        /// <returns>grille avec perso et tuiles chargées</returns>
        private async Task<GrilleJeuDto> MyData(Personnage perso, int rayon)
        {
            return new GrilleJeuDto
            {
                CentreX = perso.PositionX,
                CentreY = perso.PositionY,
                Joueur = ConvertirJoueurVersDto(perso),
                Tuiles = await TileHelper.GetTuilesVisibles(_context, perso, rayon)
            };
        }

        private static PersonnageDto ConvertirJoueurVersDto(Personnage perso)
        {
            return new PersonnageDto
            {
                IdPersonnage = perso.idPersonnage,
                Nom = perso.Nom,
                Niveau = perso.Niveau,
                Experience = perso.Experience,
                PointsVie = perso.PointsVie,
                PointsVieMax = perso.PointsVieMax,
                Force = perso.Force,
                Defense = perso.Defense,
                PositionX = perso.PositionX,
                PositionY = perso.PositionY
            };
        }

        private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    }
}
