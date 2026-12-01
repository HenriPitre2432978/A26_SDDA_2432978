using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace MyLittleRPG_Etape5.Models
{
    //Monstre placé sur la carte (Monster = juste le "type" de monstre)
    //Max 1 monstre par tuile donc la position est la clé
    [PrimaryKey(nameof(PositionX), nameof(PositionY))]
    public class MonsterObject
    {
        public int PositionX { get; set; }
        public int PositionY { get; set; }

        //FK vers Monster
        public int monstreID { get; set; }
        public Monster? Monstre { get; set; }

        //FK vers Tile (même X,Y)
        public Tile? Tuile { get; set; }

        public int Niveau { get; set; }
        public int PointsVieMax { get; set; }
        public int PointsVieActuels { get; set; }

        //stats = base + niveau, pas dans la bd (faut Include(Monstre) sinon ça donne juste le niveau)
        [NotMapped]
        public int Force => (Monstre?.ForceBase ?? 0) + Niveau;

        [NotMapped]
        public int Defense => (Monstre?.DefenseBase ?? 0) + Niveau;
    }
}
