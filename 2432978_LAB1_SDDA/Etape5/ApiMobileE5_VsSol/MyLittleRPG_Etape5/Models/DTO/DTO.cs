using MyLittleRPG_Etape5.Models.Enums;
using System.Text.Json.Serialization;

namespace MyLittleRPG_Etape5.Models.DTO
{
    // DTO pour représenter un monstre instancié sur la carte
    public class InstanceMonstreDto
    {
        public int MonstreId { get; set; }
        public string Nom { get; set; } = string.Empty;
        public string SpriteUrl { get; set; } = string.Empty;
        public int Niveau { get; set; }

        // Position sur la carte
        public int X { get; set; }
        public int Y { get; set; }

        // Statistiques calculées du monstre
        public int CurrentHP { get; set; }
        public int PointsVieMax { get; set; }
        public int Attaque { get; set; }
        public int Defense { get; set; }

        // Informations supplémentaires
        public int ExperienceDonnee { get; set; }
        public bool EstVivant { get; set; }
    }

    // DTO pour une tuile avec informations complètes (incluant monstre s'il y en a un)
    public class TileDataDto
    {
        public int X { get; set; }
        public int Y { get; set; }
        public string TypeTxt { get; set; } = string.Empty;
        public bool IsTraversable { get; set; }
        public bool EstVille { get; set; }
        public string Description { get; set; } = string.Empty;
        public string ImgUrl { get; set; } = string.Empty;

        // Monstre présent sur la tuile (null si aucun)
        public InstanceMonstreDto? Monstre { get; set; }
    }

    public class PlayerDto
    {
        public int IdPersonnage { get; set; }
        public string Nom { get; set; } = string.Empty;
        public int Niveau { get; set; }
        public int Experience { get; set; }
        public int PointsVie { get; set; }
        public int PointsVieMax { get; set; }
        public int Force { get; set; }
        public int Defense { get; set; }
        public int PositionX { get; set; }
        public int PositionY { get; set; }

        public int SpawnTownX { get; set; }
        public int SpawnTownY { get; set; }
    }

    // DTO pour grid 3x3 autour joueur
    public class GameGridDto
    {
        public PlayerDto Joueur { get; set; } = new();
        public List<TileDataDto> Tuiles { get; set; } = [];

        // Position centrale de la grille (position du joueur)
        public int CentreX { get; set; }
        public int CentreY { get; set; }

        //null si pas de combat
        public FightResultDTO? Combat { get; set; }
    }


    public class FightResultDTO
    {
        //Convert to string victoire/defaite etc instead of 1 2 3 result
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public FightResult TxtResult { get; set; }
        public string MonsterName { get; set; } = string.Empty;
        public int MonsterDmg { get; set; }
        public int PlayerDmg { get; set; }
        public int MonsterHpLeft { get; set; }
        public int XpGain { get; set; }
    }

}
