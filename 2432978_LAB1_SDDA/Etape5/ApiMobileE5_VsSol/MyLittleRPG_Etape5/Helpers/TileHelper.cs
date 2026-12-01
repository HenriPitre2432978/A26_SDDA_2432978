using Microsoft.EntityFrameworkCore;
using MyLittleRPG_Etape5.Data.Context;
using MyLittleRPG_Etape5.Models;
using MyLittleRPG_Etape5.Models.DTO;
using MyLittleRPG_Etape5.Models.Enums;
using Weighted_Randomizer;

namespace MyLittleRPG_Etape5.Helpers
{
    //Code de tuiles partagé entre TileController, AuthController et PersonnageController
    public static class TileHelper
    {
        //Retourne la tuile, ou la crée si elle existe pas encore
        public static async Task<Tile> GetOrCreateTile(RPGContext context, int x, int y)
        {
            var tile = await context.Tile.FindAsync(x, y);

            if (tile == null)
            {
                tile = NewTile(x, y);

                //Save new tile to db
                context.Tile.Add(tile);
                await context.SaveChangesAsync();
            }

            return tile;
        }

        //Créer nouvelle tuile random (pas saved)
        //https://github.com/BlueRaja/Weighted-Item-Randomizer-for-C-Sharp/wiki/Getting-Started
        private static Tile NewTile(int x, int y)
        {
            DynamicWeightedRandomizer<string> r = [];
            foreach (TileType type in Enum.GetValues<TileType>())
                r.Add(Enum.GetName(type) ?? "N/A", type.Weight());

            string chosenTypeTxt = r.NextWithReplacement();
            TileType current = (TileType)Enum.Parse(typeof(TileType), chosenTypeTxt);

            return new(x, y, current, current.IsTraversable(), $"Tuile {Enum.GetName(current)} en position ({x},{y}).", current.ImgUrl());
        }

        //Create map to populate monsters and tiles (if not already loaded)
        public static async Task GenererCarte(RPGContext context)
        {
            HashSet<(int, int)> existantes = (await context.Tile.Select(t => new { t.X, t.Y }).ToListAsync())
                .Select(t => (t.X, t.Y))
                .ToHashSet();

            if (existantes.Count >= WorldConfig.Width * WorldConfig.Height)
                return; //map loaded already

            for (int x = 0; x < WorldConfig.Width; x++)
                for (int y = 0; y < WorldConfig.Height; y++)
                    if (!existantes.Contains((x, y)))
                        context.Tile.Add(NewTile(x, y));

            await context.SaveChangesAsync();
        }

        //Get Tile / Explorer
        public static async Task<TuileDto> GetTuileDto(RPGContext context, int x, int y)
        {
            Tile tile = await GetOrCreateTile(context, x, y);

            var monstre = await context.MonsterObject
                .Include(m => m.Monstre)
                .FirstOrDefaultAsync(m => m.PositionX == x && m.PositionY == y);

            return ToDto(tile, monstre);
        }

        //Ajoute la tuile dans liste dbset des tuiles explorées
        public static async Task MarquerExploree(RPGContext context, int idPersonnage, int x, int y)
        {
            bool dejaVue = await context.TuileExploree.AnyAsync(e => e.idPersonnage == idPersonnage && e.X == x && e.Y == y);
            if (!dejaVue)
                context.TuileExploree.Add(new TuileExploree { idPersonnage = idPersonnage, X = x, Y = y });
        }

        //Explore les 8 tuiles autour du perso + celle où il est
        public static async Task GetNeighboringTiles(RPGContext context, Personnage perso)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    int x = perso.PositionX + dx;
                    int y = perso.PositionY + dy;

                    if (!WorldConfig.IsValid(x, y))
                        continue;

                    await GetOrCreateTile(context, x, y);
                    await MarquerExploree(context, perso.idPersonnage, x, y);
                }
            }

            await context.SaveChangesAsync();
        }

        public static async Task<List<TuileDto>> GetTuilesVisibles(RPGContext context, Personnage perso)
        {
            int minX = perso.PositionX - WorldConfig.Vision;
            int maxX = perso.PositionX + WorldConfig.Vision;
            int minY = perso.PositionY - WorldConfig.Vision;
            int maxY = perso.PositionY + WorldConfig.Vision;

            var explorees = await context.TuileExploree
                .Where(e => e.idPersonnage == perso.idPersonnage && e.X >= minX && e.X <= maxX && e.Y >= minY && e.Y <= maxY)
                .ToListAsync();

            //get all visibles monsters
            var monstres = await context.MonsterObject
                .Include(m => m.Monstre)
                .Where(m => m.PositionX >= minX && m.PositionX <= maxX && m.PositionY >= minY && m.PositionY <= maxY)
                .ToListAsync();

            List<TuileDto> tuiles = [];
            foreach (var e in explorees)
            {
                var tile = await context.Tile.FindAsync(e.X, e.Y);
                if (tile != null)
                    tuiles.Add(ToDto(tile, monstres.FirstOrDefault(m => m.PositionX == e.X && m.PositionY == e.Y)));
            }

            return tuiles;
        }

        public static async Task<Tile?> NearestTownT(RPGContext context, int x, int y)
        {
            var allTowns= await context.Tile.Where(t => t.Type == TileType.Ville).ToListAsync();
            return allTowns.OrderBy(v => Math.Abs(v.X - x) + Math.Abs(v.Y - y)).FirstOrDefault();
        }

        //Tile into dto with monster on it if any 
        //monstre.Monstre doit être Include sinon propritétés vides
        private static TuileDto ToDto(Tile t, MonsterObject? m)
        {
            return new TuileDto
            {
                X = t.X,
                Y = t.Y,
                TypeTxt = t.TypeTxt,
                IsTraversable = t.IsTraversable,
                Description = t.Description,
                ImgUrl = t.ImgUrl,
                Monstre = m == null ? null : new MonsterObjectDto
                {
                    MonstreId = m.monstreID,
                    Nom = m.Monstre?.Nom ?? "???",
                    SpriteUrl = m.Monstre?.SpriteUrl ?? string.Empty,
                    Niveau = m.Niveau,
                    PointsVieActuels = m.PointsVieActuels,
                    PointsVieMax = m.PointsVieMax,
                    Force = m.Force,
                    Defense = m.Defense
                }
            };
        }
    }
}
