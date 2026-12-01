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
        public int PointsVieActuels { get; set; }
        public int PointsVieMax { get; set; }
        public int Attaque { get; set; }
        public int Defense { get; set; }

        // Informations supplémentaires
        public int ExperienceDonnee { get; set; }
        public bool EstVivant { get; set; }
    }

    // DTO pour une tuile avec informations complètes (incluant monstre s'il y en a un)
    public class TuileAvecInfosDto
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

    public class PersonnageDto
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
    }

    // DTO pour une grille 3x3 autour du joueur
    public class GrilleJeuDto
    {
        public PersonnageDto Joueur { get; set; } = new();
        public List<TuileAvecInfosDto> Tuiles { get; set; } = [];

        // Position centrale de la grille (position du joueur)
        public int CentreX { get; set; }
        public int CentreY { get; set; }
    }
}
