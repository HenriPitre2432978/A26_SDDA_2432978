using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace MyLittleRPG_Etape5.Models
{
    //1 monstre max par tuile donc position = clé
    [PrimaryKey(nameof(PositionX), nameof(PositionY))]
    public class InstanceMonstre
    {
        public int PositionX { get; set; }
        public int PositionY { get; set; }

        public int monstreID { get; set; }
        public Monster? Monstre { get; set; }

        public Tile? Tuile { get; set; }

        public int Niveau { get; set; }
        public int PointsVieMax { get; set; }
        public int PointsVieActuels { get; set; }

        //stat = base + niveau (need Include(Monstre))
        [NotMapped]
        public int Force => Monstre!.ForceBase + Niveau;

        [NotMapped]
        public int Defense => Monstre!.DefenseBase + Niveau;
    }
}
