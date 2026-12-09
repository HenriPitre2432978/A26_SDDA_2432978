using Microsoft.EntityFrameworkCore;
using MyLittleRPG_Etape5.Data.Context;
using MyLittleRPG_Etape5.Models;
using MyLittleRPG_Etape5.Models.Enums;

namespace MyLittleRPG_Etape5.Helpers
{
    public static class MonstreHelper
    {
        public const int MaxMonstres = 300;
        public const int SeuilRespawn = 10;

        /// <summary>
        /// reseed, calculate and spawn missing monsters max 300 on map
        /// </summary>
        /// <param name="forcer">true au démarrage</param>
        /// <returns>nb de monstres créés</returns>
        public static async Task<int> SpawnMonstres(RPGContext context, bool forcer = false)
        {
            int manquants = MaxMonstres - await context.InstanceMonstre.CountAsync();

            //respawn seulement si 10+ morts
            if (manquants <= 0 || (!forcer && manquants < SeuilRespawn))
                return 0;

            var types = await context.Monster.ToListAsync();
            if (types.Count == 0)
                return 0; //nothing spawned no monsters

            //load all map to get tiles/towns for spawns
            await TileHelper.GenererCarte(context);

            var tuiles = await context.Tile.ToListAsync();
            var villes = tuiles.Where(t => t.Type == TileType.Ville).ToList();
            var monstres = await context.InstanceMonstre.ToListAsync();
            var persos = await context.Personnage.ToListAsync();

            //random tiles that are traversable, not towns and not monster/player
            var libres = tuiles
                .Where(t => t.IsTraversable && t.Type != TileType.Ville)
                .Where(t => !monstres.Any(m => m.PositionX == t.X && m.PositionY == t.Y))
                .Where(t => !persos.Any(p => p.PositionX == t.X && p.PositionY == t.Y))
                .OrderBy(t => Random.Shared.Next())
                .Take(manquants)
                .ToList();

            foreach (var t in libres)
            {
                var type = types[Random.Shared.Next(types.Count)];
                int niveau = CalculerNiveau(t, villes);

                context.InstanceMonstre.Add(new InstanceMonstre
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

        //niveau = distance ville la plus proche (min 1)
        private static int CalculerNiveau(Tile t, List<Tile> villes)
        {
            if (villes.Count == 0)
                return 1;

            return Math.Max(1, villes.Min(v => Math.Abs(v.X - t.X) + Math.Abs(v.Y - t.Y)));
        }
    }
}
