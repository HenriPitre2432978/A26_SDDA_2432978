namespace MyLittleRPG_Etape5.Models.DTO
{
    public class TuileDto
    {
        public int X { get; set; }
        public int Y { get; set; }
        public string TypeTxt { get; set; } = string.Empty;
        public bool IsTraversable { get; set; }
        public string Description { get; set; } = string.Empty;
        public string ImgUrl { get; set; } = string.Empty;

        //null si aucun montre
        public MonsterObjectDto? Monstre { get; set; }
    }

    public class MonsterObjectDto
    {
        public int MonstreId { get; set; }
        public string Nom { get; set; } = string.Empty;
        public string SpriteUrl { get; set; } = string.Empty;
        public int Niveau { get; set; }
        public int PointsVieActuels { get; set; }
        public int PointsVieMax { get; set; }
        public int Force { get; set; }
        public int Defense { get; set; }
    }
}
