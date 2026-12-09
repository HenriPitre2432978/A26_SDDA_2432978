using MyLittleRPG_Etape5.Models;

namespace MyLittleRPG_Etape5.Helpers
{
    public static class CombatHelper
    {
        /// <summary>
        /// •	Facteur aléatoire : nombre aléatoire entre 0,8 et 1,25. permet de calculer facteur attaque semi randomizéd
        /// </summary>
        private static double RandF()
            => 0.8 + Random.Shared.NextDouble() * (1.25 - 0.8);

        /// <param name="force">de la personne attaquante</param>
        /// <param name="defense">de la personne attaqué</param>
        /// <param name="facteur">•	Facteur aléatoire : nombre aléatoire entre 0,8 et 1,25.</param>
        /// <returns>Int nb dmg à appliquer.Si le calcul de dégâts donne un résultat négatif ou nul, aucun dégât n'est infligé.  </returns>
        public static int CalcDmg(int force, int defense, double facteur)
            => Math.Max(0, (int)((force - defense) * facteur));

        /// <summary>
        /// Calculer et appliquer les dmg d'attaque des deux côtés simulatnéement
        /// </summary>
        /// <param name="perso">instance joueur</param>
        /// <param name="monstre">monstre rencontré</param>
        public static void Fight(Personnage perso, InstanceMonstre monstre)
        {
            double thisRandom = RandF();

            //Les dégâts sont calculés et appliqués simultanément aux deux combattants
            int degatsMonstre = CalcDmg(perso.Force, monstre.Defense, thisRandom);
            int degatsJoueur = CalcDmg(monstre.Force, perso.Defense, thisRandom);

            monstre.PointsVieActuels -= degatsMonstre;
            perso.PointsVie -= degatsJoueur;
        }
    }
}