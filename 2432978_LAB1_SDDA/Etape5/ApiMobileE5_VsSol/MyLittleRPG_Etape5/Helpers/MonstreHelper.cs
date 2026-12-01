using Microsoft.EntityFrameworkCore;
using MyLittleRPG_Etape5.Data.Context;
using MyLittleRPG_Etape5.Models;
using MyLittleRPG_Etape5.Models.Enums;

namespace MyLittleRPG_Etape5.Helpers
{
    //Apparition des monstres sur la carte
    public static class MonstreHelper
    {
        public const int MaxMonstres = 300;

        //respawn seulement quand au moins 10 monstres sont morts
        public const int SeuilRespawn = 10;

        /// <summary>
        /// spawn missing monsters max 300 on map
        /// </summary>
        /// <param name="forcer">true au démarrage</param>
        /// <returns>nb de monstres créés</returns>
        public static async Task<int> SpawnMonstres(RPGContext context, bool forcer = false)
        {
            int manquants = MaxMonstres - await context.MonsterObject.CountAsync();
            if (manquants <= 0 || (!forcer && manquants < SeuilRespawn))
                return 0;

            List<Monster> types = await context.Monster.ToListAsync();
            if (types.Count == 0)
                return 0; //nothing spawned no monsters

            //load all map to get tiles/towns for spawns
            await TileHelper.GenererCarte(context);

            List<Tile> tuiles = await context.Tile.ToListAsync();
            List<Tile> villes = tuiles.Where(t => t.Type == TileType.Ville).ToList();

            //get unavailable tiles
            HashSet<(int, int)> prises = [];
            var monstres = await context.MonsterObject.Select(m => new { m.PositionX, m.PositionY }).ToListAsync();
            var persos = await context.Personnage.Select(p => new { p.PositionX, p.PositionY }).ToListAsync();
            foreach (var m in monstres)
                prises.Add((m.PositionX, m.PositionY));
            foreach (var p in persos)
                prises.Add((p.PositionX, p.PositionY));

            //random tiles that are traversable, not towns and not monster/plauyer
            List<Tile> libres = tuiles
                .Where(t => t.IsTraversable && t.Type != TileType.Ville && !prises.Contains((t.X, t.Y)))
                .OrderBy(t => Random.Shared.Next())
                .Take(manquants)
                .ToList();

            foreach (Tile t in libres)
            {
                Monster type = types[Random.Shared.Next(types.Count)];
                int niveau = CalculerNiveau(t, villes);

                context.MonsterObject.Add(new MonsterObject
                {
                    PositionX = t.X,
                    PositionY = t.Y,
                    monstreID = type.idMonster,
                    Niveau = niveau,
                    PointsVieMax = type.PointsVieBase + niveau,
                    PointsVieActuels = type.PointsVieBase + niveau
                });
            }

            await context.SaveChangesAsync();
            return libres.Count;
        }

        private static int CalculerNiveau(Tile t, List<Tile> villes)
        {
            if (villes.Count == 0)
                return 1;

            int distance = villes.Min(v => Math.Abs(v.X - t.X) + Math.Abs(v.Y - t.Y));
            return Math.Max(1, distance);
        }
    }
}
