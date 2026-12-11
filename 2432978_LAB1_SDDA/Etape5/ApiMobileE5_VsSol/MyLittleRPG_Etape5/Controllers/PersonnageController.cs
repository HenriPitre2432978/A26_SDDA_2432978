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
            var player = await GetPersonnage();
            if (player == null)
                return NotFound();

            await TileHelper.GetNeighboringTiles(_context, player);

            return Ok(await MyData(player, WorldConfig.Vision));
        }

        // POST api/Personnage/deplacer
        [HttpPost("deplacer")]
        public async Task<IActionResult> Deplacer(DeplacementRequest r)
        {
            var player = await GetPersonnage();
            if (player == null)
                return NotFound();

            //player mort peut pas bouger
            if (player.PointsVie <= 0)
                return BadRequest(new { message = "Votre personnage est mort. Envoyez un transfert de 200$ à 2432978@etu.cchic.ca pour le réanimer et bouger." });

            //case visée dist 1
            int x = player.PositionX;
            int y = player.PositionY;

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

            bool win = false;
            FightResultDTO? fightDto = null;

            if (m != null)
            {
                #region if Monster is on tile, fight and gain xp

                //Pass instances as ref not copied
                fightDto = CombatHelper.Fight(player, m);

                //check victory (according to nb pv, )
                if (m.CurrentHP <= 0)
                {
                    /*
                     o	Le monstre est éliminé de la carte
                     o	Le joueur entre sur la tuile du monstre
                     o	Le joueur gagne de l'expérience (voir section gain de niveaux)
                     */
                    win = true;

                    if (player.PointsVie <= 0)
                        player.PointsVie = 1;

                    _context.InstanceMonstre.Remove(m);

                    fightDto.XpGain = CombatHelper.CalcAndGainXP(player, m);
                    fightDto.TxtResult = FightResult.Victoire;
                }
                //defaite:

                else if (player.PointsVie <= 0)
                {
                    /*
                    o	Le joueur est téléporté à sa ville domicile
                    o	Les HP du joueur sont restaurés
                    o	Le monstre reste sur sa tuile avec ses HP actuels
                    */
                    player.PositionX = player.SpawnTownX;
                    player.PositionY = player.SpawnTownY;
                    player.PointsVie = player.PointsVieMax;

                    await _context.SaveChangesAsync();
                    await TileHelper.GetNeighboringTiles(_context, player);

                    fightDto.TxtResult = FightResult.Defaite;

                    //5x5 au cas ou teleport change view
                    GameGridDto gridDefaite = await MyData(player, WorldConfig.Vision);
                    gridDefaite.Combat = fightDto;
                    return Ok(gridDefaite);
                }
                //if unsure save pv no move
                else
                {
                    await _context.SaveChangesAsync();

                    fightDto.TxtResult = FightResult.Indecis;

                    GameGridDto gridIndecis = await MyData(player, 1);
                    gridIndecis.Combat = fightDto;
                    return Ok(gridIndecis);
                }
                #endregion
            }

            player.PositionX = x;
            player.PositionY = y;

            // if tile at current pos = ville makle new spawnpoint xy
            if (tile.Type == TileType.Ville)
            {
                player.SpawnTownX = player.PositionX;
                player.SpawnTownY = player.PositionY;
            }

            await _context.SaveChangesAsync();

            //•	Dès que 10 monstres sont vaincus, on en fait réapparaitre jusqu’à ce qu’il y en ait 300. 
            if (win)
                await MonstreHelper.SpawnMonstres(_context);

            //explore auto les 8 tuiles autour
            await TileHelper.GetNeighboringTiles(_context, player);

            //send back ok avec grille 3x3
            //combat = null si pas de monstre, sinon resultat victoire
            GameGridDto grid = await MyData(player, 1);
            grid.Combat = fightDto;
            return Ok(grid);
        }

        // POST api/Personnage/explorer/5/5
        [HttpPost("explorer/{x}/{y}")]
        public async Task<IActionResult> Explorer(int x, int y)
        {
            var player = await GetPersonnage();
            if (player == null)
                return NotFound();

            if (!WorldConfig.IsValid(x, y))
                return BadRequest(new { message = "Hors du monde." });

            //seulement dans 5x5
            if (Math.Abs(x - player.PositionX) > WorldConfig.Vision || Math.Abs(y - player.PositionY) > WorldConfig.Vision)
                return BadRequest(new { message = "Cette tuile est trop loin." });

            //tuile + monstre if on it
            TileDataDto tuile = await TileHelper.GetTuileAvecInfos(_context, x, y);
            await TileHelper.MarquerExploree(_context, player.idPersonnage, x, y);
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
        /// <param name="player">le personnage en ligne</param>
        /// <param name="rayon">1 = 3x3, 2 = 5x5</param>
        /// <returns>grille avec player et tuiles chargées</returns>
        private async Task<GameGridDto> MyData(Personnage player, int rayon)
        {
            return new GameGridDto
            {
                CentreX = player.PositionX,
                CentreY = player.PositionY,
                Joueur = ConvertirJoueurVersDto(player),
                Tuiles = await TileHelper.GetTuilesVisibles(_context, player, rayon)
            };
        }

        private static PlayerDto ConvertirJoueurVersDto(Personnage player)
        {
            return new PlayerDto
            {
                IdPersonnage = player.idPersonnage,
                Nom = player.Nom,
                Niveau = player.Niveau,
                Experience = player.Experience,
                PointsVie = player.PointsVie,
                PointsVieMax = player.PointsVieMax,
                Force = player.Force,
                Defense = player.Defense,
                PositionX = player.PositionX,
                PositionY = player.PositionY,
                SpawnTownX = player.SpawnTownX,
                SpawnTownY = player.SpawnTownY
            };
        }

        private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    }
}
