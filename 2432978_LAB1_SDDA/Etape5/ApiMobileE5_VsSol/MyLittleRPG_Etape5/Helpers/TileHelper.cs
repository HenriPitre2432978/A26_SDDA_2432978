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
            var existantes = await context.Tile.ToListAsync();
            if (existantes.Count >= WorldConfig.Width * WorldConfig.Height)
                return; //map loaded already

            for (int x = 0; x < WorldConfig.Width; x++)
                for (int y = 0; y < WorldConfig.Height; y++)
                    if (!existantes.Any(t => t.X == x && t.Y == y))
                        context.Tile.Add(NewTile(x, y));

            await context.SaveChangesAsync();
        }

        //Get Tile / Explorer
        public static async Task<TuileAvecInfosDto> GetTuileAvecInfos(RPGContext context, int x, int y)
        {
            Tile tile = await GetOrCreateTile(context, x, y);

            var monstre = await context.InstanceMonstre
                .Include(m => m.Monstre)
                .FirstOrDefaultAsync(m => m.PositionX == x && m.PositionY == y);

            return ConvertirTuileVersDto(tile, monstre);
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

        //rayon 1 = 3x3, 2 = 5x5
        public static async Task<List<TuileAvecInfosDto>> GetTuilesVisibles(RPGContext context, Personnage perso, int rayon)
        {
            int minX = perso.PositionX - rayon;
            int maxX = perso.PositionX + rayon;
            int minY = perso.PositionY - rayon;
            int maxY = perso.PositionY + rayon;

            var explorees = await context.TuileExploree
                .Where(e => e.idPersonnage == perso.idPersonnage && e.X >= minX && e.X <= maxX && e.Y >= minY && e.Y <= maxY)
                .ToListAsync();

            //get all visibles monsters
            var monstres = await context.InstanceMonstre
                .Include(m => m.Monstre)
                .Where(m => m.PositionX >= minX && m.PositionX <= maxX && m.PositionY >= minY && m.PositionY <= maxY)
                .ToListAsync();

            List<TuileAvecInfosDto> tuiles = [];
            foreach (var e in explorees)
            {
                var tile = await context.Tile.FindAsync(e.X, e.Y);
                if (tile != null)
                    tuiles.Add(ConvertirTuileVersDto(tile, monstres.FirstOrDefault(m => m.PositionX == e.X && m.PositionY == e.Y)));
            }

            return tuiles;
        }

        public static async Task<Tile?> NearestTownT(RPGContext context, int x, int y)
        {
            var allTowns= await context.Tile.Where(t => t.Type == TileType.Ville).ToListAsync();
            return allTowns.OrderBy(v => Math.Abs(v.X - x) + Math.Abs(v.Y - y)).FirstOrDefault();
        }

        private static TuileAvecInfosDto ConvertirTuileVersDto(Tile t, InstanceMonstre? m)
        {
            return new TuileAvecInfosDto
            {
                X = t.X,
                Y = t.Y,
                TypeTxt = t.TypeTxt,
                IsTraversable = t.IsTraversable,
                EstVille = t.Type == TileType.Ville,
                Description = t.Description,
                ImgUrl = t.ImgUrl,
                Monstre = m != null ? ConvertirInstanceMonstreVersDto(m) : null
            };
        }

        //need Include(Monstre)
        public static InstanceMonstreDto ConvertirInstanceMonstreVersDto(InstanceMonstre m)
        {
            return new InstanceMonstreDto
            {
                MonstreId = m.monstreID,
                Nom = m.Monstre!.Nom,
                SpriteUrl = m.Monstre.SpriteUrl,
                Niveau = m.Niveau,
                X = m.PositionX,
                Y = m.PositionY,
                PointsVieActuels = m.PointsVieActuels,
                PointsVieMax = m.PointsVieMax,
                Attaque = m.Force,
                Defense = m.Defense,
                ExperienceDonnee = m.Monstre.ExperienceBase + m.Niveau * 10,
                EstVivant = m.PointsVieActuels > 0
            };
        }
    }
}
